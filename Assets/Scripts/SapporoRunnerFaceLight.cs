using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Correct only the face skin which deliberately has its own toon light.
// It should follow the course's ambient weather without changing its source
// shader, nose shadow, expressions, eye highlights, texture or alpha.
internal sealed class SapporoRunnerFaceLight : ScriptableRenderPass, IDisposable
{
    readonly Camera owner;
    readonly Renderer face;
    readonly Material adjustment;
    readonly Func<float> getGain;
    readonly List<int> slots=new List<int>();
    static readonly int GainId=Shader.PropertyToID("_FaceWeatherGain");
    bool disposed;
    float gain=1;
    internal bool Bypass {get;set;}       // Used only by the same-frame regression capture.
    internal int PartCount=>slots.Count;
    internal int DrawnSlots {get;private set;}
    internal float Gain=>disposed || Bypass ? 1 : Mathf.Clamp01(getGain?.Invoke()??1);
    internal SapporoRunnerFaceLight(Renderer renderer,Camera camera,Func<float> getGain)
    {
        this.getGain=getGain;owner=camera;face=renderer;
        // Before URP copies opaque colour (400), but after the character outline
        // pass (300). The course's atmospheric composite sees the adjusted skin;
        // translucent hair, eye overlays and precipitation still draw above it.
        renderPassEvent=RenderPassEvent.AfterRenderingOpaques+1;
        if(!face || !(face is SkinnedMeshRenderer skin) || !skin.sharedMesh ||
           !face.name.Equals("M_Face",StringComparison.OrdinalIgnoreCase)) return;
        var shader=Resources.Load<Shader>("SapporoStudy/RunnerFaceLight");
        if(!shader || !shader.isSupported) return;
        var mats=face.sharedMaterials;
        for(int i=0;i<Mathf.Min(mats.Length,skin.sharedMesh.subMeshCount);i++)
        {
            var m=mats[i];if(!m || !m.shader || m.renderQueue>2500) continue;
            string n=(m.name+" "+m.shader.name).ToLowerInvariant();
            // Match the actual skin shader. Mouth/eyes/eyebrows/cheeks, shadow
            // helpers, highlights, lashes and transparent cards are never drawn.
            if(!n.Contains("toonface") && !n.Contains("face")) continue;
            if(n.Contains("eye") || n.Contains("mayu") || n.Contains("mouth") ||
               n.Contains("cheek") || n.Contains("tear") || n.Contains("brow") ||
               n.Contains("lash") || n.Contains("highlight") || n.Contains("shadow") ||
               n.Contains("outline") || n.Contains("alpha")) continue;
            slots.Add(i);
        }
        if(slots.Count==0)
        {
            Debug.LogWarning("[RunnerFaceLight] No opaque face skin slots; leave this model unchanged.");
            return;
        }
        adjustment=new Material(shader){name="Course face ambient correction",hideFlags=HideFlags.HideAndDontSave};
        RenderPipelineManager.beginCameraRendering+=Before;
    }
    // The inputs are the same interpolated cloud/rain/snow and daylight
    // vectors that already drive the atmosphere. No abrupt weather-ID jumps.
    internal static float WeatherGain(Vector3 climate,Vector4 daylight)
    {
        float cloud=Mathf.Clamp01(climate.x/.8f);
        float shade=.18f*cloud+.10f*Mathf.Clamp01(climate.y)+.035f*Mathf.Clamp01(climate.z);
        shade+=cloud*(.04f*Mathf.Clamp01(daylight.y)+.065f*Mathf.Clamp01(daylight.z));
        return 1-Mathf.Clamp(shade,0,.35f);
    }
    // Kawasaki already grades skin and fabric together. Only trim the extra
    // frontal toon light, fading out at night with the same interpolated sky.
    internal static float KawasakiGain(HanshinClimate sky)
    {
        // Noon skin multipliers: clear .9700, overcast .9900, rain .9508,
        // snow .8900. Use the same interpolated weights as the atmosphere.
        var daylight=sky.Daylight;
        float trim=.030f-.020f*sky.OvercastWeight+.0192f*sky.Climate.y+.080f*sky.Climate.z;
        float light=Mathf.Clamp01(1f-.25f*daylight.x-.35f*daylight.y-daylight.z);
        return 1f-trim*light;
    }
    void Before(ScriptableRenderContext context,Camera cam)
    {
        if(disposed || cam!=owner || !adjustment || !face || !face.enabled ||
           face.forceRenderingOff || !face.gameObject.activeInHierarchy) return;
        gain=Gain;
        if(gain>=.9999f)return;
        cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(this);
    }
    public override void Execute(ScriptableRenderContext context,ref RenderingData data)
    {
        if(disposed || !face || !adjustment || data.cameraData.camera!=owner || gain>=.9999f)return;
        var cmd=CommandBufferPool.Get("Course • face ambient correction");
        try
        {
            adjustment.SetFloat(GainId,gain);
            foreach(int slot in slots){cmd.DrawRenderer(face,adjustment,slot,0);DrawnSlots++;}
            context.ExecuteCommandBuffer(cmd);
        }
        finally{CommandBufferPool.Release(cmd);}
    }
    public void Dispose()
    {
        if(disposed)return;disposed=true;
        RenderPipelineManager.beginCameraRendering-=Before;
        if(adjustment){if(Application.isPlaying)UnityEngine.Object.Destroy(adjustment);else UnityEngine.Object.DestroyImmediate(adjustment);}
    }
}

public sealed partial class CourseScene
{
    // Used only by a currently attached walker and that course's own camera.
    // Outside the enhanced courses there is no face correction at all.
    float RunnerFaceGain()
    {
        if(!walking || walker==null)return 1;
        if(HanshinNativeActive){
            bool kawasaki=KawasakiActive;
            float air=kawasaki
                ? SapporoRunnerFaceLight.KawasakiGain(hanshinClimate)
                : SapporoRunnerFaceLight.WeatherGain(hanshinClimate.Climate,hanshinClimate.Daylight);
            var building=hanshin.Architecture;
            if(air>=.9999f || !building)return air;
            // The coat already sheds precipitation under a roof. The face
            // still gets the common sky grade, so keep just a small diffuse
            // correction there. Same root and jump reference as the coat.
            Vector3 head=feet+Vector3.up*(1.76f*walker.Model.BodyScale+walker.Jump.Height);
            float cover=building.FaceCover(head);
            if(building.Yodo)return KyotoFaceGain(air,cover,hanshinClimate.Climate,hanshinClimate.Daylight);
            return Mathf.Lerp(air,1f,(kawasaki ? .50f : .86f)*cover);
        }
        if(!NaturalPreview || !details.ClimateActive)return 1;
        var c=Shader.GetGlobalVector(ClimateId);
        return SapporoRunnerFaceLight.WeatherGain(new Vector3(c.x,c.y,c.z),Shader.GetGlobalVector("_SapporoTime"));
    }
}
