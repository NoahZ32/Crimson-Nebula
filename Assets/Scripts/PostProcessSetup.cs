using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Programmatically creates a URP Global Volume with Bloom, Vignette,
/// Color Adjustments, and Film Grain on the first scene load.
/// DontDestroyOnLoad keeps the Volume alive across all scenes.
///
/// Requires "Post Processing" enabled on the URP Camera in the scene.
/// </summary>
public class PostProcessSetup : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
        if (FindObjectOfType<PostProcessSetup>() != null) return;

        var go = new GameObject("GlobalPostProcess");
        DontDestroyOnLoad(go);
        go.AddComponent<PostProcessSetup>();
    }

    void Awake()
    {
        Volume vol   = gameObject.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 1f;

        VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();

        // ── Bloom ─────────────────────────────────────────────────────────────
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(0.85f);
        bloom.intensity.Override(0.55f);
        bloom.scatter.Override(0.65f);
        bloom.highQualityFiltering.Override(false);

        // ── Vignette ──────────────────────────────────────────────────────────
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.32f);
        vignette.smoothness.Override(0.45f);
        vignette.rounded.Override(true);

        // ── Color Adjustments ─────────────────────────────────────────────────
        var ca = profile.Add<ColorAdjustments>(true);
        ca.postExposure.Override(-0.15f);
        ca.contrast.Override(12f);
        ca.colorFilter.Override(new Color(0.88f, 0.93f, 1.00f));
        ca.saturation.Override(-8f);

        // ── Film Grain ────────────────────────────────────────────────────────
        var grain = profile.Add<FilmGrain>(true);
        grain.type.Override(FilmGrainLookup.Thin1);
        grain.intensity.Override(0.12f);
        grain.response.Override(0.85f);

        vol.profile = profile;
    }
}
