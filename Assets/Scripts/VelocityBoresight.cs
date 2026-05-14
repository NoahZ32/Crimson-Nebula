using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class DualVelocityBoresight : MonoBehaviour
{
    [Header("Ship & Camera")]
    public Rigidbody shipRb;
    public Camera playerCamera;

    [Header("Player Controller")]
    public PlayerController playerController; // Must have ThrottleNormalized property

    [Header("Reticles")]
    public RectTransform velocityReticle;
    public RectTransform leadReticle;

    [Header("Throttle Bar (Screen-Space, ship-relative)")]
    public RectTransform throttleBar;      // Same line sprite as reticles
    public float maxBarWidth = 400f;       // Full width at max throttle
    public float barHeight = 4f;           // Constant height
    public float verticalShipOffset = 20f; // Pixels below ship reticles
    public float smoothSpeed = 5f;         // Lerp speed for smooth growth and movement

    [Header("Reticle Settings")]
    public float projectionDistance = 50f;
    public float leadTime = 0.5f;
    public float screenClampPadding = 30f;
    public float minVelocityThreshold = 0.05f;

    private float displayedThrottle = 0f;

    void LateUpdate()
    {
        if (!shipRb || !playerCamera || !playerController) return;

        // --- Update reticles ---
        if (velocityReticle && leadReticle)
        {
            UpdateReticle(velocityReticle, shipRb.linearVelocity, false);
            UpdateReticle(leadReticle, shipRb.linearVelocity, true);
        }

        // --- Update throttle bar ---
        if (throttleBar)
            UpdateThrottleBar();
    }

    private void UpdateReticle(RectTransform reticle, Vector3 velocity, bool isLead)
    {
        Vector3 direction = velocity.sqrMagnitude >= minVelocityThreshold ? velocity.normalized : shipRb.transform.forward;

        Vector3 worldPos = shipRb.position + direction * projectionDistance;
        if (isLead) worldPos += velocity * leadTime;

        Vector3 screenPos = playerCamera.WorldToScreenPoint(worldPos);

        if (screenPos.z < 0)
        {
            reticle.gameObject.SetActive(false);
            return;
        }

        reticle.gameObject.SetActive(true);

        screenPos.x = Mathf.Clamp(screenPos.x, screenClampPadding, Screen.width - screenClampPadding);
        screenPos.y = Mathf.Clamp(screenPos.y, screenClampPadding, Screen.height - screenClampPadding);

        reticle.position = Vector3.Lerp(reticle.position, screenPos, smoothSpeed * Time.deltaTime);
    }

    private void UpdateThrottleBar()
    {
        // Smooth throttle interpolation
        float targetThrottle = playerController.ThrottleNormalized;
        displayedThrottle = Mathf.Lerp(displayedThrottle, targetThrottle, smoothSpeed * Time.deltaTime);

        // Enforce horizontal growth
        throttleBar.localRotation = Quaternion.identity;
        throttleBar.localScale = Vector3.one;
        throttleBar.pivot = new Vector2(0.5f, 0.5f);
        throttleBar.sizeDelta = new Vector2(displayedThrottle * maxBarWidth, barHeight);

        // Position relative to ship's screen position
        Vector3 shipScreenPos = playerCamera.WorldToScreenPoint(shipRb.position);

        // Only show if in front of camera
        if (shipScreenPos.z < 0)
        {
            throttleBar.gameObject.SetActive(false);
            return;
        }

        shipScreenPos.y -= verticalShipOffset; // offset downward from ship
        throttleBar.position = Vector3.Lerp(throttleBar.position, shipScreenPos, smoothSpeed * Time.deltaTime);

        // Show/hide at zero throttle
        throttleBar.gameObject.SetActive(displayedThrottle > 0.01f);
    }
}