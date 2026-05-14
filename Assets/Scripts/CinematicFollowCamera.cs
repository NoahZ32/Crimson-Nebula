using UnityEngine;

public class ShipAttachedCamera : MonoBehaviour
{
    // The ship the camera will follow
    [Header("Target Ship")]
    public Transform shipRoot;

    // Local offset from the ship's position
    [Header("Local Offset")]
    public Vector3 localOffset = new Vector3(0f, 2f, -5f);

    // Zoom limits and sensitivity (scrollwheel)
    [Header("Zoom")]
    [Tooltip("Minimum distance (absolute) on the local Z axis")]
    public float minDistance = 20f;
    [Tooltip("Maximum distance (absolute) on the local Z axis")]
    public float maxDistance = 200f;
    [Tooltip("How strongly the scroll wheel changes distance")]
    public float scrollSensitivity = 20f;

    // Cinematic settings
    [Header("Cinematic Settings")]
    [Tooltip("How fast the camera catches up to rotation changes")]
    public float rotationSmoothSpeed = 5f;

    // Roll influence
    [Tooltip("How much ship roll affects the camera")]
    [Range(0f, 1f)]
    public float rollInfluence = 0.8f;

    // Acceleration lag
    [Tooltip("Small lag effect when accelerating/decelerating")]
    public float accelerationLag = 0.1f;

    // Position smoothing
    [Tooltip("How fast the camera catches up to position changes")]
    public float positionSmoothSpeed = 10f;

    // Internal state
    private Vector3 previousShipPosition;

    // Reference to the ship's Rigidbody
    private Rigidbody shipRb;

    // Start is called before the first frame update
    void Start()
    {
        // Validate shipRoot assignment
        if (!shipRoot)
        {
            Debug.LogError("ShipRoot not assigned to ShipAttachedCamera!");
            enabled = false;
            return;
        }

        shipRb = shipRoot.GetComponent<Rigidbody>();

        // Ensure Rigidbody is assigned
        if (!shipRb)
        {
            Debug.LogError("ShipAttachedCamera requires a Rigidbody on the shipRoot!");
            enabled = false;
            return;
        }

        // Initialize previous position
        previousShipPosition = shipRoot.position;
    }

    // LateUpdate is called after all Update functions have been called
    void LateUpdate()
    {
        // Handle scrollwheel zoom: scrolling down (negative value) will increase distance (zoom out)
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (!Mathf.Approximately(scroll, 0f))
        {
            // Work with absolute distance along local Z, keep camera behind the ship (negative Z)
            float distance = Mathf.Abs(localOffset.z);
            distance -= scroll * scrollSensitivity; // negative scroll -> distance increases (zoom out)
            distance = Mathf.Clamp(distance, minDistance, maxDistance);
            localOffset.z = -Mathf.Abs(distance);
        }

        // Calculate target position based on ship's position and rotation
        Vector3 targetPosition = shipRoot.position + shipRoot.rotation * localOffset;

        // Optional cinematic lag based on ship acceleration
        Vector3 shipVelocity = shipRb.linearVelocity;

        // Calculate acceleration offset
        Vector3 accelerationOffset = Vector3.ClampMagnitude(-shipVelocity * accelerationLag, 2f);

        //  Final target position with acceleration offset
        Vector3 finalPosition = targetPosition + accelerationOffset;

        //  Smoothly interpolate camera position
        transform.position = Vector3.Lerp(
            transform.position, // current position
            finalPosition,      // target position
            positionSmoothSpeed * Time.deltaTime // interpolation factor
            );

        // Calculate look target slightly ahead of the ship
        Vector3 lookTarget = shipRoot.position + shipRoot.forward * 10f;

        // Apply ship roll influence
        Quaternion desiredRotation = Quaternion.LookRotation(
            lookTarget - transform.position, // forward direction
            Vector3.Lerp(Vector3.up, shipRoot.up, rollInfluence) // up direction with roll influence
        );

        // Smoothly interpolate camera rotation
        transform.rotation = Quaternion.Slerp(
            transform.rotation, //  current rotation
            desiredRotation, // target rotation
            rotationSmoothSpeed * Time.deltaTime // interpolation factor
        );

        // Update previous ship position for next frame
        previousShipPosition = shipRoot.position;
    }
}