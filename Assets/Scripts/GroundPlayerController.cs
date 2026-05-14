using UnityEngine;

/// <summary>
/// Ground player controller with Source Engine / Quake movement physics.
/// Both ground and air movement use the same Quake acceleration formula —
/// only friction and the wishspeed cap differ.
///
/// Mouse look is owned by GroundCameraController.
///
/// Controls:
///   WASD       - Move (sprint by default)
///   Left Shift - Hold to walk
///   Space      - Jump / Bunnyhop (buffered)
///   Left Ctrl  - Slide
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class GroundPlayerController : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Inspector Fields
    // -------------------------------------------------------------------------

    [Header("Camera")]
    [SerializeField] private GroundCameraController groundCamera;

    [Header("Ground Movement")]
    [SerializeField] private float sprintSpeed     = 10f;
    [SerializeField] private float walkSpeed       = 4f;
    [Tooltip("sv_accelerate equivalent. Multiplies wishspeed per second to determine how fast " +
             "you reach target velocity on the ground.")]
    [SerializeField] private float groundAccelerate = 10f;
    [Tooltip("sv_friction equivalent. Proportional drag applied each frame while grounded. " +
             "Source default is 4. Lower = icier stops, higher = snappier stops.")]
    [SerializeField] private float groundFriction  = 4f;
    [Tooltip("sv_stopspeed equivalent. Below this speed, friction scales up to guarantee a " +
             "full stop rather than coasting forever. Source default is ~2 m/s.")]
    [SerializeField] private float groundStopSpeed = 2f;

    [Header("Air Movement — Source Engine Style")]
    [Tooltip("sv_airaccelerate equivalent. CS:S = 10. Raised to 20 for KZ/LJ feel — " +
             "gives stronger acceleration per strafe cycle without changing the formula.")]
    [SerializeField] private float airAccelerate   = 20f;
    [Tooltip("Wishspeed cap fed into the air acceleration formula. " +
             "This is the primary tuning knob for how forgiving air strafing feels.\n\n" +
             "The effective angle window where acceleration applies = arccos(wishSpeed/speed) to 90°.\n" +
             "  2.5  → ~14° window  (CS:S strict, requires near-perpendicular strafing)\n" +
             "  6.0  → ~37° window  (KZ/LJ feel, forgiving back-and-forth A/D strafing)\n" +
             "  8.0  → ~53° window  (very forgiving, wide tolerance for mouse turns)\n\n" +
             "Higher values also increase per-frame acceleration since the formula uses wishSpeed " +
             "as a multiplier. The 'bug' that enables speed gain still applies at all values.")]
    [SerializeField] private float airMaxWishSpeed = 6f;
    [Tooltip("How aggressively perpendicular velocity is bled when turning past 90° in air.\n\n" +
             "Angles ≤ 90° from current velocity (all normal airstrafing) are completely unaffected.\n" +
             "Past 90° the component of velocity pointing away from wishDir is reduced each frame,\n" +
             "making the velocity vector steer toward the new direction at a speed cost.\n\n" +
             "This replicates what surf ramp clipping does naturally — sharp reversals lose speed\n" +
             "while optimal strafing angles (60-90°) are untouched.\n" +
             "  0   = off (old behaviour, velocity never redirected)\n" +
             "  3   = gentle — gradual redirection over ~0.5 s\n" +
             "  6   = firm   — noticeable cost on sharp turns (KSF feel)\n" +
             "  12  = aggressive — near-instant redirect, heavy speed penalty")]
    [SerializeField] private float airTurnBleed = 6f;
    [Tooltip("Speed (m/s) below which turn bleed is completely inactive.\n" +
             "Lets you freely build speed from rest through figure-8 / back-and-forth strafing\n" +
             "without the reversal penalty fighting you. Bleed ramps in smoothly from this\n" +
             "threshold up to airTurnBleedFullSpeed.\n" +
             "Default: match sprint speed so you can build freely up to normal run pace.")]
    [SerializeField] private float airTurnBleedMinSpeed  = 10f;
    [Tooltip("Speed (m/s) at which turn bleed reaches full strength.\n" +
             "Between airTurnBleedMinSpeed and this value the bleed scales linearly.\n" +
             "Default: 2× sprint speed — full penalty once you have real bhop momentum.")]
    [SerializeField] private float airTurnBleedFullSpeed = 20f;

    [Header("Jumping")]
    [SerializeField] private float jumpHeight     = 2.5f;
    [SerializeField] private float gravity        = -22f;
    [Tooltip("How long (seconds) a jump press is remembered. Allows slightly early inputs " +
             "for bunnyhops. Keep small — 0.08-0.12 is a good range.")]
    [SerializeField] private float jumpBufferTime = 0.1f;

    [Header("Sliding")]
    [SerializeField] private float   slideDuration     = 0.65f;
    [SerializeField] private float   slideSpeed        = 15f;
    [SerializeField] private float   slideCapsuleScale = 0.5f;
    [SerializeField] private KeyCode slideKey          = KeyCode.LeftControl;

    // -------------------------------------------------------------------------
    // Private State
    // -------------------------------------------------------------------------

    private CharacterController cc;

    // World-space horizontal velocity. Source formula requires world space.
    private Vector3 horizontalVelocity;
    private float   verticalVelocity;

    // Jump buffer
    private float jumpBufferTimer;
    // True on the frame a jump fires — skips ground friction that frame so bhop
    // momentum isn't scrubbed during the landing-to-jump transition.
    private bool  justJumped;

    // Slide
    private bool    isSliding;
    private float   slideEndTime;
    private Vector3 slideDir;
    private float   defaultCCHeight;
    private Vector3 defaultCCCenter;

    // Footstep timer
    private float _stepTimer;
    private const float StepIntervalSprint = 0.40f;
    private const float StepIntervalWalk   = 0.65f;

    // -------------------------------------------------------------------------
    // Public Read-Only State
    // -------------------------------------------------------------------------

    public bool IsGrounded { get; private set; }
    public bool IsWalking  { get; private set; }
    public bool IsSliding  => isSliding;

    /// <summary>Current horizontal speed in m/s — useful for UI, animations, etc.</summary>
    public float HorizontalSpeed => horizontalVelocity.magnitude;

    /// <summary>
    /// True from the moment the player jumps until they land again.
    /// Unlike IsGrounded this is driven by explicit jump input, so it is
    /// immune to the CharacterController hover artefact on flat terrain.
    /// </summary>
    public bool IsJumping { get; private set; }

    /// <summary>
    /// True while a jump press is buffered and waiting to fire on the next
    /// grounded frame. Lets the animator start the jump animation the instant
    /// Space is pressed rather than waiting for the buffer to resolve.
    /// </summary>
    public bool HasJumpQueued => jumpBufferTimer > 0f;

    /// <summary>Fired the moment a jump is executed (after buffer resolves).</summary>
    public event System.Action OnJump;

    // -------------------------------------------------------------------------
    // Unity Messages
    // -------------------------------------------------------------------------

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        defaultCCHeight = cc.height;
        defaultCCCenter = cc.center;

        FindCamera();
        DeduplicateAudioListeners();
    }

    /// <summary>
    /// Unity only supports one active AudioListener at a time.
    /// The scene's default Main Camera often has one, and so does the player's
    /// camera child — disable every listener that is NOT inside this hierarchy.
    /// </summary>
    private void DeduplicateAudioListeners()
    {
        AudioListener[] all = FindObjectsOfType<AudioListener>();
        if (all.Length <= 1) return;

        foreach (AudioListener al in all)
        {
            // Keep the listener that lives somewhere inside this player GameObject.
            bool isOurs = al.transform == transform ||
                          al.transform.IsChildOf(transform);
            if (!isOurs)
            {
                al.enabled = false;
                Debug.Log($"[GroundPlayerController] Disabled duplicate AudioListener on '{al.gameObject.name}'.");
            }
        }
    }

    /// <summary>
    /// Called by WorldSpawner immediately after instantiation to inject the camera
    /// reference directly, bypassing any Find logic.
    /// </summary>
    public void SetCamera(GroundCameraController cam)
    {
        groundCamera = cam;
    }

    void FindCamera()
    {
        if (groundCamera != null) return;

        // Camera lives inside the prefab as a child — search within this object first.
        // This is reliable regardless of scene setup or DontDestroyOnLoad conflicts.
        groundCamera = GetComponentInChildren<GroundCameraController>();

        if (groundCamera == null)
            Debug.LogWarning("[GroundPlayerController] No GroundCameraController found in children. " +
                             "Ensure the camera is a child of the GroundPlayer prefab.");
    }

    void Update()
    {
        // Re-acquire camera reference if lost after a scene reload
        if (groundCamera == null)
            FindCamera();

        IsGrounded = cc.isGrounded;

        if (groundCamera != null)
            transform.rotation = Quaternion.Euler(0f, groundCamera.Yaw, 0f);

        HandleGravity();
        HandleJumpBuffer();
        HandleSlideInput();
        HandleMovement();
        HandleFootsteps();
    }

    // -------------------------------------------------------------------------
    // Gravity
    // -------------------------------------------------------------------------

    void HandleGravity()
    {
        if (IsGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
            IsJumping        = false;   // landed — clear jump flag
        }
        else
            verticalVelocity += gravity * Time.deltaTime;
    }

    // -------------------------------------------------------------------------
    // Jump Buffer
    // -------------------------------------------------------------------------

    void HandleJumpBuffer()
    {
        if (jumpBufferTimer > 0f)
            jumpBufferTimer -= Time.deltaTime;

        if (Input.GetButtonDown("Jump"))
            jumpBufferTimer = jumpBufferTime;

        if (jumpBufferTimer > 0f && IsGrounded && !isSliding)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpBufferTimer  = 0f;
            justJumped       = true;
            IsJumping        = true;
            OnJump?.Invoke();
        }
    }

    // -------------------------------------------------------------------------
    // Movement Router
    // -------------------------------------------------------------------------

    void HandleMovement()
    {
        if (isSliding)
        {
            ApplySlideMovement();
            return;
        }

        float h = Input.GetAxisRaw("Horizontal");
        float v = Input.GetAxisRaw("Vertical");
        Vector3 inputDir = new Vector3(h, 0f, v).normalized;

        // Build wishDir from camera yaw directly — never from player body rotation.
        // This keeps movement camera-relative even if the body rotation hasn't updated
        // yet (e.g. first frame after a scene reload before the reference recovers).
        float   camYaw  = groundCamera != null ? groundCamera.Yaw : transform.eulerAngles.y;
        Vector3 wishDir = Quaternion.Euler(0f, camYaw, 0f) * inputDir;

        IsWalking = Input.GetKey(KeyCode.LeftShift);

        // justJumped: route through AirMove on the bhop frame so ground friction
        // doesn't eat the horizontal speed we built up during the previous airtime.
        if (IsGrounded && !justJumped)
            GroundMove(wishDir, inputDir.magnitude);
        else
            AirMove(wishDir, inputDir.magnitude);

        justJumped = false;

        Vector3 move = horizontalVelocity;
        move.y = verticalVelocity;
        cc.Move(move * Time.deltaTime);
    }

    // -------------------------------------------------------------------------
    // Ground Movement  (Source / Quake formula)
    //
    // Step 1 — friction:  proportional drag, scaled up below stopspeed.
    //   Source: vel *= max(0, speed - control * friction * dt) / speed
    //   At 10 m/s with friction=4: lose ~6.7% per frame (vs old Lerp: ~30%).
    //   This is why bhop timing was unforgiving before — one landed frame
    //   killed nearly a third of your built-up speed.
    //
    // Step 2 — acceleration:  same Quake formula as AirMove but higher rate
    //   and no wishspeed cap, so you reach sprint speed almost instantly.
    // -------------------------------------------------------------------------

    void GroundMove(Vector3 wishDir, float inputMag)
    {
        // --- Friction ---
        float speed = horizontalVelocity.magnitude;
        if (speed > 0.001f)
        {
            // Below groundStopSpeed, control is clamped to stopspeed so friction
            // proportionally increases — this guarantees the player actually stops
            // rather than infinitely decelerating toward zero.
            float control = Mathf.Max(speed, groundStopSpeed);
            float drop    = control * groundFriction * Time.deltaTime;
            horizontalVelocity *= Mathf.Max(0f, speed - drop) / speed;
        }

        if (inputMag == 0f) return;

        // --- Acceleration ---
        float wishSpeed             = inputMag * (IsWalking ? walkSpeed : sprintSpeed);
        float currentSpeedInWishDir = Vector3.Dot(horizontalVelocity, wishDir);
        float addSpeed              = wishSpeed - currentSpeedInWishDir;

        if (addSpeed <= 0f) return;

        float accelSpeed = Mathf.Min(groundAccelerate * wishSpeed * Time.deltaTime, addSpeed);
        horizontalVelocity += accelSpeed * wishDir;
    }

    // -------------------------------------------------------------------------
    // Air Movement  (Source Engine / Quake formula)
    //
    // The airstrafing "bug":
    //   The formula only checks whether the velocity *component in the wish
    //   direction* has reached airMaxWishSpeed — not your total speed.
    //   By turning so that wish direction is nearly perpendicular to current
    //   velocity, the dot product drops and the cap hasn't been reached, so
    //   speed can be added again.  Optimal angle: arccos(wishspeed / speed).
    //   This is identical to the mechanic that lets surf maps reach 3500 u/s.
    //
    // No input = no acceleration, no drag.  Momentum carries over unchanged.
    // -------------------------------------------------------------------------

    void AirMove(Vector3 wishDir, float inputMag)
    {
        if (inputMag == 0f) return;

        // ---- Standard Source acceleration ----
        float wishSpeed = Mathf.Min(
            inputMag * (IsWalking ? walkSpeed : sprintSpeed),
            airMaxWishSpeed
        );

        float currentSpeedInWishDir = Vector3.Dot(horizontalVelocity, wishDir);
        float addSpeed              = wishSpeed - currentSpeedInWishDir;

        if (addSpeed > 0f)
        {
            float accelSpeed = Mathf.Min(airAccelerate * wishSpeed * Time.deltaTime, addSpeed);
            horizontalVelocity += accelSpeed * wishDir;
        }

        // ---- Turn bleed ----
        // Activates only past 90° AND only once speed has built beyond airTurnBleedMinSpeed.
        // Below that threshold you can do tight figure-8s and back-and-forth strafing
        // from rest without penalty. The bleed scales linearly to full strength at
        // airTurnBleedFullSpeed, so there's no abrupt pop when crossing the threshold.
        float speed = horizontalVelocity.magnitude;
        if (speed > 0.01f && airTurnBleed > 0f)
        {
            // 0 = no bleed (building phase), 1 = full bleed (high bhop speed)
            float speedScale = Mathf.InverseLerp(airTurnBleedMinSpeed, airTurnBleedFullSpeed, speed);

            if (speedScale > 0f)
            {
                float dot = Vector3.Dot(horizontalVelocity / speed, wishDir);

                if (dot < 0f)
                {
                    // How far past 90° are we?  0 at exactly 90°, 1 at 180°.
                    float bleedFactor = -dot * speedScale;

                    // Isolate the component NOT along wishDir and reduce it.
                    float   velAlongWish  = Vector3.Dot(horizontalVelocity, wishDir);
                    Vector3 perpComponent = horizontalVelocity - velAlongWish * wishDir;

                    // Clamp to [0,1] so we can never overshoot and add velocity back.
                    float reduction = Mathf.Clamp01(airTurnBleed * bleedFactor * Time.deltaTime);
                    horizontalVelocity -= perpComponent * reduction;
                }
            }
        }
    }

    // -------------------------------------------------------------------------
    // Slide
    // -------------------------------------------------------------------------

    void HandleSlideInput()
    {
        bool canSlide = IsGrounded
                     && !isSliding
                     && Input.GetKeyDown(slideKey)
                     && horizontalVelocity.magnitude > 0.5f;

        if (canSlide) StartSlide();

        if (isSliding && (Time.time >= slideEndTime || !IsGrounded))
            EndSlide();
    }

    void StartSlide()
    {
        isSliding    = true;
        slideEndTime = Time.time + slideDuration;
        slideDir     = transform.forward;

        float slideHeight = defaultCCHeight * slideCapsuleScale;
        float bottomY     = defaultCCCenter.y - defaultCCHeight / 2f;

        cc.height = slideHeight;
        cc.center = new Vector3(defaultCCCenter.x, bottomY + slideHeight / 2f, defaultCCCenter.z);
    }

    void ApplySlideMovement()
    {
        float elapsed  = slideDuration - (slideEndTime - Time.time);
        float progress = Mathf.Clamp01(elapsed / slideDuration);
        float curSpeed = Mathf.Lerp(slideSpeed, 0f, progress);

        Vector3 move = slideDir * curSpeed;
        move.y = verticalVelocity;

        cc.Move(move * Time.deltaTime);
    }

    void EndSlide()
    {
        isSliding = false;
        cc.height = defaultCCHeight;
        cc.center = defaultCCCenter;
    }

    // -------------------------------------------------------------------------
    // Footsteps
    // -------------------------------------------------------------------------

    /// <summary>
    /// Ticks a timer and fires a footstep sound through SoundManager each time
    /// the threshold is crossed. Interval scales with walk vs sprint.
    /// Note: if the player prefab has a separate footstep AudioSource component,
    /// disable it to avoid playing two sounds simultaneously.
    /// </summary>
    void HandleFootsteps()
    {
        if (!IsGrounded || isSliding || horizontalVelocity.magnitude < 0.5f)
        {
            _stepTimer = 0f;
            return;
        }

        float interval = IsWalking ? StepIntervalWalk : StepIntervalSprint;
        _stepTimer += Time.deltaTime;

        if (_stepTimer >= interval)
        {
            _stepTimer -= interval;   // carry remainder so rhythm stays consistent
            SoundManager.Play(SoundEvent.PlayerFootstep);
        }
    }
}
