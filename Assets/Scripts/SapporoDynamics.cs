using UnityEngine;

public sealed partial class CourseScene
{
    static readonly int WindId=Shader.PropertyToID("_SapporoWind");
    static readonly int DriftId=Shader.PropertyToID("_SapporoAdvection");
    static readonly string[] WindZh={"微风","自然风","强风"};
    static readonly string[] WindEn={"Breeze","Variable","Strong"};
    int windMode=1;
    bool pauseWorld,worldReady;
    float worldSeconds,lastTick,windSpeed,residualWater;
    Vector2 cloudDrift;

    void ResetEnvironment()
    {
        if(!worldReady) return;
        worldReady=false;
        Shader.SetGlobalVector(WindId,Vector4.zero);
        Shader.SetGlobalVector(DriftId,Vector4.zero);
        if(details) details.AnimateTraffic(0,false);
    }

    void SetWind(int mode)
    {
        if(exportPending) CancelStill();
        ReleaseExposure();
        windMode=mode;
        Place();
        panel.Refresh();
        PhotoNotice(UiLocale.Chinese?"风力   "+WindZh[mode]:"Wind   "+WindEn[mode]);
    }

    // Camera placement can happen several times per frame, including inside UI
    // callbacks. Advance only by elapsed simulation time, never by call count.
    void UpdateEnvironment()
    {
        if(!NaturalPreview || !details.ClimateActive) { ResetEnvironment(); return; }
        Vector4 climate=Shader.GetGlobalVector(ClimateId);
        float now=Time.time;
        float dt=worldReady && !photoActive && !pauseWorld ? Mathf.Clamp(now-lastTick,0,.2f) : 0;
        lastTick=now;
        float target=windMode==0?.12f:windMode==2?1.5f:.67f+.17f*climate.x+.36f*climate.y;
        if(!worldReady || (Time.timeScale==0 && !photoActive && !pauseWorld))
        {
            worldReady=true;
            worldSeconds=11.6f;
            windSpeed=target;
            residualWater=climate.y;
            cloudDrift=new Vector2(.95f,.31225f)*(windSpeed*worldSeconds);
        }
        worldSeconds+=dt;
        windSpeed=Mathf.MoveTowards(windSpeed,target,.65f*dt);
        float angle=.29f+.18f*Mathf.Sin(worldSeconds*.072f)+.09f*Mathf.Sin(worldSeconds*.19f);
        var direction=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
        cloudDrift+=direction*(windSpeed*dt);
        // Wet pavement outlasts active rainfall. Drying slows in overcast weather.
        float drying=Mathf.Lerp(.026f,.010f,climate.x)+.004f*windSpeed;
        if(dt>0) residualWater=Mathf.Max(climate.y,residualWater-drying*dt);
        climate.w=worldSeconds;
        Shader.SetGlobalVector(ClimateId,climate);
        Shader.SetGlobalVector(WindId,new Vector4(direction.x,direction.y,windSpeed,residualWater));
        Shader.SetGlobalVector(DriftId,new Vector4(cloudDrift.x,cloudDrift.y,0,1));
        details.AnimateTraffic(worldSeconds,true);
        walker?.Freeze(photoActive);
    }

    void RoadView()
    {
        StopWalk();
        (focus,yaw,pitch,radius)=(new Vector3(-76,1.7f,240),-60,8,22);
        Place();
    }
}

internal sealed partial class SapporoDetail
{
    internal void AnimateTraffic(float seconds,bool active)
    {
        if(study) study.UpdateTraffic(seconds,active);
    }
    internal Vector3 LeadCar=>study ? study.TrafficPoint : Vector3.zero;
    internal int CarsOnRoad=>study ? study.TrafficCount : 0;
}
