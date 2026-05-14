using UnityEngine;
using TMPro;

/// <summary>
/// Trigger zone for planet entry. Detects when player ship enters and loads planet surface scene.
/// Attach to a sphere collider around your planet prefab.
/// </summary>
[RequireComponent(typeof(SphereCollider))]
public class PlanetEntryTrigger : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string planetSceneName = "PlanetOneSurface";
    [Tooltip("Which planet this trigger leads to. Passed to WorldSpawner so it can select the right prefab set.")]
    [SerializeField] private int planetId = 1;
    [SerializeField] private float entryDistance = 50f; // Distance at which trigger activates

    [Header("UI Prompt")]
    [SerializeField] private GameObject promptUI; // Optional UI element to show "Press [key] to land"
    [SerializeField] private KeyCode landingKey = KeyCode.F;
    [SerializeField] private bool requireKeyPress = false; // If false, auto-lands on entry

    [Header("Visual Feedback")]
    [SerializeField] private Color highlightColor = Color.cyan;
    [SerializeField] private Renderer planetRenderer; // Optional: highlight planet when in range

    private bool playerInRange = false;
    private PlayerStats playerStatsReference;
    private Color originalColor;
    private Material planetMaterial;

    void Start()
    {
        // Setup sphere collider
        SphereCollider trigger = GetComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = entryDistance;

        // Hide prompt initially
        if (promptUI != null)
        {
            promptUI.SetActive(false);
        }

        // Get planet material for highlighting
        if (planetRenderer != null)
        {
            planetMaterial = planetRenderer.material;
            originalColor = planetMaterial.color;
        }
    }

    void Update()
    {
        // Check for landing key press
        if (playerInRange && requireKeyPress && Input.GetKeyDown(landingKey))
        {
            LandOnPlanet();
        }
    }

    void OnTriggerEnter(Collider other)
    {
        // Check root GameObject for Player tag (handles child colliders)
        GameObject rootObject = other.transform.root.gameObject;
        
        if (rootObject.CompareTag("Player"))
        {
            playerInRange = true;
            playerStatsReference = rootObject.GetComponent<PlayerStats>();

            // Show prompt
            if (promptUI != null)
            {
                promptUI.SetActive(true);
            }

            // Highlight planet
            if (planetMaterial != null)
            {
                planetMaterial.color = highlightColor;
            }

            // Auto-land if not requiring key press
            if (!requireKeyPress)
            {
                LandOnPlanet();
            }
        }
    }

    void OnTriggerExit(Collider other)
    {
        // Check root GameObject for Player tag (handles child colliders)
        GameObject rootObject = other.transform.root.gameObject;
        
        if (rootObject.CompareTag("Player"))
        {
            playerInRange = false;

            // Hide prompt
            if (promptUI != null)
            {
                promptUI.SetActive(false);
            }

            // Reset planet color
            if (planetMaterial != null)
            {
                planetMaterial.color = originalColor;
            }
        }
    }

    private void LandOnPlanet()
    {
        // Ensure scene transition manager exists
        if (SceneTransitionManager.Instance == null)
        {
            Debug.LogError("SceneTransitionManager not found! Please add it to the DemoScene.");
            return;
        }

        // Load planet scene with player stats and planet identity.
        SceneTransitionManager.Instance.LoadScene(planetSceneName, playerStatsReference, planetId);
    }

    void OnDrawGizmosSelected()
    {
        // Visualize trigger radius in editor
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, entryDistance);
    }
}
