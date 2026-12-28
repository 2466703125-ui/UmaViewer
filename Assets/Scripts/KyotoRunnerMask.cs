using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// A coverage texture for the Yodo composite only. Match the opaque camera
// depth per sample, including poses, cutouts and foreground occluders.
// Do not claim a character stencil bit or change asset-bundle materials.
internal sealed class KyotoRunnerMask : ScriptableRenderPass, IDisposable
{
    static readonly int MaskId = Shader.PropertyToID("_YodoRunner");
    readonly Camera owner;
    readonly Material climate, marker;
    readonly List<(SkinnedMeshRenderer skin, int slot)> parts = new List<(SkinnedMeshRenderer, int)>();
    RTHandle mask;
    internal bool Bypass { get; set; } // same-frame checks
    internal int Draws { get; private set; }
    internal RenderTexture Coverage => mask?.rt;

    internal KyotoRunnerMask(Transform root, Camera owner, Material climate)
    {
        this.owner = owner;
        this.climate = climate;
        renderPassEvent = RenderPassEvent.AfterRenderingOpaques + 2;
        var shader = Resources.Load<Shader>("KyotoRunnerMask");
        if (!shader || !shader.isSupported || !SystemInfo.IsFormatSupported(GraphicsFormat.R8_UNorm, FormatUsage.Render))
        {
            Debug.LogWarning("[Kyoto] Runner coverage unavailable on this device");
            return;
        }
        foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (!skin.sharedMesh) continue;
            var mats = skin.sharedMaterials;
            int count = Mathf.Min(skin.sharedMesh.subMeshCount, mats.Length);
            for (int i = 0; i < count; i++)
                if (mats[i] && mats[i].renderQueue <= 2500) parts.Add((skin, i));
        }
        if (parts.Count == 0) return;
        marker = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        RenderPipelineManager.beginCameraRendering += Before;
    }

    void Before(ScriptableRenderContext context, Camera camera)
    {
        if (camera != owner || !climate || !marker) return;
        camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
    }

    public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData data)
    {
        var desc = data.cameraData.cameraTargetDescriptor;
        desc.depthBufferBits = 0;
        desc.graphicsFormat = GraphicsFormat.R8_UNorm;
        desc.bindMS = false;
        desc.memoryless = RenderTextureMemoryless.None;
        // The depth attachment and coverage must have identical sample counts.
        if (SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc) != desc.msaaSamples)
            desc.graphicsFormat = GraphicsFormat.R8G8B8A8_UNorm;
        RenderingUtils.ReAllocateIfNeeded(ref mask, desc, FilterMode.Point, TextureWrapMode.Clamp, name: "Yodo runner coverage");
        ConfigureTarget(mask, data.cameraData.renderer.cameraDepthTargetHandle);
        ConfigureClear(ClearFlag.Color, Color.black);
        if (climate.GetTexture(MaskId) != mask.rt) climate.SetTexture(MaskId, mask.rt);
    }

    public override void Execute(ScriptableRenderContext context, ref RenderingData data)
    {
        // Keep the same render targets when comparing frames. The cleared
        // mask represents the original full-screen course treatment.
        if (Bypass || data.cameraData.camera != owner || !marker) return;
        var cmd = CommandBufferPool.Get("Kyoto runner coverage");
        try
        {
            foreach (var part in parts)
            {
                var skin = part.skin;
                if (!skin || !skin.enabled || skin.forceRenderingOff || !skin.gameObject.activeInHierarchy ||
                    skin.shadowCastingMode == ShadowCastingMode.ShadowsOnly ||
                    (owner.cullingMask & (1 << skin.gameObject.layer)) == 0) continue;
                cmd.DrawRenderer(skin, marker, part.slot, 0);
                Draws++;
            }
            context.ExecuteCommandBuffer(cmd);
        }
        finally { CommandBufferPool.Release(cmd); }
    }

    public void Dispose()
    {
        RenderPipelineManager.beginCameraRendering -= Before;
        if (climate) climate.SetTexture(MaskId, null);
        mask?.Release();
        mask = null;
        if (marker) UnityEngine.Object.Destroy(marker);
    }
}
