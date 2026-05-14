using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class PlayerController2 : MonoBehaviour
{
    [Header("Rotation")]
    public float pitchSpeed = 90f;
    public float yawSpeed = 90f;
    public float rollSpeed = 120f;
    public float rollStabilization = 5f;

    [Header("Speed")]
    public float minSpeed = 30f;
    public float maxSpeed = 120f;
    public float acceleration = 60f;

    [Header("Strafe / Vertical")]
    public float strafeSpeed = 40f;
    public float verticalSpeed = 40f;
    public float velocitySmoothing = 6f;

    [Header("Mouse Virtual Stick")]
    public float deadzoneRadius = 0.07f;
    public float maxInputRadius = 0.45f;
    public float inputExponent = 1.5f;

    [Header("Mouse Strafe")]
    public bool mouseStrafeEnabled = true;
    public float mouseStrafeSensitivity = 1f;

    [Header("Input Smoothing")]
    public float inputSmoothing = 12f;
    private float smoothedPitch;
    private float smoothedYaw;
    private float smoothedRoll;

    // Target speed of the ship
    private float targetSpeed;

    // Raw input values
    private float pitchInput;
    private float yawInput;
    private float rollInput;

    // Strafing/vertical raw inputs and targets
    private float strafeInput;
    private float verticalInput;
    private float targetStrafeSpeed;
    private float targetVerticalSpeed;

    // Mouse joystick X stored so yaw also drives strafing
    private float mouseStickX;

    // References
    private Rigidbody rb;
    public PlayerStats playerStats; // Health & stats reference

    void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (!playerStats)
            playerStats = GetComponent<PlayerStats>();

        targetSpeed = minSpeed;

        rb.useGravity = false;
        rb.linearDamping = 0f;
        rb.angularDamping = 0f;
        rb.isKinematic = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
    }

    void Update()
    {
        if (GroundPauseHUD.IsAnyMenuOpen) return;
        HandleMouseVirtualStick();
        HandleMovementInputs();
    }

    void FixedUpdate()
    {
        if (GroundPauseHUD.IsAnyMenuOpen) return;
        float t = inputSmoothing * Time.fixedDeltaTime;

        smoothedPitch = Mathf.Lerp(smoothedPitch, pitchInput, t);
        smoothedYaw = Mathf.Lerp(smoothedYaw, yawInput, t);
        smoothedRoll = Mathf.Lerp(smoothedRoll, rollInput, t);

        // Roll stabilization toward zero when no input
        if (Mathf.Approximately(rollInput, 0f))
        {
            smoothedRoll = Mathf.Lerp(smoothedRoll, 0f, rollStabilization * Time.fixedDeltaTime);
        }

        ApplyRotation(smoothedPitch, smoothedYaw, smoothedRoll);
        ApplyMovement();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Obstacle")) return;

        if (playerStats == null || playerStats.IsInvulnerable) return;

        // SAFE capped collision damage
        float impact = collision.relativeVelocity.magnitude;
        float damage = Mathf.Clamp(impact * 5f, 5f, 30f);

        playerStats.TakeDamage(damage);
    }

    private void DestroyShip()
    {
        Destroy(gameObject);
        // Add particle effects or sounds here if needed
    }

    public float ThrottleNormalized
    {
        get { return Mathf.InverseLerp(minSpeed, maxSpeed, targetSpeed); }
    }

    void HandleMouseVirtualStick()
    {
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        Vector2 mousePos = Input.mousePosition;

        Vector2 offset = mousePos - screenCenter;

        Vector2 normalizedOffset = new Vector2(
            offset.x / (Screen.width * maxInputRadius),
            offset.y / (Screen.height * maxInputRadius)
        );

        normalizedOffset = Vector2.ClampMagnitude(normalizedOffset, 1f);

        float magnitude = normalizedOffset.magnitude;

        if (magnitude < deadzoneRadius)
        {
            pitchInput = 0f;
            yawInput = 0f;
            mouseStickX = 0f;
            return;
        }

        float adjustedMagnitude = Mathf.InverseLerp(deadzoneRadius, 1f, magnitude);
        adjustedMagnitude = Mathf.Pow(adjustedMagnitude, inputExponent);

        Vector2 finalInput = normalizedOffset.normalized * adjustedMagnitude;

        pitchInput = -finalInput.y; // Inverted for joystick feel
        yawInput = finalInput.x;

        // store mouse joystick X so it can drive strafing as well
        mouseStickX = finalInput.x;
    }

    void HandleMovementInputs()
    {
        // Roll input now uses Q/E so Horizontal axis can be used for keyboard strafing
        rollInput = 0f;
        if (Input.GetKey(KeyCode.Q)) rollInput = 1f;
        if (Input.GetKey(KeyCode.E)) rollInput = -1f;

        // Throttle input (forward/back)
        float throttle = Input.GetAxisRaw("Vertical"); // W/S or Up/Down
        targetSpeed += throttle * acceleration * Time.deltaTime;
        targetSpeed = Mathf.Clamp(targetSpeed, minSpeed, maxSpeed);

        // Keyboard strafing horizontal (A/D or Left/Right)
        float keyboardStrafe = Input.GetAxisRaw("Horizontal");

        // Mouse-driven strafe (from mouse virtual stick X). Can be blended with keyboard.
        float mouseStrafe = mouseStrafeEnabled ? mouseStickX * mouseStrafeSensitivity : 0f;

        // combine inputs and clamp so we don't exceed full input
        float combinedStrafe = Mathf.Clamp(mouseStrafe + keyboardStrafe, -1f, 1f);
        targetStrafeSpeed = combinedStrafe * strafeSpeed;

        // Vertical strafing (space/left ctrl or R/F)
        verticalInput = 0f;
        if (Input.GetKey(KeyCode.Space)) verticalInput = 1f;
        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.LeftShift)) verticalInput = -1f;
        targetVerticalSpeed = verticalInput * verticalSpeed;
    }

    void ApplyRotation(float pitch, float yaw, float roll)
    {
        Quaternion deltaRotation = Quaternion.Euler(
            pitch * pitchSpeed * Time.fixedDeltaTime,
            yaw * yawSpeed * Time.fixedDeltaTime,
            roll * rollSpeed * Time.fixedDeltaTime
        );

        rb.MoveRotation(rb.rotation * deltaRotation);
    }

    void ApplyMovement()
    {
        // Desired velocity in local space (allows strafing/kiting)
        Vector3 desiredLocalVelocity = Vector3.forward * targetSpeed
                                     + Vector3.right * targetStrafeSpeed
                                     + Vector3.up * targetVerticalSpeed;

        // Convert to world space
        Vector3 desiredWorldVelocity = transform.TransformDirection(desiredLocalVelocity);

        // Smoothly approach desired velocity for inertia / fluid feel
        rb.linearVelocity = Vector3.Lerp(rb.linearVelocity, desiredWorldVelocity, velocitySmoothing * Time.fixedDeltaTime);
    }
}