using UnityEngine;

/// <summary>
/// Third-person orbital camera for the ground player.
/// Owns yaw and pitch. Exposes Yaw so the player body can rotate to match.
///
/// Attach to the Main Camera in the scene.
/// Assign the player Transform to Target, or tag the player "Player" for auto-find.
/// </summary>
public class GroundCameraController : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 focusOffset = new Vector3(0f, 1.4f, 0f); // Shoulder height

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 2f;
    [SerializeField] private float minPitch = -30f;
    [SerializeField] private float maxPitch =  70f;

    [Header("Distance")]
    [SerializeField] private float normalDistance   = 5f;
    [SerializeField] private float minDistance      = 1f;
    [SerializeField] private float maxDistance      = 48f;
    [SerializeField] private float scrollSensitivity = 2f;

    [Header("Smoothing")]
    [SerializeField] private float positionSmoothing = 12f;

    [Header("Collision")]
    [SerializeField] private bool      collisionDetection = true;
    [SerializeField] private float     collisionRadius    = 0.3f;
    [SerializeField] private LayerMask collisionLayers    = -1;

    // -------------------------------------------------------------------------
    // State
    // -------------------------------------------------------------------------

    private float yaw;
    private float pitch = 10f;      // Start a few degrees above the horizon
    private float currentDistance;
    private float desiredDistance;

    /// <summary>Horizontal look angle (degrees). Player controller reads this to rotate the body.</summary>
    public float Yaw => yaw;

    // -------------------------------------------------------------------------
    // Unity Messages
    // -------------------------------------------------------------------------

    void Start()
    {
        // Force these here so prefab-serialized values don't override code changes.
        // To tune, change these lines rather than the Inspector fields.
        maxDistance       = 48f;
        scrollSensitivity = 6f;

        currentDistance = normalDistance;
        desiredDistance = normalDistance;

        FindTarget();

        // Initialise yaw to match the player's starting rotation so the
        // camera spawns directly behind them rather than snapping.
        if (target != null)
            yaw = target.eulerAngles.y;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;
    }

    void LateUpdate()
    {
        // Re-acquire target if lost (e.g. after scene reload)
        if (target == null)
            FindTarget();

        // Re-lock cursor if a scene transition released it — but never fight a menu.
        if (!GroundPauseHUD.IsAnyMenuOpen && Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible   = false;
        }

        if (target == null) return;

        HandleMouseLook();
        HandleZoom();
        HandlePosition();
    }

    void FindTarget()
    {
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;

        target = player.transform;

        // If target was absent at Start() (player spawned at runtime), initialise yaw
        // now so the camera appears directly behind the player instead of at yaw=0.
        yaw = target.eulerAngles.y;
    }

    // -------------------------------------------------------------------------
    // Mouse Look
    // -------------------------------------------------------------------------

    void HandleMouseLook()
    {
        if (GroundPauseHUD.IsAnyMenuOpen) return;
        yaw   += Input.GetAxis("Mouse X") * mouseSensitivity;
        pitch -= Input.GetAxis("Mouse Y") * mouseSensitivity;
        pitch  = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    // -------------------------------------------------------------------------
    // Zoom
    // -------------------------------------------------------------------------

    void HandleZoom()
    {
        desiredDistance -= Input.GetAxis("Mouse ScrollWheel") * scrollSensitivity;
        desiredDistance  = Mathf.Clamp(desiredDistance, minDistance, maxDistance);
    }

    // -------------------------------------------------------------------------
    // Position & Rotation
    // -------------------------------------------------------------------------

    void HandlePosition()
    {
        // World-space point the camera orbits around
        Vector3 focusPos = target.position + focusOffset;

        // Spherical orbit: pitch/yaw → a direction vector pointing FROM focus TO camera
        Quaternion orbitRotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3    orbitDir      = orbitRotation * Vector3.back; // behind the focus

        // Collide: shrink distance if geometry is in the way
        float finalDistance = desiredDistance;
        if (collisionDetection)
        {
            if (Physics.SphereCast(focusPos, collisionRadius, orbitDir,
                                   out RaycastHit hit, desiredDistance, collisionLayers))
            {
                finalDistance = Mathf.Max(hit.distance - collisionRadius, minDistance);
            }
        }

        // Smooth the distance change (handles zoom and collision pop smoothly)
        currentDistance = Mathf.Lerp(currentDistance, finalDistance, positionSmoothing * Time.deltaTime);

        // Final camera position
        Vector3 desiredPos = focusPos + orbitDir * currentDistance;
        transform.position = Vector3.Lerp(transform.position, desiredPos, positionSmoothing * Time.deltaTime);

        // Always face the focus point
        transform.LookAt(focusPos, Vector3.up);
    }
}
