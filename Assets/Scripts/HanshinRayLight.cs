using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Acceleration = UnityEngine.Experimental.Rendering.RayTracingAccelerationStructure;

// A camera-local URP pass. The normal camera remains rasterized. DXR queries
// sunlight, diffuse transport and the view reflected in the stand windows.
internal sealed class HanshinRayLight : ScriptableRenderPass, IDisposable
{
    readonly Camera camera;
    readonly Material composite;
    readonly Material terrain;
    readonly RenderTexture[] lighting=new RenderTexture[2];
    readonly RenderTexture[] radiance=new RenderTexture[2];
    readonly RenderTexture[] surfaces=new RenderTexture[2];
    readonly RayTracingShader rays;
    Material hit;
    Acceleration scene;
    GameObject geometry;
    Matrix4x4 previous,previousView,previousLens;
    Vector3 previousEye;
    Vector3 previousSun;
    Bounds panes;
    int samples,index,photoSamples,previousStride,sourceWidth,sourceHeight;
    bool disposed;
    public bool Failed {get; private set;}
 public Vector3 Sun,StandCenter;public Vector4 Day;public uint InstanceCount {get;private set;}
    public int Samples => samples;
    public int PhotoSamples
    {
        get => photoSamples;
        set
        {
            int target=Mathf.Clamp(value,0,256);
            if(photoSamples==target) return;
            photoSamples=target;
            ResetHistory();
        }
    }
    public int PhotoCount => photoSamples>0 ? samples : 0;
    public int PathFrameCount {get; private set;}
    void ResetHistory()
    {
        samples=0;
        PathFrameCount=0;
    }
    public int Stride {get; set;}=2;
    public RenderTexture Output => lighting[index];
    public RenderTexture Indirect => radiance[index];

    public HanshinRayLight(Camera cam,Material output,Transform root,List<MeshFilter> casters,
        MeshFilter ground,Material glazing)
    {
        renderPassEvent=RenderPassEvent.BeforeRenderingTransparents-1;
        camera=cam;
        composite=output;
        terrain=ground.GetComponent<Renderer>().sharedMaterial;
        rays=Resources.Load<RayTracingShader>("SapporoStudy/HanshinSun");
        var material=Resources.Load<Shader>("SapporoStudy/HanshinVisibility");
        if(!rays || !material) throw new InvalidOperationException("Missing DXR shaders");
        try
        {
            hit=new Material(material);
            geometry=new GameObject("Static light geometry");
            geometry.transform.SetParent(root,false);
            scene=new Acceleration(new Acceleration.RASSettings {
                managementMode=Acceleration.ManagementMode.Manual,
                rayTracingModeMask=Acceleration.RayTracingModeMask.Everything,layerMask=-1});
            // All sectors participate, including geometry behind the camera.
            // Ground is a receiver in the height map, but a reflector for DXR.
            Add(ground,1,1);
            foreach(var f in casters)
            {
                if(!f || !f.gameObject.activeInHierarchy || !f.sharedMesh ||
                   !f.TryGetComponent<Renderer>(out var renderer) ||
                   ((!renderer.enabled || renderer.forceRenderingOff) && !f.name.StartsWith("Outer planting",StringComparison.Ordinal)&&!f.name.StartsWith("Hanshin original seat blocks",StringComparison.Ordinal))) continue;
                var mat=renderer.sharedMaterial;
                if(glazing&&mat==glazing)
                {
                    panes=renderer.bounds;
                    Add(f,2,2);
                    continue;
                }
                // InstanceID carries 24 bits of material tint. The hit shader
                // combines it with each triangle's own vertex colours.
                string key=f.name.ToLowerInvariant();
                Color32 c=key.Contains("turf")?new Color32(99,142,58,255):key.Contains("dirt")?new Color32(164,130,93,255):
                  key.Contains("tree")||key.Contains("plant")?new Color32(64,106,59,255):key.Contains("fence")||key.Contains("rail")||key.Contains("circuit")?new Color32(206,212,193,255):
                  key.Contains("base_lm")?new Color32(140,139,122,255):key.Contains("monitor")?new Color32(47,62,72,255):new Color32(155,165,163,255);
                uint tint=(uint)((c.r<<16)|(c.g<<8)|c.b);
                Add(f,1,Math.Max(3u,tint));
            }
            if(scene.GetInstanceCount()<2) throw new InvalidOperationException("Empty light geometry");
            scene.Build(); InstanceCount=(uint)scene.GetInstanceCount();
            Debug.Log($"[HanshinDXR] DXR instances={scene.GetInstanceCount()} bytes={scene.GetSize()}");
            RenderPipelineManager.beginCameraRendering+=BeforeCamera;
        }
        catch {Dispose();throw;}
    }

    // The stock course shaders have no DXR hit group. Reference their meshes
    // from shadow-only renderers so the player never replaces game materials.
    void Add(MeshFilter f,uint mask,uint id)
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
        scene.AddInstance(r,flags,false,false,mask,id);
    }

    void BeforeCamera(ScriptableRenderContext context,Camera cam)
    {
        if(cam==camera && !Failed && !disposed)
            cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
    }

    void Allocate(int w,int h)
    {
        // A 256-sample running mean loses small late contributions in half precision.
        var format=photoSamples>0?RenderTextureFormat.ARGBFloat:RenderTextureFormat.ARGBHalf;
        if(Output && Output.width==w && Output.height==h && Output.format==format) return;
        ResetHistory();
        void Create(RenderTexture[] pair,string name,int i,RenderTextureFormat storage)
        {
            if(pair[i]) UnityEngine.Object.Destroy(pair[i]);
            var image=new RenderTexture(w,h,0,storage,RenderTextureReadWrite.Linear)
            {
                name=name+" "+i,enableRandomWrite=true,
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            pair[i]=image;
            if(!image.Create()) throw new InvalidOperationException("DXR image allocation failed");
        }
        for(int i=0;i<2;i++)
        {
            Create(lighting,"Hanshin visibility",i,format);
            Create(radiance,"Hanshin indirect",i,format);
            Create(surfaces,"Hanshin normal and moment",i,RenderTextureFormat.ARGBHalf);
        }
    }

    public override void Execute(ScriptableRenderContext context,ref RenderingData data)
    {
        if(disposed || Failed || data.cameraData.camera!=camera) return;
        var cmd=CommandBufferPool.Get("Hanshin • sun and sky rays");
        try
        {
            var desc=data.cameraData.cameraTargetDescriptor;
            int w=(desc.width+Stride-1)/Stride,h=(desc.height+Stride-1)/Stride;
            Allocate(w,h);
            Matrix4x4 view=data.cameraData.GetViewMatrix();
            // Match URP 14's raster path: apply TAA jitter to the camera
            // projection before the render-target Y flip. GetGPUProjectionMatrix()
            // jitters after flipping, putting distant ground rays below the turf.
            Matrix4x4 projection=GL.GetGPUProjectionMatrix(data.cameraData.GetProjectionMatrix(),
                data.cameraData.IsCameraProjectionMatrixFlipped());
            Matrix4x4 vp=projection*view;
            Matrix4x4 lens=camera.nonJitteredProjectionMatrix;
            Vector3 eye=camera.transform.position;
            // Reproject through the actual jittered VP, but do not mistake URP's
            // temporal AA offsets for camera motion when choosing history length.
            bool moving=previousView!=view || previousLens!=lens;
            var sun=Sun;
            // Do not drag long evening shadows across the track as the sun moves.
            bool sunlightChanged=(sun-previousSun).sqrMagnitude>.0000001f;
            if((eye-previousEye).sqrMagnitude>32*32 || previousStride!=Stride ||
                sourceWidth!=desc.width || sourceHeight!=desc.height ||
                (photoSamples>0 && (!previousView.Equals(view) || !previousLens.Equals(lens) ||
                    !previousSun.Equals(sun) || !eye.Equals(previousEye))))
                ResetHistory();
            // Keep the last result bound but submit no more rays until the view changes.
            if(photoSamples>0 && samples>=photoSamples) return;
            cmd.SetRayTracingShaderPass(rays,"HanshinVisibility");
            cmd.SetRayTracingAccelerationStructure(rays,"_Course",scene);
            cmd.SetRayTracingMatrixParam(rays,"_ClipToWorld",vp.inverse);
            cmd.SetRayTracingMatrixParam(rays,"_PreviousVP",previous);
            cmd.SetRayTracingVectorParam(rays,"_PreviousEye",previousEye);
            cmd.SetRayTracingVectorParam(rays,"_Origin",eye);
            cmd.SetRayTracingVectorParam(rays,"_SunDirection",sun);
 cmd.SetRayTracingVectorParam(rays,"_StandCenter",StandCenter);
            cmd.SetRayTracingVectorParam(rays,"_SapporoTime",Day);
            cmd.SetRayTracingIntParam(rays,"_SunMoved",sunlightChanged?1:0);
            cmd.SetRayTracingVectorParam(rays,"_WindowMin",panes.min);
            cmd.SetRayTracingVectorParam(rays,"_WindowMax",panes.max);
            cmd.SetRayTracingIntParam(rays,"_Moving",moving?1:0);
            cmd.SetRayTracingIntParam(rays,"_Frame",samples);
            cmd.SetRayTracingIntParam(rays,"_PhotoTarget",photoSamples);
            cmd.SetRayTracingIntParam(rays,"_RayStride",Stride);
            // SetTextureFromGlobal reads the submitted state immediately. The
            // first frame and manual Camera.Render calls have no previous
            // binding, so submit URP's depth copy before resolving the texture.
            if(camera.targetTexture || samples==0) context.Submit();
            rays.SetTextureFromGlobal("_Depth","_CameraDepthTexture");
            cmd.SetRayTracingTextureParam(rays,"_History",lighting[index]);
            cmd.SetRayTracingTextureParam(rays,"_Rays",lighting[1-index]);
            cmd.SetRayTracingTextureParam(rays,"_PreviousLight",radiance[index]);
            cmd.SetRayTracingTextureParam(rays,"_Indirect",radiance[1-index]);
            cmd.SetRayTracingTextureParam(rays,"_PreviousSurface",surfaces[index]);
            cmd.SetRayTracingTextureParam(rays,"_Surface",surfaces[1-index]);
            cmd.DispatchRays(rays,"TraceCourse",(uint)w,(uint)h,1,camera);
            context.ExecuteCommandBuffer(cmd);
            previous=vp;
            previousView=view;
            previousLens=lens;
            previousEye=eye;
            previousSun=sun;
            sourceWidth=desc.width;
            sourceHeight=desc.height;
            previousStride=Stride;
            index=1-index;
            samples=samples>=65535?32:samples+1;
            if(photoSamples>0) PathFrameCount++;
            composite.SetTexture("_RayLight",Output);
            composite.SetTexture("_Indirect",Indirect);
            composite.SetVector("_RayGrid",new Vector4(desc.width,desc.height,Stride,Stride/2+.5f));
            composite.SetFloat("_Trace",1);
            composite.SetFloat("_ExposureLighting",photoSamples>0?1:0);
            /* private composite handles direct light */
        }
        catch(Exception ex)
        {
            Failed=true;
            composite.SetFloat("_Trace",0);
            /* private composite handles direct light */
            Debug.LogWarning("[HanshinDXR] DXR dispatch failed, keeping materials. "+ex);
        }
        finally {CommandBufferPool.Release(cmd);}
    }

    public void Dispose()
    {
        if(disposed) return;
        disposed=true;
        RenderPipelineManager.beginCameraRendering-=BeforeCamera;
        /* terrain material remains untouched */
        if(composite)
        {
            composite.SetFloat("_Trace",0);
            composite.SetTexture("_RayLight",null);
            composite.SetTexture("_Indirect",null);
        }
        scene?.Dispose();
        foreach(var image in lighting) if(image) UnityEngine.Object.Destroy(image);
        foreach(var image in radiance) if(image) UnityEngine.Object.Destroy(image);
        foreach(var image in surfaces) if(image) UnityEngine.Object.Destroy(image);
        if(geometry)
        {
            geometry.SetActive(false);
            UnityEngine.Object.Destroy(geometry);
        }
        if(hit) UnityEngine.Object.Destroy(hit);
    }
}
