using UnityEngine;

/// <summary>
/// Drives the player's Animator based on movement state from GroundPlayerController.
///
/// Logic is intentionally simple:
///   - Running animation plays at all times.
///   - Jump animation plays only while IsJumping is true (explicit jump input → landing).
///   - IsJumping is tracked inside GroundPlayerController so it is immune to
///     CharacterController's hover artefact on flat terrain.
///
/// ANIMATOR PARAMETERS REQUIRED
///   Speed      (Float) — horizontal speed, normalised to fullRunSpeed
///   IsJumping  (Bool)  — true between jump press and landing
///   IsSliding  (Bool)  — true while the player is sliding
/// </summary>
[RequireComponent(typeof(Animator))]
public class PlayerAnimator : MonoBehaviour
{
    [Header("Tuning")]
    [Tooltip("Speed (u/s) at which the run animation plays at full rate. " +
             "Match this to the sprint speed on GroundPlayerController.")]
    [SerializeField] private float fullRunSpeed = 10f;

    [Tooltip("How quickly the Speed parameter blends toward the real speed. " +
             "Higher = snappier transitions, lower = smoother.")]
    [SerializeField] private float speedSmoothing = 12f;

    [Tooltip("Normalised speed below which the animation pauses (0 = stopped). " +
             "Keeps the character from running-in-place while standing still.")]
    [SerializeField] private float idleThreshold = 0.05f;

    // -------------------------------------------------------------------------
    // Animator parameter hashes
    // -------------------------------------------------------------------------

    private static readonly int HashSpeed     = Animator.StringToHash("Speed");
    private static readonly int HashIsJumping = Animator.StringToHash("IsJumping");
    private static readonly int HashIsSliding = Animator.StringToHash("IsSliding");

    // -------------------------------------------------------------------------
    // References
    // -------------------------------------------------------------------------

    private Animator               _anim;
    private GroundPlayerController _controller;
    private float                  _smoothedSpeed;

    // Cached existence flags — set once in Awake so Update never calls Set on a
    // missing parameter (which throws an error every frame).
    private bool _hasSpeed, _hasIsJumping, _hasIsSliding;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Awake()
    {
        _anim       = GetComponent<Animator>();
        _controller = GetComponentInParent<GroundPlayerController>();

        if (_controller == null)
            Debug.LogWarning("[PlayerAnimator] GroundPlayerController not found in parent. " +
                             "Attach this script to a child of the player root.", this);

        ValidateParameters();
    }

    /// <summary>
    /// Checks which Animator parameters actually exist on the assigned controller
    /// and caches the result. Logs a clear one-time warning for any that are missing
    /// so the Inspector setup issue is obvious without spamming every frame.
    /// </summary>
    private void ValidateParameters()
    {
        if (_anim == null) return;

        foreach (AnimatorControllerParameter p in _anim.parameters)
        {
            if (p.nameHash == HashSpeed)     _hasSpeed     = true;
            if (p.nameHash == HashIsJumping) _hasIsJumping = true;
            if (p.nameHash == HashIsSliding) _hasIsSliding = true;
        }

        if (!_hasSpeed)
            Debug.LogWarning("[PlayerAnimator] Animator is missing the 'Speed' (Float) parameter. " +
                             "Open the Animator Controller and add it, or assign the correct controller.", this);
        if (!_hasIsJumping)
            Debug.LogWarning("[PlayerAnimator] Animator is missing the 'IsJumping' (Bool) parameter.", this);
        if (!_hasIsSliding)
            Debug.LogWarning("[PlayerAnimator] Animator is missing the 'IsSliding' (Bool) parameter.", this);
    }

    void Update()
    {
        if (_controller == null || _anim == null) return;

        // ── Speed ──────────────────────────────────────────────────────────────
        float targetSpeed = _controller.HorizontalSpeed / Mathf.Max(fullRunSpeed, 0.01f);
        _smoothedSpeed    = Mathf.Lerp(_smoothedSpeed, targetSpeed, speedSmoothing * Time.deltaTime);
        if (_hasSpeed) _anim.SetFloat(HashSpeed, _smoothedSpeed);

        // Pause the entire animator when the player is standing still and not
        // jumping — freezes the current pose rather than running-in-place.
        // Jump and slide animations are exempt so they always play through.
        bool isMoving  = _smoothedSpeed > idleThreshold;
        _anim.speed    = (isMoving || _controller.IsJumping || _controller.IsSliding) ? 1f : 0f;

        // ── Jump ───────────────────────────────────────────────────────────────
        // IsJumping: true from jump execution until landing.
        // HasJumpQueued: true the moment Space is pressed, before the buffer
        //   resolves — catches the case where script execution order means
        //   PlayerAnimator reads IsJumping before GroundPlayerController sets it.
        if (_hasIsJumping) _anim.SetBool(HashIsJumping, _controller.IsJumping || _controller.HasJumpQueued);

        // ── Sliding ───────────────────────────────────────────────────────────
        if (_hasIsSliding) _anim.SetBool(HashIsSliding, _controller.IsSliding);
    }
}
