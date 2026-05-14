using UnityEngine;

/// <summary>
/// Handles footstep, jump, and land audio for the ground player.
///
/// Attach to the GroundPlayer GameObject alongside GroundPlayerController.
/// Assign audio clip arrays in the Inspector — all three are optional;
/// missing arrays are silently skipped.
///
/// Footstep cadence scales with walk vs sprint speed.
/// Jump sounds fire via the player's OnJump event (frame-accurate).
/// Landing sounds fire when the player hits the ground after a fall.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class GroundAudio : MonoBehaviour
{
    // -------------------------------------------------------------------------
    // Inspector Fields
    // -------------------------------------------------------------------------

    [Header("References")]
    [SerializeField] private GroundPlayerController player;

    [Header("Footsteps")]
    [Tooltip("Assign 3-6 clips for variety. The system never plays the same clip twice in a row.")]
    [SerializeField] private AudioClip[] footstepClips;
    [SerializeField] private float sprintStepInterval = 0.32f;  // seconds between steps while sprinting
    [SerializeField] private float walkStepInterval   = 0.50f;  // seconds between steps while walking
    [SerializeField] private float minMoveSpeed       = 0.5f;   // don't step if barely moving
    [SerializeField] [Range(0f, 1f)]    private float footstepVolume = 0.65f;
    [SerializeField] [Range(0f, 0.25f)] private float pitchVariance  = 0.07f; // random ± added per step

    [Header("Jump")]
    [SerializeField] private AudioClip[] jumpClips;
    [SerializeField] [Range(0f, 1f)] private float jumpVolume = 0.75f;

    [Header("Land")]
    [SerializeField] private AudioClip[] landClips;
    [SerializeField] [Range(0f, 1f)] private float landVolume = 0.70f;
    [Tooltip("Minimum estimated downward speed (m/s) required to trigger a land sound. " +
             "0.5 catches all landings including bunnyhops. Raise to only play on hard falls.")]
    [SerializeField] private float landFallThreshold = 0.5f;

    // -------------------------------------------------------------------------
    // Private State
    // -------------------------------------------------------------------------

    private AudioSource audioSource;

    // Footstep timer — counts UP and resets at each interval
    private float stepTimer;
    private int   lastStepIndex = -1;   // anti-repeat tracking

    // Landing detection
    private bool  wasGrounded;
    private float prevY;
    private float estimatedFallSpeed;   // positive = downward, estimated from position delta

    // -------------------------------------------------------------------------
    // Unity Messages
    // -------------------------------------------------------------------------

    void Awake()
    {
        audioSource             = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;  // pure 2D — no world-space attenuation for self

        if (player == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null) player = go.GetComponent<GroundPlayerController>();
        }
    }

    void Start()
    {
        if (player == null) return;

        player.OnJump += PlayJump;

        wasGrounded = player.IsGrounded;
        prevY       = player.transform.position.y;
    }

    void Update()
    {
        if (player == null) return;

        EstimateFallSpeed();
        HandleLanding();
        HandleFootsteps();

        // Cache for next frame
        wasGrounded = player.IsGrounded;
        prevY       = player.transform.position.y;
    }

    void OnDestroy()
    {
        if (player != null)
            player.OnJump -= PlayJump;
    }

    // -------------------------------------------------------------------------
    // Fall Speed Estimation
    // Inferred from position delta — avoids needing a public vertical velocity
    // property on the player controller.
    // -------------------------------------------------------------------------

    void EstimateFallSpeed()
    {
        float dy = prevY - player.transform.position.y; // positive when moving down
        estimatedFallSpeed = dy / Mathf.Max(Time.deltaTime, 0.0001f);
    }

    // -------------------------------------------------------------------------
    // Landing
    // -------------------------------------------------------------------------

    void HandleLanding()
    {
        if (!wasGrounded && player.IsGrounded && estimatedFallSpeed > landFallThreshold)
            PlayLand();
    }

    // -------------------------------------------------------------------------
    // Footsteps
    // Cadence uses a counting timer rather than a countdown so any remainder
    // carries forward — the step rhythm stays consistent at the edges.
    // -------------------------------------------------------------------------

    void HandleFootsteps()
    {
        if (!player.IsGrounded || player.IsSliding || player.HorizontalSpeed < minMoveSpeed)
        {
            // Don't reset to 0: preserve progress so the first step after a
            // landing/slide doesn't fire instantly on top of the land sound.
            return;
        }

        float interval = player.IsWalking ? walkStepInterval : sprintStepInterval;

        stepTimer += Time.deltaTime;
        if (stepTimer >= interval)
        {
            stepTimer -= interval;  // carry remainder — keeps cadence tight over time
            PlayFootstep();
        }
    }

    // -------------------------------------------------------------------------
    // Playback
    // -------------------------------------------------------------------------

    void PlayFootstep()
    {
        if (footstepClips == null || footstepClips.Length == 0) return;

        AudioClip clip = PickRandom(footstepClips, ref lastStepIndex);

        // Slight pitch variation keeps repeated clips from sounding mechanical
        audioSource.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
        audioSource.PlayOneShot(clip, footstepVolume);
        audioSource.pitch = 1f;
    }

    void PlayJump()
    {
        if (jumpClips == null || jumpClips.Length == 0) return;

        int unused = -1;
        audioSource.PlayOneShot(PickRandom(jumpClips, ref unused), jumpVolume);
    }

    void PlayLand()
    {
        if (landClips == null || landClips.Length == 0) return;

        int unused = -1;
        audioSource.PlayOneShot(PickRandom(landClips, ref unused), landVolume);
    }

    // -------------------------------------------------------------------------
    // Helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Returns a random clip, guaranteed different from the last one played.
    /// Prevents the "machine gun" effect when the same short clip repeats.
    /// </summary>
    static AudioClip PickRandom(AudioClip[] clips, ref int lastIndex)
    {
        if (clips.Length == 1) return clips[0];

        int i;
        do { i = Random.Range(0, clips.Length); } while (i == lastIndex);
        lastIndex = i;
        return clips[i];
    }
}
