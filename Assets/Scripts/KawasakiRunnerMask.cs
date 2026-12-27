using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// The climate pass reconstructs normals and ground detail from scene depth.
// Use the visible skinned samples only, never a screen rectangle, character
// stencil ID or a second copy of the character materials.
internal sealed class KawasakiRunnerMask : ScriptableRenderPass, IDisposable
{
    static readonly int MaskId=Shader.PropertyToID("_KawasakiRunner");
    static readonly int CoverId=Shader.PropertyToID("_RunnerShelter");
    static readonly int SunId=Shader.PropertyToID("_SapporoSun");
    static readonly int LightId=Shader.PropertyToID("_MainLightPosition");
    readonly MaterialPropertyBlock previous=new MaterialPropertyBlock(),lit=new MaterialPropertyBlock();
    Renderer litFace;
    int faceIndex=-1;
    readonly Camera owner;
    readonly HanshinArchitecture site;
    readonly Material climate,ink;
    readonly List<(SkinnedMeshRenderer renderer,int slot)> parts=new List<(SkinnedMeshRenderer,int)>();
    UmaContainerCharacter runner;
    RTHandle mask;
    bool disposed;
    internal int Draws { get; private set; }

    internal KawasakiRunnerMask(Camera camera,HanshinArchitecture architecture,Material composite)
    {
        owner=camera;
        site=architecture;
        climate=composite;
        renderPassEvent=RenderPassEvent.AfterRenderingOpaques+2;
        var shader=Resources.Load<Shader>("KawasakiRunnerMask");
        if(!shader||!shader.isSupported)throw new InvalidOperationException("Missing Kawasaki runner mask shader");
        ink=new Material(shader){hideFlags=HideFlags.HideAndDontSave};
        RenderPipelineManager.beginCameraRendering+=Before;
        RenderPipelineManager.endCameraRendering+=After;
    }

    // The stock face ramp can leave isolated lit polygons on the cheek
    // and nose when the character faces away from the viewer's key light.
    // Bias the light towards the head for this camera's skin draw only.
    void LightFace(float shelter)
    {
        var head=runner.HeadToonBaseTransform;
        var face=runner.FaceRenderer;
        if(faceIndex<0||!head||!face||!face.enabled||face.forceRenderingOff)return;
        face.GetPropertyBlock(previous,faceIndex);
        // A per-slot block takes priority over per-renderer expression values.
        // Carry the active block across without changing either original.
        if(previous.isEmpty)face.GetPropertyBlock(lit);
        else face.GetPropertyBlock(lit,faceIndex);
        var front=runner.FlipFaceForward?-head.forward:head.forward;
        var sun=(Vector3)Shader.GetGlobalVector(SunId);
        var key=(front+.37f*head.up+.18f*(1-shelter)*sun).normalized;
        lit.SetVector(LightId,new Vector4(key.x,key.y,key.z,0));
        face.SetPropertyBlock(lit,faceIndex);
        litFace=face;
    }

    void RestoreFace()
    {
        if(litFace)litFace.SetPropertyBlock(previous.isEmpty?null:previous,faceIndex);
        litFace=null;
    }
    void After(ScriptableRenderContext context,Camera camera)
    {
        if(camera==owner)RestoreFace();
    }

    void Before(ScriptableRenderContext context,Camera camera)
    {
        if(disposed||camera!=owner||!climate)return;
        RestoreFace();
        var builder=UmaViewerBuilder.Instance;
        var next=builder?builder.CurrentUMAContainer:null;
        if(!next||!next.gameObject.activeInHierarchy)
        {
            if(mask!=null)ReleaseMask();
            parts.Clear();
            runner=null;
            return;
        }
        if(runner!=next)
        {
            parts.Clear();
            runner=next;
            faceIndex=-1;
            foreach(var r in runner.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if(!r.sharedMesh)continue;
                var mats=r.sharedMaterials;
                for(int i=0;i<Mathf.Min(mats.Length,r.sharedMesh.subMeshCount);i++)
                {
                    if(!mats[i]||mats[i].renderQueue>2500)continue;
                    parts.Add((r,i));
                    if(r==runner.FaceRenderer&&mats[i].shader&&mats[i].shader.name.Contains("ToonFace"))
                        faceIndex=i;
                }
            }
        }
        if(parts.Count==0){if(mask!=null)ReleaseMask();return;}
        var head=runner.transform.position+Vector3.up*(1.76f*runner.BodyScale);
        float shelter=site.FaceCover(head);
        climate.SetFloat(CoverId,shelter);
        LightFace(shelter);
        camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
    }

    public override void OnCameraSetup(CommandBuffer cmd,ref RenderingData data)
    {
        // Keep the sample count and viewport of the actual camera (including
        // off-screen photos). Clear only the new colour channel, never depth.
        var desc=data.cameraData.cameraTargetDescriptor;
        desc.depthBufferBits=0;
        desc.bindMS=false;
        desc.graphicsFormat=GraphicsFormat.R8_UNorm;
        if(SystemInfo.GetRenderTextureSupportedMSAASampleCount(desc)!=desc.msaaSamples)
            desc.graphicsFormat=GraphicsFormat.R8G8B8A8_UNorm;
        RenderingUtils.ReAllocateIfNeeded(ref mask,desc,FilterMode.Point,TextureWrapMode.Clamp,name:"Kawasaki runner coverage");
        ConfigureTarget(mask,data.cameraData.renderer.cameraDepthTargetHandle);
        ConfigureClear(ClearFlag.Color,Color.clear);
        climate.SetTexture(MaskId,mask.rt);
    }

    public override void Execute(ScriptableRenderContext context,ref RenderingData data)
    {
        if(disposed||data.cameraData.camera!=owner)return;
        var cmd=CommandBufferPool.Get("Kawasaki runner coverage");
        try
        {
            foreach(var part in parts)
            {
                var r=part.renderer;
                if(!r||!r.enabled||r.forceRenderingOff||!r.gameObject.activeInHierarchy||
                   (owner.cullingMask&(1<<r.gameObject.layer))==0)continue;
                cmd.DrawRenderer(r,ink,part.slot,0);
                Draws++;
            }
            context.ExecuteCommandBuffer(cmd);
        }
        finally{CommandBufferPool.Release(cmd);}
    }

    void ReleaseMask()
    {
        if(climate)climate.SetTexture(MaskId,Texture2D.blackTexture);
        mask?.Release();
        mask=null;
    }
    public void Dispose()
    {
        if(disposed)return;
        disposed=true;
        RenderPipelineManager.beginCameraRendering-=Before;
        RenderPipelineManager.endCameraRendering-=After;
        RestoreFace();
        ReleaseMask();
        if(ink)UnityEngine.Object.Destroy(ink);
    }
}
