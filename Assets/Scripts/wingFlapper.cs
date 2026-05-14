using UnityEngine;

public class FlyWingFlap : MonoBehaviour
{
    [Header("Wing References (4 wings)")]
    public Transform wingFrontLeft;
    public Transform wingFrontRight;
    public Transform wingBackLeft;
    public Transform wingBackRight;

    [Header("Flap Settings")]
    public float flapAngle = 30f;    // Maximum rotation in degrees
    public float flapSpeed = 10f;    // How fast wings flap

    [Header("Optional: Flap Axis")]
    public Vector3 flapAxis = Vector3.forward; // axis each wing rotates around (default Z)

    // Store initial local rotations
    private Quaternion wingFLStart, wingFRStart, wingBLStart, wingBRStart;

    void Start()
    {
        if (!wingFrontLeft || !wingFrontRight || !wingBackLeft || !wingBackRight)
        {
            Debug.LogError("FlyWingFlap: Assign all four wing Transforms!");
            enabled = false;
            return;
        }

        wingFLStart = wingFrontLeft.localRotation;
        wingFRStart = wingFrontRight.localRotation;
        wingBLStart = wingBackLeft.localRotation;
        wingBRStart = wingBackRight.localRotation;
    }

    void Update()
    {
        float flap = Mathf.Sin(Time.time * flapSpeed) * flapAngle;

        // Front wings (mirror left/right)
        wingFrontLeft.localRotation = wingFLStart * Quaternion.AngleAxis(flap, flapAxis);
        wingFrontRight.localRotation = wingFRStart * Quaternion.AngleAxis(-flap, flapAxis);

        // Back wings (mirror left/right)
        wingBackLeft.localRotation = wingBLStart * Quaternion.AngleAxis(flap, flapAxis);
        wingBackRight.localRotation = wingBRStart * Quaternion.AngleAxis(-flap, flapAxis);
    }
}
