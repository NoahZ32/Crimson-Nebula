using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs in PlanetOneSurface after terrain generation completes.
/// Applies reddish alien-sun lighting and ambient tint across the whole scene.
/// Auto-created via RuntimeInitializeOnLoadMethod so no manual scene setup is needed.
/// </summary>
public class PlanetSurfaceSetup : MonoBehaviour
{
    // ── Alien sun colour — warm orange-red ───────────────────────────────────
    private static readonly Color SunColor     = new Color(1.00f, 0.68f, 0.50f);
    private static readonly Color AmbientColor = new Color(0.22f, 0.10f, 0.07f);

    private const float SunIntensity     = 1.15f;
    private const float AmbientIntensity = 0.75f;

    // ── Auto-create ───────────────────────────────────────────────────────────

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (SceneManager.GetActiveScene().name != "PlanetOneSurface") return;
        if (FindObjectOfType<PlanetSurfaceSetup>() != null) return;

        var go = new GameObject("PlanetSurfaceSetup");
        go.AddComponent<PlanetSurfaceSetup>();
    }

    // ── Unity ─────────────────────────────────────────────────────────────────

    void OnEnable()
    {
        TerrainGenerator gen = FindObjectOfType<TerrainGenerator>();
        if (gen != null)
            gen.OnTerrainGenerated += OnTerrainReady;
        else
            // Terrain may already exist (editor play from planet scene directly).
            ApplyLighting();
    }

    void OnDisable()
    {
        TerrainGenerator gen = FindObjectOfType<TerrainGenerator>();
        if (gen != null)
            gen.OnTerrainGenerated -= OnTerrainReady;
    }

    // ── Callback ──────────────────────────────────────────────────────────────

    private void OnTerrainReady(Terrain _) => ApplyLighting();

    // ── Lighting ──────────────────────────────────────────────────────────────

    private static void ApplyLighting()
    {
        // Directional light — alien sun.
        foreach (Light light in FindObjectsOfType<Light>())
        {
            if (light.type == LightType.Directional)
            {
                light.color     = SunColor;
                light.intensity = SunIntensity;
                break;
            }
        }

        // Ambient — flat reddish-brown fill.
        RenderSettings.ambientMode      = AmbientMode.Flat;
        RenderSettings.ambientLight     = AmbientColor;
        RenderSettings.ambientIntensity = AmbientIntensity;

        // Fog tint — thin reddish haze.
        RenderSettings.fog          = true;
        RenderSettings.fogColor     = new Color(0.30f, 0.14f, 0.09f);
        RenderSettings.fogMode      = FogMode.ExponentialSquared;
        RenderSettings.fogDensity   = 0.004f;
    }
}
