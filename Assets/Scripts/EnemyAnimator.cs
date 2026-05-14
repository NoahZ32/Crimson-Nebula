using UnityEngine;

/// <summary>
/// Drives the Animator on an enemy model using the same PlayerAnimationController
/// that the player uses. Unity's Humanoid retargeting applies the Running and
/// Running Jump clips to any Humanoid skeleton automatically.
///
/// SETUP
///   Attach to the Mixamo model child GameObject (same object as the Animator).
///   The script derives movement speed from the parent's position delta each frame —
///   no reference to a specific enemy script required.
///
/// ANIMATOR PARAMETERS REQUIRED  (same controller as player)
///   Speed      (Float) — normalised horizontal speed
///   IsJumping  (Bool)  — always false for ground enemies; reserved for future use
///   IsSliding  (Bool)  — always false for ground enemies
/// </summary>
[RequireComponent(typeof(Animator))]
public class EnemyAnimator : MonoBehaviour
{
    [Header("Tuning")]
    [Tooltip("World units per second considered full-speed running. " +
             "Match this to the enemy's movement speed in its script.")]
    public float fullRunSpeed = 8f;

    [Tooltip("How quickly the Speed parameter blends toward real speed. " +
             "Higher = snappier, lower = smoother.")]
    [SerializeField] private float speedSmoothing = 10f;

    [Tooltip("Normalised speed below which the animation pauses. " +
             "Prevents running-in-place while the enemy is stationary.")]
    [SerializeField] private float idleThreshold = 0.05f;

    // -------------------------------------------------------------------------
    // Animator parameter hashes
    // -------------------------------------------------------------------------

    private static readonly int HashSpeed     = Animator.StringToHash("Speed");
    private static readonly int HashIsJumping = Animator.StringToHash("IsJumping");
    private static readonly int HashIsSliding = Animator.StringToHash("IsSliding");

    // -------------------------------------------------------------------------
    // Private state
    // -------------------------------------------------------------------------

    private Animator  _anim;
    private Transform _parentTransform;
    private Vector3   _lastPosition;
    private float     _smoothedSpeed;

    // -------------------------------------------------------------------------
    // Unity
    // -------------------------------------------------------------------------

    void Awake()
    {
        _anim            = GetComponent<Animator>();
        _parentTransform = transform.parent;
        _lastPosition    = transform.parent != null
                               ? transform.parent.position
                               : transform.position;

        if (_parentTransform == null)
            Debug.LogWarning("[EnemyAnimator] No parent found. Attach this to a child of the enemy root.", this);
    }

    void Update()
    {
        if (_anim == null || _parentTransform == null) return;

        // ── Speed ──────────────────────────────────────────────────────────────
        // Derive horizontal speed from how far the parent moved this frame.
        Vector3 delta      = _parentTransform.position - _lastPosition;
        delta.y            = 0f;
        float rawSpeed     = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
        float targetSpeed  = rawSpeed / Mathf.Max(fullRunSpeed, 0.01f);

        _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, targetSpeed, speedSmoothing * Time.deltaTime);
        _anim.SetFloat(HashSpeed, _smoothedSpeed);

        _lastPosition = _parentTransform.position;

        // ── Idle freeze ────────────────────────────────────────────────────────
        _anim.speed = _smoothedSpeed > idleThreshold ? 1f : 0f;

        // ── Jump / Slide ───────────────────────────────────────────────────────
        // Ground enemies don't jump or slide — keep these false so the
        // controller always stays in the Running state.
        _anim.SetBool(HashIsJumping, false);
        _anim.SetBool(HashIsSliding, false);
    }
}
