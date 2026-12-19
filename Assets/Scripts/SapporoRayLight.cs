using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Acceleration = UnityEngine.Experimental.Rendering.RayTracingAccelerationStructure;

// A camera-local URP pass. The normal camera remains rasterized. DXR queries
// just the light transport from the visible points back toward sun and sky.
internal sealed class SapporoRayLight : ScriptableRenderPass, IDisposable
{
    readonly Camera camera;
    readonly Material composite;
    readonly RenderTexture[] lighting=new RenderTexture[2];
    readonly RayTracingShader rays;
    Material hit;
    Acceleration scene;
    GameObject geometry;
    Matrix4x4 previous;
    int samples,index;
    bool disposed;
    public bool Failed {get; private set;}
    public int Samples => samples;
    public RenderTexture Output => lighting[index];

    public SapporoRayLight(Camera cam,Material output,Transform root,List<MeshFilter> casters)
    {
        renderPassEvent=RenderPassEvent.BeforeRenderingTransparents-1;
        camera=cam;
        composite=output;
        rays=Resources.Load<RayTracingShader>("SapporoStudy/SapporoSun");
        var material=Resources.Load<Shader>("SapporoStudy/SapporoVisibility");
        if(!rays || !material) throw new InvalidOperationException("Missing DXR shaders");
        try
        {
            hit=new Material(material);
            geometry=new GameObject("Static light geometry");
            geometry.transform.SetParent(root,false);
            scene=new Acceleration(new Acceleration.RASSettings {
                managementMode=Acceleration.ManagementMode.Manual,
                rayTracingModeMask=Acceleration.RayTracingModeMask.Everything,layerMask=-1});
            var area=new Bounds(new Vector3(45,20,120),new Vector3(382,145,242));
            foreach(var f in casters)
            {
                if(!f || !f.gameObject.activeInHierarchy || !f.sharedMesh ||
                   !f.TryGetComponent<Renderer>(out var renderer) || !renderer.enabled ||
                   renderer.forceRenderingOff || !area.Intersects(renderer.bounds)) continue;
                Add(f);
            }
            if(scene.GetInstanceCount()==0) throw new InvalidOperationException("Empty light geometry");
            scene.Build();
            Debug.Log($"[Sun] DXR instances={scene.GetInstanceCount()} bytes={scene.GetSize()}");
            RenderPipelineManager.beginCameraRendering+=BeforeCamera;
        }
        catch {Dispose();throw;}
    }

    // The stock course shaders have no DXR hit group. Reference their meshes
    // from shadow-only renderers so the player never replaces game materials.
    void Add(MeshFilter f)
    {
        var mesh=f.sharedMesh;
        if(mesh.subMeshCount==0) return;
        var flags=new RayTracingSubMeshFlags[mesh.subMeshCount];
        var materials=new Material[flags.Length];
        bool any=false;
        for(int i=0;i<flags.Length;i++)
        {
            materials[i]=hit;
            if(mesh.GetTopology(i)!=MeshTopology.Triangles || mesh.GetIndexCount(i)==0) continue;
            flags[i]=RayTracingSubMeshFlags.Enabled|RayTracingSubMeshFlags.ClosestHitOnly;
            any=true;
        }
        if(!any) return;
        var g=new GameObject(f.name);
        var t=g.transform;
        t.SetParent(geometry.transform,false);
        t.SetPositionAndRotation(f.transform.position,f.transform.rotation);
        t.localScale=f.transform.lossyScale;
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=g.AddComponent<MeshRenderer>();
        r.sharedMaterials=materials;
        r.shadowCastingMode=ShadowCastingMode.ShadowsOnly;
        r.rayTracingMode=RayTracingMode.Static;
        scene.AddInstance(r,flags,false);
    }

    void BeforeCamera(ScriptableRenderContext context,Camera cam)
    {
        if(cam==camera && !Failed && !disposed)
            cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
    }

    void Allocate(int w,int h)
    {
        if(Output && Output.width==w && Output.height==h) return;
        samples=0;
        for(int i=0;i<2;i++)
        {
            if(lighting[i]) UnityEngine.Object.Destroy(lighting[i]);
            var image=new RenderTexture(w,h,0,RenderTextureFormat.ARGBHalf,RenderTextureReadWrite.Linear)
            {
                name="Sapporo DXR "+i,enableRandomWrite=true,
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            lighting[i]=image;
            if(!image.Create()) throw new InvalidOperationException("DXR image allocation failed");
        }
    }

    public override void Execute(ScriptableRenderContext context,ref RenderingData data)
    {
        if(disposed || Failed || data.cameraData.camera!=camera) return;
        var cmd=CommandBufferPool.Get("Sapporo • sun and sky rays");
        try
        {
            var desc=data.cameraData.cameraTargetDescriptor;
            int w=(desc.width+1)/2,h=(desc.height+1)/2;
            Allocate(w,h);
            Matrix4x4 vp=data.cameraData.GetGPUProjectionMatrix()*data.cameraData.GetViewMatrix();
            if(previous!=vp) samples=0;
            previous=vp;
            cmd.SetRayTracingShaderPass(rays,"SapporoVisibility");
            cmd.SetRayTracingAccelerationStructure(rays,"_Course",scene);
            cmd.SetRayTracingMatrixParam(rays,"_ClipToWorld",vp.inverse);
            cmd.SetRayTracingVectorParam(rays,"_Origin",camera.transform.position);
            cmd.SetRayTracingIntParam(rays,"_Frame",samples);
            rays.SetTextureFromGlobal("_Depth","_CameraDepthTexture");
            cmd.SetRayTracingTextureParam(rays,"_History",lighting[index]);
            cmd.SetRayTracingTextureParam(rays,"_Rays",lighting[1-index]);
            cmd.DispatchRays(rays,"TraceCourse",(uint)w,(uint)h,1,camera);
            context.ExecuteCommandBuffer(cmd);
            index=1-index;
            samples=samples>=65535?32:samples+1;
            composite.SetTexture("_RayLight",Output);
            composite.SetFloat("_Trace",1);
        }
        catch(Exception ex)
        {
            Failed=true;
            composite.SetFloat("_Trace",0);
            Debug.LogWarning("[Sun] DXR dispatch failed, keeping materials. "+ex);
        }
        finally {CommandBufferPool.Release(cmd);}
    }

    public void Dispose()
    {
        if(disposed) return;
        disposed=true;
        RenderPipelineManager.beginCameraRendering-=BeforeCamera;
        if(composite)
        {
            composite.SetFloat("_Trace",0);
            composite.SetTexture("_RayLight",null);
        }
        scene?.Dispose();
        foreach(var image in lighting) if(image) UnityEngine.Object.Destroy(image);
        if(geometry)
        {
            geometry.SetActive(false);
            UnityEngine.Object.Destroy(geometry);
        }
        if(hit) UnityEngine.Object.Destroy(hit);
    }
}
