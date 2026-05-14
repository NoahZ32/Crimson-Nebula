using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class ShipStabilizer : MonoBehaviour
{
    [Header("Stabilization Settings")]
    public float rollStabilizationSpeed = 2f;
    public float pitchStabilizationSpeed = 1f;
    public float yawDamping = 0.5f;
    public float velocityDamping = 0.9f;

    [Header("Activation")]
    public bool autoActivate = false; // always stabilize or only on impact
    public float stabilizeDuration = 3f; // seconds to stabilize after impact

    private Rigidbody rb;
    private PlayerController playerController;

    private float stabilizeTimer = 0f;
    private bool active = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        playerController = GetComponent<PlayerController>();
        if (!rb)
            Debug.LogError("ShipStabilizer requires a Rigidbody!");
    }

    void FixedUpdate()
    {
        if (!rb || !playerController) return;

        // Always damp angular and linear velocity slightly
        rb.angularVelocity *= yawDamping;
        rb.linearVelocity *= velocityDamping;

        // Only stabilize if active timer is running or autoActivate
        if (autoActivate || active)
        {
            StabilizeShip();
            stabilizeTimer -= Time.fixedDeltaTime;
            if (stabilizeTimer <= 0f)
                active = false;
        }
    }

    private void StabilizeShip()
    {
        Vector3 currentEuler = rb.rotation.eulerAngles;

        // Convert to -180..180
        float pitch = Mathf.DeltaAngle(0f, currentEuler.x);
        float yaw = Mathf.DeltaAngle(0f, currentEuler.y);

        // Only stabilize pitch, ignore roll entirely
        float pitchCorrection = Mathf.Lerp(pitch, 0f, pitchStabilizationSpeed * Time.fixedDeltaTime);

        Quaternion targetRotation = Quaternion.Euler(pitchCorrection, currentEuler.y, currentEuler.z);
        rb.MoveRotation(targetRotation);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Obstacle"))
        {
            active = true;
            stabilizeTimer = stabilizeDuration;
        }
    }
}
