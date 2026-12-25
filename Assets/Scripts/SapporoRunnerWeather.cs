using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// An extra camera-local pass over the ORIGINAL animated skin; no changes to
// shared toon materials, alpha, physics, imported textures, or the race model.
internal sealed class SapporoRunnerWeather : ScriptableRenderPass, IDisposable
{
    internal struct Coat
    {
        internal float Wet,Mud,Snow;
        internal void Advance(int weather,float dt,float groundedMetres,float soil)
        {
            dt=Mathf.Clamp(dt,0,.25f);
            bool rain=weather==2, snow=weather==3;
            float wetTarget=rain?1:snow?.44f:0;
            Wet=Mathf.MoveTowards(Wet,wetTarget,dt*(wetTarget>Wet?.66f:.42f));
            Snow=Mathf.MoveTowards(Snow,snow?1:0,dt*(snow?.40f:.60f));
            if(rain || snow)
            {
                // Rain carries soil; melting snow brings up paler, lighter slush.
                float add=Mathf.Clamp(groundedMetres,0,dt*30)*Mathf.Clamp01(soil)*(rain?.085f:.035f);
                Mud=Mathf.Clamp01(Mud+add-dt*(rain?.014f:.016f));
            }
            else Mud=Mathf.MoveTowards(Mud,0,dt*.33f);
        }
    }
    readonly Transform root;
    readonly Camera owner;
    readonly float scale;
    readonly Material coat;
    readonly List<(SkinnedMeshRenderer renderer,int slot)> parts=new List<(SkinnedMeshRenderer,int)>();
    internal Coat State;
    internal int PartCount=>parts.Count;
    internal SapporoRunnerFaceLight FaceLight {get;private set;}
    internal void BindFaceLight(Renderer face,Func<float> gain)
    {
        FaceLight?.Dispose();
        FaceLight=new SapporoRunnerFaceLight(face,owner,gain);
    }
    internal int RenderedFrames,DrawnSlots;
    float nextSoil,soil;
    bool disposed;
    static readonly int Amounts=Shader.PropertyToID("_RunnerPrecipitation");
    static readonly int Height=Shader.PropertyToID("_RunnerHeight");
    internal SapporoRunnerWeather(Transform root,Camera camera,float scale)
    {
        this.root=root;owner=camera;this.scale=Mathf.Max(.1f,scale);
        // SapporoSummerLight and HanshinClimate are full-screen transparent-1 composites reading
        // the opaque copy. Drawing before them loses the weather coat. Apply after
        // those composites, but before camera post-processing. Keep depth-equal and alpha untouched.
        renderPassEvent=RenderPassEvent.AfterRenderingTransparents;
        var shader=Resources.Load<Shader>("SapporoStudy/RunnerWeather");
        if(!shader || !shader.isSupported){Debug.LogWarning("[RunnerWeather] Overlay unavailable; original materials unchanged.");return;}
        coat=new Material(shader){name="Sapporo runner weather",hideFlags=HideFlags.HideAndDontSave};
        foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if(!r.sharedMesh) continue;
            var materials=r.sharedMaterials;
            for(int i=0;i<Mathf.Min(materials.Length,r.sharedMesh.subMeshCount);i++)
            {
                var m=materials[i];if(!m) continue;
                string id=(r.name+" "+m.name).ToLowerInvariant();
                if(id.Contains("eye") || id.Contains("tear") || id.Contains("face") ||
                   id.Contains("mouth") || id.Contains("brow") || id.Contains("lash") ||
                   id.Contains("shadow") || id.Contains("outline") || m.renderQueue>2500) continue;
                parts.Add((r,i));
            }
        }
        RenderPipelineManager.beginCameraRendering+=Before;
    }
    internal void Travel(int forecast,float dt,float distance,bool grounded,Vector3 feet,SapporoWalkSurface surface)
    {
        nextSoil-=dt;
        if(grounded && distance>0 && (forecast==2 || forecast==3) && nextSoil<=0)
        {soil=surface.MudFactorAt(feet);nextSoil=.10f;}
        State.Advance(forecast,dt,grounded?distance:0,soil);
    }
    void Before(ScriptableRenderContext context,Camera cam)
    {
        if(!disposed && root && coat && cam==owner && (State.Wet>0 || State.Mud>0 || State.Snow>0))
            cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
    }
    public override void Execute(ScriptableRenderContext context,ref RenderingData data)
    {
        if(disposed || !root || !coat || data.cameraData.camera!=owner) return;
        coat.SetVector(Amounts,new Vector4(State.Wet,State.Mud,State.Snow,0));
        coat.SetVector(Height,new Vector4(root.position.y,1f/scale,0,0));
        var cmd=CommandBufferPool.Get("Sapporo • wet cloth, snow and track mud");
        try
        {
            foreach(var p in parts) if(p.renderer && p.renderer.enabled && !p.renderer.forceRenderingOff && p.renderer.gameObject.activeInHierarchy)
            {cmd.DrawRenderer(p.renderer,coat,p.slot,0);DrawnSlots++;}
            context.ExecuteCommandBuffer(cmd);RenderedFrames++;
        }
        finally{CommandBufferPool.Release(cmd);}
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;
        FaceLight?.Dispose();
        FaceLight=null;
        RenderPipelineManager.beginCameraRendering-=Before;
        if(coat){if(Application.isPlaying)UnityEngine.Object.Destroy(coat);else UnityEngine.Object.DestroyImmediate(coat);}
    }
}
