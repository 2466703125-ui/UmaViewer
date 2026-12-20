using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Owned by the natural preview. URP 14 reads the stack post-process flag
// before beginCameraRendering, then reads the asset's scale inside that event.
internal sealed class SapporoReconstruction : IDisposable
{
    readonly Camera camera;
    readonly UniversalAdditionalCameraData data;
    readonly bool supportsTaa,supportsFsr;
    bool disposed,prepared,cut=true;
    bool post,msaa,dynamicScale;
    DepthTextureMode depth;
    AntialiasingMode aa;
    TemporalAA.Settings savedTaa,previewTaa;
    UniversalRenderPipelineAsset activeAsset;
    float scale,sharpness;
    UpscalingFilterSelection filter;
    bool overrideSharpness;

    public int Mode {get;}
    public bool Temporal {get;private set;}
    public bool Upscaled {get;private set;}

    public SapporoReconstruction(Camera cam,int mode)
    {
        Mode=mode;
        camera=cam;
        if(!cam || mode<1 || mode>3) return;
        // Summer() already owns this component and its opaque/depth options.
        data=cam.GetComponent<UniversalAdditionalCameraData>();
        if(!data || !HasShader("UberPost")) return;
        supportsTaa=mode!=3 && SystemInfo.supportsMotionVectors && HasShader("TemporalAA")
            && HasShader("CameraMotionVectors") && HasShader("ObjectMotionVectors");
        supportsFsr=mode!=1 && FSRUtils.IsSupported() && HasShader("Scaling Setup")
            && HasShader("Edge Adaptive Spatial Upsampling") && HasShader("FinalPost");
        if(!supportsTaa && !supportsFsr) return;

        previewTaa=TemporalAA.Settings.Create();
        previewTaa.quality=TemporalAAQuality.High;
        previewTaa.baseBlendFactor=.86f;
        previewTaa.varianceClampScale=.86f;
        previewTaa.mipBias=supportsFsr ? -.32f : -.14f;
        // FSR's EASU converts the gamma project to linear before RCAS.
        // Native TAA needs no separate linear-input sharpening pass.
        previewTaa.contrastAdaptiveSharpening=0;
        SelectMode();
        RenderPipelineManager.beginContextRendering+=BeforeContext;
        RenderPipelineManager.beginCameraRendering+=BeforeCamera;
        RenderPipelineManager.endCameraRendering+=AfterCamera;
        RenderPipelineManager.endContextRendering+=AfterContext;
    }

    static bool HasShader(string name)
    {
        var shader=Shader.Find("Hidden/Universal Render Pipeline/"+name);
        return shader && shader.isSupported;
    }

    void SelectMode()
    {
        // Even a disabled overlay in the list invalidates URP's TAA. Scaling
        // a stacked camera would also scale its UI, so leave that stack alone.
        bool eligible=camera && data && camera.cameraType==CameraType.Game && !camera.stereoEnabled
            && UniversalRenderPipeline.asset && data.renderType==CameraRenderType.Base
            && data.scriptableRenderer is UniversalRenderer && data.cameraStack?.Count==0;
        Temporal=eligible && supportsTaa;
        Upscaled=eligible && supportsFsr;
        if(!Temporal) cut=true;
    }

    public void ResetHistory() => cut=true;

    void BeforeContext(ScriptableRenderContext context,List<Camera> cameras)
    {
        // Also recover if a renderer aborted before the previous end callback.
        Restore();
        if(disposed || !camera || !cameras.Contains(camera)) return;
        SelectMode();
        if(!Temporal && !Upscaled) return;
        post=data.renderPostProcessing;
        aa=data.antialiasing;
        savedTaa=data.taaSettings;
        msaa=camera.allowMSAA;
        dynamicScale=camera.allowDynamicResolution;
        depth=camera.depthTextureMode;
        prepared=true;
        data.renderPostProcessing=true;
        data.antialiasing=Temporal ? AntialiasingMode.TemporalAntiAliasing : AntialiasingMode.None;
        camera.allowDynamicResolution=false;
        // URP computes its intermediate sample count independently of the
        // presentation RT, including when CheckFrames uses a 4x target.
        camera.allowMSAA=!Temporal;
        if(Temporal)
        {
            camera.depthTextureMode|=DepthTextureMode.Depth|DepthTextureMode.MotionVectors;
            data.taaSettings=previewTaa;
            if(cut && !data.resetHistory) data.resetHistory=true;
            cut=false;
        }
    }

    void BeforeCamera(ScriptableRenderContext context,Camera cam)
    {
        if(activeAsset) Restore();
        if(!prepared || cam!=camera) return;
        var asset=UniversalRenderPipeline.asset;
        if(!asset) { Restore(); return; }
        scale=asset.renderScale;
        filter=asset.upscalingFilter;
        overrideSharpness=asset.fsrOverrideSharpness;
        sharpness=asset.fsrSharpness;
        activeAsset=asset;
        asset.renderScale=Upscaled ? .77f : 1f;
        asset.upscalingFilter=Upscaled ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Linear;
        if(Upscaled)
        {
            asset.fsrOverrideSharpness=true;
            asset.fsrSharpness=Temporal ? .76f : .63f;
        }
    }

    void AfterCamera(ScriptableRenderContext context,Camera cam)
    {
        if(cam==camera) Restore();
    }

    void AfterContext(ScriptableRenderContext context,List<Camera> cameras) => Restore();

    void Restore()
    {
        if(activeAsset)
        {
            activeAsset.renderScale=scale;
            activeAsset.upscalingFilter=filter;
            activeAsset.fsrOverrideSharpness=overrideSharpness;
            activeAsset.fsrSharpness=sharpness;
        }
        activeAsset=null;
        if(!prepared) return;
        prepared=false;
        if(camera)
        {
            camera.allowMSAA=msaa;
            camera.allowDynamicResolution=dynamicScale;
            camera.depthTextureMode=depth;
        }
        if(data)
        {
            // Keep URP's consumed reset counter and jitter offset between
            // preview frames, separate from the camera's original settings.
            if(Temporal) previewTaa=data.taaSettings;
            data.taaSettings=savedTaa;
            data.antialiasing=aa;
            data.renderPostProcessing=post;
        }
    }

    public void Dispose()
    {
        if(disposed) return;
        disposed=true;
        RenderPipelineManager.beginContextRendering-=BeforeContext;
        RenderPipelineManager.beginCameraRendering-=BeforeCamera;
        RenderPipelineManager.endCameraRendering-=AfterCamera;
        RenderPipelineManager.endContextRendering-=AfterContext;
        Restore();
        Temporal=Upscaled=false;
    }
}
