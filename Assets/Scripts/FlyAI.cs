using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class FlyChasePlayer : MonoBehaviour
{
    [Header("Target")]
    public Transform player;

    [Header("Movement Settings")]
    public float movementSpeed = 2f;  // How fast the fly moves forward
    public float pitchSpeed = 60f;    // Rotation speed in degrees per second
    public float yawSpeed = 60f;      // Rotation speed in degrees per second

    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.angularDamping = 0f;
        rb.linearDamping = 0f;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
    }

    void FixedUpdate()
    {
        if (!player) return;

        // --- Direction to player ---
        Vector3 targetDirection = (player.position - transform.position).normalized;

        // --- Current rotation ---
        Vector3 currentForward = transform.forward;

        // --- Calculate desired rotation ---
        Quaternion desiredRotation = Quaternion.LookRotation(targetDirection, transform.up);

        // --- Smoothly rotate around pitch and yaw ---
        Vector3 euler = desiredRotation.eulerAngles;
        Vector3 currentEuler = transform.rotation.eulerAngles;

        float pitch = Mathf.MoveTowardsAngle(currentEuler.x, euler.x, pitchSpeed * Time.fixedDeltaTime);
        float yaw = Mathf.MoveTowardsAngle(currentEuler.y, euler.y, yawSpeed * Time.fixedDeltaTime);

        Quaternion smoothedRotation = Quaternion.Euler(pitch, yaw, 0f); // roll stays 0
        rb.MoveRotation(smoothedRotation);

        // --- Move forward ---
        rb.linearVelocity = transform.forward * movementSpeed;
    }
}
