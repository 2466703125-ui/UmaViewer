using UnityEngine;

// Four art-directed poses on the local sky dome. The night direction is
// moonlight, so the key light never crosses below the ground mid-transition.
internal readonly struct SapporoLight
{
    internal readonly Vector3 Sun;
    internal readonly Vector4 Tint;
    SapporoLight(Vector3 sun,Vector4 tint) { Sun=sun.normalized; Tint=tint; }

    static readonly SapporoLight[] hours={
        new SapporoLight(new Vector3(.91f,.246f,.41f),new Vector4(1,0,0,.08f)),
        new SapporoLight(new Vector3(-.62f,1,-.44f),Vector4.zero),
        new SapporoLight(new Vector3(-.94f,.128f,.356f),new Vector4(0,1,0,.48f)),
        new SapporoLight(new Vector3(-.57f,.144f,.82f),new Vector4(0,0,1,1))
    };

    public static SapporoLight At(int slot)=>hours[slot];
    public static SapporoLight Blend(SapporoLight a,SapporoLight b,float t)
    {
        if(t>=1) return b;
        if(t<=0) return a;
        return new SapporoLight(Vector3.Slerp(a.Sun,b.Sun,t),Vector4.Lerp(a.Tint,b.Tint,t));
    }
}

public sealed partial class CourseScene
{
    static readonly string[] TimesZh={"清晨","正午","黄昏","夜晚"};
    static readonly string[] TimesEn={"Dawn","Noon","Dusk","Night"};
    static string DayLabel(int i)=>UiLocale.Chinese?TimesZh[i]:TimesEn[i];
    const float SecondsPerPeriod=24;
    int period=1;
    bool timeLapse;
    float timeChanged;
    SapporoLight fromLight=SapporoLight.At(1);

    SapporoLight CurrentLight()
    {
        if(photoActive && timeLapse) return exposureLight;
        float elapsed=Time.time-timeChanged;
        if(!timeLapse)
            return SapporoLight.Blend(fromLight,SapporoLight.At(period),
                Time.timeScale==0?1:Mathf.SmoothStep(0,1,elapsed/1.6f));
        return LapseAt(elapsed);
    }

    SapporoLight LapseAt(float seconds)
    {
        float clock=Mathf.Repeat(seconds/SecondsPerPeriod,4);
        int step=Mathf.FloorToInt(clock);
        int index=(period+step)%4;
        return SapporoLight.Blend(SapporoLight.At(index),SapporoLight.At((index+1)%4),
            Mathf.SmoothStep(0,1,clock-step));
    }

    int NearestPeriod => timeLapse ? (period+Mathf.RoundToInt(((photoActive?exposureAt:Time.time)-timeChanged)/SecondsPerPeriod))%4 : period;
    void ChangeTime(int hour,bool animate=false)
    {
        if(!NaturalPreview) return;
        fromLight=CurrentLight();
        if(exportPending) CancelStill();
        ReleaseExposure();
        period=hour;
        timeLapse=animate;
        timeChanged=Time.time;
        Place();
        panel.Refresh();
        modeExpires=Time.unscaledTime+3;
    }

    void ClockInput()
    {
        if(!NaturalPreview || !Input.GetKeyDown(KeyCode.T)) return;
        if(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
            ChangeTime(NearestPeriod,!timeLapse);
        else
            ChangeTime((NearestPeriod+((Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift))?3:1))%4);
    }
}

internal sealed partial class SapporoStudy
{
    internal static readonly int SunId=Shader.PropertyToID("_SapporoSun");
    static readonly int timeId=Shader.PropertyToID("_SapporoTime");
    RenderTexture oblique;
    Vector3 lastSun;

    void SetSun(SapporoLight light)
    {
        var key=light.Sun;
        Shader.SetGlobalVector(SunId,new Vector4(key.x,key.y,key.z,1));
        Shader.SetGlobalVector(timeId,light.Tint);
        // A height map for low sunlight on devices without DXR. The original
        // noon and contact maps remain untouched. Avoid recasting on orbit.
        if((LightPass!=null && !LightPass.Failed) || light.Tint==Vector4.zero)
        {
            air.SetFloat("_Oblique",0);
            return;
        }
        if(!oblique)
        {
            oblique=new RenderTexture(2048,2048,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear)
                {name="Sapporo • low sun",wrapMode=TextureWrapMode.Clamp};
            owned.Add(oblique);
            if(!oblique.Create()) return;
            air.SetTexture("_LowShade",oblique);
        }
        bool preset=light.Tint.x==1 || light.Tint.y==1 || light.Tint.z==1;
        if((lastSun-key).sqrMagnitude>(preset ? 0 : .00065f))
        {
            var slope=new Vector4(-key.x/key.y,-key.z/key.y,0,0);
            casterMaterial.SetVector("_SunSlope",slope-new Vector4(.62f,.44f,0,0));
            try { Cast(oblique,new Vector4(-42,-80,0,0),1024); }
            finally { casterMaterial.SetVector("_SunSlope",Vector4.zero); }
            air.SetVector("_LowSlope",slope);
            lastSun=key;
        }
        air.SetFloat("_Oblique",oblique.IsCreated()?1:0);
    }

    static void ResetSun()
    {
        Shader.SetGlobalVector(SunId,Vector4.zero);
        Shader.SetGlobalVector(timeId,Vector4.zero);
    }
}
