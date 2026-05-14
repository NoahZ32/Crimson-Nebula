using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.RenderGraphModule;

/// <summary>
/// URP 17 (Unity 6) full-screen VHS post-process effect.
///
/// SETUP — one time in the Editor:
///   1. Select Assets/Settings/PC_Renderer.asset  (and Mobile_Renderer if used).
///   2. Inspector → Add Renderer Feature → VHS Renderer Feature.
///   3. Tune the sliders.
///
/// Applies to every camera using the renderer, covering both scenes.
/// </summary>
public class VHSRendererFeature : ScriptableRendererFeature
{
    [System.Serializable]
    public class Settings
    {
        [Range(0f, 1f)] public float chromaStrength   = 0.85f;
        [Range(0f, 1f)] public float scanlineStrength = 0.85f;
        [Range(0f, 1f)] public float noiseStrength    = 0.75f;
        [Range(0f, 1f)] public float warpStrength     = 0.80f;
        [Range(0f, 1f)] public float redHue           = 0.75f;
        public RenderPassEvent passEvent = RenderPassEvent.AfterRenderingPostProcessing;
    }

    public Settings settings = new Settings();

    private VHSPass  _pass;
    private Material _mat;

    static readonly int s_Chroma   = Shader.PropertyToID("_VHS_ChromaStrength");
    static readonly int s_Scanline = Shader.PropertyToID("_VHS_ScanlineStrength");
    static readonly int s_Noise    = Shader.PropertyToID("_VHS_NoiseStrength");
    static readonly int s_Warp     = Shader.PropertyToID("_VHS_WarpStrength");
    static readonly int s_Red      = Shader.PropertyToID("_VHS_RedHue");

    public override void Create()
    {
        Shader sh = Shader.Find("Custom/VHSEffect");
        if (sh == null)
        {
            Debug.LogError("[VHSRendererFeature] Shader 'Custom/VHSEffect' not found — " +
                           "ensure VHSEffect.shader is in Assets/Shaders/ and compiled.");
            return;
        }
        _mat  = CoreUtils.CreateEngineMaterial(sh);
        _pass = new VHSPass(settings.passEvent);
        Debug.Log("[VHSRendererFeature] Created OK — shader found, pass ready.");
    }

    public override void AddRenderPasses(ScriptableRenderer renderer,
                                         ref RenderingData renderingData)
    {
        if (_mat == null || _pass == null) return;
        var ct = renderingData.cameraData.cameraType;
        if (ct == CameraType.Preview || ct == CameraType.Reflection) return;

        _mat.SetFloat(s_Chroma,   settings.chromaStrength);
        _mat.SetFloat(s_Scanline, settings.scanlineStrength);
        _mat.SetFloat(s_Noise,    settings.noiseStrength);
        _mat.SetFloat(s_Warp,     settings.warpStrength);
        _mat.SetFloat(s_Red,      settings.redHue);

        _pass.SetMaterial(_mat);
        renderer.EnqueuePass(_pass);
    }

    protected override void Dispose(bool disposing) => CoreUtils.Destroy(_mat);

    // ─────────────────────────────────────────────────────────────────────────
    // Render pass — URP 17 Render Graph using AddRasterRenderPass
    // ─────────────────────────────────────────────────────────────────────────

    private class VHSPass : ScriptableRenderPass
    {
        private Material _mat;

        public VHSPass(RenderPassEvent evt) { renderPassEvent = evt; }
        public void SetMaterial(Material m) { _mat = m; }

        // Two separate PassData types keep the static lambdas unambiguous.
        private class CopyData  { public TextureHandle src; }
        private class ApplyData { public TextureHandle src; public Material mat; }

        public override void RecordRenderGraph(RenderGraph rg, ContextContainer frame)
        {
            if (_mat == null) return;

            var res = frame.Get<UniversalResourceData>();

            if (res.isActiveTargetBackBuffer)
            {
                // Camera is rendering directly to the backbuffer — post-processing must be
                // enabled on the URP camera for an intermediate target to exist.
                Debug.LogWarning("[VHSRendererFeature] isActiveTargetBackBuffer=true — " +
                                 "enable Post Processing on the URP camera.");
                return;
            }

            TextureHandle active = res.activeColorTexture;

            // Temp texture — same format as the active colour buffer.
            var desc         = rg.GetTextureDesc(active);
            desc.name        = "VHS_SourceCopy";
            desc.clearBuffer = false;
            TextureHandle copy = rg.CreateTexture(desc);

            // ── Pass 1: copy active colour → temp ─────────────────────────────
            // Reads active, writes to copy.  Plain full-screen blit, no material.
            using (var builder = rg.AddRasterRenderPass<CopyData>("VHS_CopySrc", out var d))
            {
                d.src = active;
                builder.UseTexture(active, AccessFlags.Read);
                builder.SetRenderAttachment(copy, 0, AccessFlags.Write);
                builder.AllowPassCulling(false);

                builder.SetRenderFunc(static (CopyData data, RasterGraphContext ctx) =>
                    Blitter.BlitTexture(ctx.cmd, data.src,
                                        new Vector4(1f, 1f, 0f, 0f), 0, false));
            }

            // ── Pass 2: apply VHS from temp → active colour ────────────────────
            // Reads copy (clean frame), writes VHS result back to active.
            using (var builder = rg.AddRasterRenderPass<ApplyData>("VHS_Apply", out var d))
            {
                d.src = copy;
                d.mat = _mat;
                builder.UseTexture(copy, AccessFlags.Read);
                builder.SetRenderAttachment(active, 0, AccessFlags.Write);
                builder.AllowPassCulling(false);

                builder.SetRenderFunc(static (ApplyData data, RasterGraphContext ctx) =>
                    Blitter.BlitTexture(ctx.cmd, data.src,
                                        new Vector4(1f, 1f, 0f, 0f), data.mat, 0));
            }
        }
    }
}
