using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
public class FlyStabilizer : MonoBehaviour
{
    [Header("Stabilization Settings")]
    public float rollStabilizationSpeed = 5f;    // How quickly roll corrects
    public float pitchStabilizationSpeed = 5f;   // How quickly pitch corrects
    public float angularDamping = 0.8f;          // Damp sudden spins
    public float velocityDamping = 0.95f;        // Damp residual velocity

    [Header("Activation")]
    public bool autoStabilize = true;            // Always stabilize
    public bool stabilizeAfterImpact = true;     // Only stabilize after collisions

    private Rigidbody rb;
    private bool active = false;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (!rb)
            Debug.LogError("FlyStabilizer requires a Rigidbody!");
    }

    void FixedUpdate()
    {
        if (!rb) return;

        if (autoStabilize || active)
        {
            StabilizeFly();
        }
    }

    private void StabilizeFly()
    {
        // 1. Damp angular velocity
        rb.angularVelocity *= angularDamping;

        // 2. Damp linear velocity slightly
        rb.linearVelocity *= velocityDamping;

        // 3. Correct roll and pitch
        Vector3 euler = rb.rotation.eulerAngles;

        float roll = Mathf.DeltaAngle(0f, euler.z);
        float pitch = Mathf.DeltaAngle(0f, euler.x);

        float correctedRoll = Mathf.Lerp(roll, 0f, rollStabilizationSpeed * Time.fixedDeltaTime);
        float correctedPitch = Mathf.Lerp(pitch, 0f, pitchStabilizationSpeed * Time.fixedDeltaTime);

        Quaternion targetRotation = Quaternion.Euler(correctedPitch, euler.y, correctedRoll);
        rb.MoveRotation(targetRotation);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (stabilizeAfterImpact)
        {
            active = true;
        }
    }
}
