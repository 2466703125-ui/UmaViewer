using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene
{
    int previewWeather;
    bool flatsShown=true;
    bool NaturalPreview => details && details.StudyActive && detailed && studyMode && summerRequested && natural;
    int DisplayWeather => NaturalPreview ? previewWeather : weather;
    static readonly string[] ForecastNames={"Clear","Overcast","Rain","Snow"};
    static readonly (string name,V point,float heading,float angle,float distance)[] WeatherViews={
        ("panorama",new V(25,11,112),-54,8,194),
        ("valley",new V(-108,21,-244),-139,5,175),
        ("avenue",new V(-22,24,365),19,11,220),
        ("finish",new V(40,11.27f,121),-48,-5.8f,72),
        ("canopy",new V(29.38f,24,168),-30,29,138),
        ("arcade",new V(40,17,183),-143,24,116),
        ("annex",new V(137,13,163),-148,22,74),
        ("terrace",new V(101,3.57f,134.7f),-33,-3.2f,14.55f),
        ("rail",new V(63,1.12f,91),-53,1,6.3f)
    };

    void WeatherView(int i)
    {
        StopWalk();
        var v=WeatherViews[i];
        (focus,yaw,pitch,radius)=(v.point,v.heading,v.angle,v.distance);
        Place();
    }

    static readonly (string name,V point,float heading,float angle,float distance)[] MaterialViews={
        ("plaza",new V(100.1f,1.08f,135.3f),-18,4,7.15f),
        ("glass",new V(40,23.72f,156.71f),-41,-3,6.3f),
        ("sand",new V(68,.15f,76),-84,13,3.9f),
        ("track",new V(63,.79f,89.73f),-62,8,3.3f)
    };
    int materialView=-1;
    void MaterialView(int index)
    {
        StopWalk();
        var v=MaterialViews[index];
        (focus,yaw,pitch,radius)=(v.point,v.heading,v.angle,v.distance);
        materialView=index;
        Place();
    }

    // Optional close-ups, leaving the original day/weather camera matrix intact.
    IEnumerator MaterialShots(CheckFrames frames)
    {
        var dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Views/Materials"));
        Directory.CreateDirectory(dir);
        for(int i=0;i<MaterialViews.Length;i++)
        {
            MaterialView(i);
            string subject=MaterialViews[i].name;
            foreach(var state in new (int hour,int weather)[]{(1,0),(2,0),(1,2),(3,2)})
            {
                ChangeTime(state.hour);
                SwitchTo("10001",state.weather);
                for(int f=0;f<36;f++) { yield return null; frames.Draw(); }
                yield return new WaitForEndOfFrame();
                string label=subject+"-"+ForecastNames[state.weather].ToLowerInvariant()+"-"+TimesEn[state.hour].ToLowerInvariant();
                var shot=frames.Capture();
                File.WriteAllBytes(Path.Combine(dir,label+".png"),shot.EncodeToPNG());
                Destroy(shot);
                if(subject=="plaza" && state.weather==2)
                {
                    // Compare just the screen reflection path with the analytic
                    // fallback, keeping grass, city, weather and DXR unchanged.
                    details.ApplyQuality(cam.transform.position,EffectiveQuality,0);
                    frames.Draw();
                    var fallback=frames.Capture();
                    File.WriteAllBytes(Path.Combine(dir,label+"-fallback.png"),fallback.EncodeToPNG());
                    Destroy(fallback);
                    Place();
                }
            }
        }
        Debug.Log("[MaterialCheck] captured 16 details and 2 reflection controls");
    }

    // A hidden Windows player may never present a frame. Render the actual
    // course camera (including its URP passes) into an explicit colour target.
    sealed class CheckFrames : System.IDisposable
    {
        readonly Camera camera;
        readonly RenderTexture previous,target;
        public CheckFrames(Camera cam,bool manual,int samples=4)
        {
            if(!manual) return;
            camera=cam;
            previous=cam.targetTexture;
            target=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default,samples);
            cam.targetTexture=target;
        }
        public void Draw()
        {
            if(!target) return;
            var saved=RenderTexture.active;
            try { camera.Render(); }
            finally { RenderTexture.active=saved; }
        }
        public Texture2D Capture()
        {
            if(!target) return ScreenCapture.CaptureScreenshotAsTexture();
            var saved=RenderTexture.active;
            var shot=new Texture2D(target.width,target.height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=target;
                shot.ReadPixels(new Rect(0,0,target.width,target.height),0,0,false);
                return shot;
            }
            finally { RenderTexture.active=saved; }
        }
        public void Dispose()
        {
            if(!target) return;
            camera.targetTexture=previous;
            if(RenderTexture.active==target) RenderTexture.active=previous;
            RenderTexture.ReleaseTemporary(target);
        }
    }

    // Exercise the same switching path as both the course panel and the 0 key.
    IEnumerator CheckWeather(bool day)
    {
        var dir=Path.GetFullPath(Path.Combine(Application.dataPath,day?"../Views/Day":"../Views/Weather"));
        Directory.CreateDirectory(dir);
        bool dxr=SystemInfo.supportsRayTracing && SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D12;
        int failures=0;
        void Expect(bool ok,string step)
        {
            if(ok) return;
            Debug.LogError("[WeatherCheck] "+step);
            failures++;
        }
        var args=System.Environment.GetCommandLineArgs();
        Expect(System.Array.IndexOf(args,"-force-d3d12")<0 || dxr,"requested DXR");
        bool full=System.Array.IndexOf(args,day?"-day-shots":"-weather-shots")>=0;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=-1;
        summerRequested=true;
        SwitchTo("10001",0);
        if(!details || !details.ClimateActive){ Debug.LogError("[WeatherCheck] missing climate"); Application.Quit(3); yield break; }
        yield return new WaitForSecondsRealtime(.5f);
        panel.Show();
        WeatherView(0);
        using var frames=new CheckFrames(cam,true);
        var pass=details.LightPass;
        var loaded=course;
        var position=cam.transform.position;
        // Check the real-time fade before freezing wind and particles for photos.
        yield return null;
        panel.Click("Weather2");
        float start=Time.time;
        bool blending=false;
        while(Time.time-start<1.35f && Time.timeScale>0)
        {
            yield return null;
            Place();
            float wet=Shader.GetGlobalVector("_SapporoWeather").y;
            blending|=wet>0 && wet<1;
        }
        Expect(blending && Shader.GetGlobalVector("_SapporoWeather").y==1 &&
            course==loaded && details.LightPass==pass && cam.transform.position==position,"rain transition");
        for(int w=1;w<=3;w++)
        {
            yield return null;
            panel.Click("Weather"+w);
            yield return null;
            Expect(details && details.ClimateActive && DisplayWeather==w && course==loaded &&
                cam.transform.position==position && details.LightPass==pass,"panel "+w);
        }
        if(day)
        {
            panel.Click("Time2");
            start=Time.time;
            blending=false;
            while(Time.time-start<1.7f && Time.timeScale>0)
            {
                yield return null;
                Place();
                float dusk=Shader.GetGlobalVector("_SapporoTime").y;
                blending|=dusk>0 && dusk<1;
            }
            Expect(blending && Shader.GetGlobalVector("_SapporoTime").y==1 &&
                DisplayWeather==3 && details.LightPass==pass && cam.transform.position==position,"dusk transition");
            panel.Click("CycleTime");
            yield return null;
            Expect(timeLapse && LapseAt(SecondsPerPeriod).Tint.z==1 &&
                LapseAt(SecondsPerPeriod*4).Tint.y==1,"day cycle");
            for(int k=0;k<4;k++)
            {
                panel.Click("Time"+k);
                yield return null;
                Expect(!timeLapse && period==k && course==loaded && DisplayWeather==3,"clock button "+k);
            }
        }
        Expect(panel.Misses==0,"panel buttons");
        foreach(var c in FindObjectsOfType<Canvas>()) c.enabled=false;
        float scale=Time.timeScale;
        Time.timeScale=0; // Identical phase for flags, rain, clouds and trees.
        for(int hour=day?0:1;hour<(day?4:2);hour++)
        for(int view=0;view<(full?WeatherViews.Length:1);view++)
        {
            if(day && view==0) ChangeTime(hour);
            WeatherView(view);
            var eye=cam.transform.position;
            for(int w=0;w<4;w++)
            {
                SwitchTo("10001",w);
                for(int f=0;f<(dxr?36:5);f++)
                {
                    yield return null;
                    frames.Draw();
                }
                yield return new WaitForEndOfFrame();
                var state=Shader.GetGlobalVector("_SapporoWeather");
                string name=WeatherViews[view].name+"-"+ForecastNames[w].ToLowerInvariant();
                if(day)
                {
                    name+="-"+TimesEn[hour].ToLowerInvariant();
                    Expect(Shader.GetGlobalVector("_SapporoTime")==SapporoLight.At(hour).Tint &&
                        (V)Shader.GetGlobalVector(SapporoStudy.SunId)==SapporoLight.At(hour).Sun,name+" solar state");
                }
                // A submitted dispatch can still fail on the GPU. The panorama
                // includes near and far surfaces under every weather preset.
                if(dxr && view==0) Expect(details.RayActive && CheckLightBuffer(pass,name),name+" GPU readback");
                Expect(course==loaded && details && details.ClimateActive && details.LightPass==pass &&
                    details.RayActive==dxr && DisplayWeather==w && !precipitation && cam.transform.position==eye &&
                    !flatsShown && details.AudienceMatches(true) && (state.x>0)==(w!=0) &&
                    state.y==(w==2?1:0) && state.z==(w==3?1:0),name);
                Debug.Log($"[Weather] {name} eye={eye} state={state} dxr={details.RayActive}");
                var shot=frames.Capture();
                File.WriteAllBytes(Path.Combine(dir,name+".png"),shot.EncodeToPNG());
                Destroy(shot);
            }
        }
        if(day && System.Array.IndexOf(args,"-material-shots")>=0)
        {
            yield return MaterialShots(frames);
            Expect(course==loaded && details.LightPass==pass && details.RayActive==dxr,"surface cameras");
            SwitchTo("10001",3);
        }
        bool Cleared()=>Shader.GetGlobalVector("_SapporoWeather")==Vector4.zero && !details.ClimateActive &&
            Shader.GetGlobalVector("_SapporoTime")==Vector4.zero && Shader.GetGlobalVector(SapporoStudy.SunId)==Vector4.zero;
        WeatherView(0);
        ToggleDetails();
        Expect(Cleared() && flatsShown && !details.SummerActive && details.LightPass==null,"stock restore");
        ToggleDetails();
        Expect(details.ClimateActive && DisplayWeather==3 && !flatsShown &&
            (!day || Shader.GetGlobalVector("_SapporoTime").z==1),"restore snow");
        natural=false; Place();
        Expect(Cleared() && details.SummerActive && flatsShown,"summer restore");
        natural=true; Place();
        trace=false; Place();
        Expect(details.ClimateActive && details.LightPass==null && DisplayWeather==3,"materials only");
        Overview(); Place();
        Expect(!flatsShown && details.ClimateActive,"aerial");
        SwitchTo("10009",0);
        yield return null;
        Expect(course && !details && Shader.GetGlobalVector("_SapporoWeather")==Vector4.zero &&
            Shader.GetGlobalVector(SapporoStudy.SunId)==Vector4.zero,"exit course");
        Time.timeScale=scale;
        Close();
        Debug.Log("[WeatherCheck] failed="+failures);
        Application.Quit(failures==0?0:3);
    }
}

internal sealed partial class SapporoStudy
{
    static readonly int weatherId=Shader.PropertyToID("_SapporoWeather");
    // Cloud cover, rainfall and snow cover. The extra component carries animation time.
    static readonly V[] climates={V.zero,new V(.8f,0,0),new V(1,1,0),new V(.9f,0,1)};
    GameObject district;
    MeshRenderer falling;
    V wetness,fromClimate;
    int forecast=-1;
    float changeTime;
    internal bool ClimateActive=>district && district.activeInHierarchy;

    void BuildClimate(Texture3D noise)
    {
        // Build after registering the finish geometry. The distant scenery
        // uses a baked city shadow map and adds no ray tracing instances.
        district=new GameObject("Sapporo • valley and city");
        district.transform.SetParent(summer.transform,false);
        district.SetActive(false);
        air.SetTexture("_CloudNoise",noise);
        glazing.SetTexture("_CloudNoise",noise);
        BuildCity(district);
        MountainBasin();
        BuildPrecipitation();
        BuildLamps(district);
    }

    void SetClimate(Camera cam,bool active,int target)
    {
        if(!active)
        {
            if(forecast<0) return;
            district.SetActive(false);
            skyline.enabled=true;
            Shader.SetGlobalVector(weatherId,Vector4.zero);
            ResetSun();
            forecast=-1;
            return;
        }
        if(forecast!=target)
        {
            if(forecast<0)
            {
                district.SetActive(true);
                skyline.enabled=false;
                wetness=climates[target];
            }
            forecast=target;
            fromClimate=wetness;
            changeTime=Time.time;
        }
        float t=Time.timeScale==0 ? 1:SmoothStep(0,1,(Time.time-changeTime)*.8f);
        wetness=V.Lerp(fromClimate,climates[target],t);
        float seconds=Time.timeScale==0 ? 11.6f:Time.time;
        Shader.SetGlobalVector(weatherId,new Vector4(wetness.x,wetness.y,wetness.z,seconds));
        falling.enabled=wetness.y+wetness.z>.001f;
        falling.transform.position=cam.transform.position;
    }

    void BuildPrecipitation()
    {
        // One repeated world-space volume around the viewer, rendered as
        // camera-facing quads. The shader computes drift and wraps positions.
        var random=new System.Random(9342);
        float Unit()=>(float)random.NextDouble();
        for(int i=0;i<16800;i++)
        {
            var seed=new V(Unit(),Unit(),Unit());
            var variation=new Color32((byte)random.Next(256),(byte)random.Next(256),255,255);
            int a=points.Count;
            Push(seed,V.up,variation,-1,-1); Push(seed,V.up,variation,1,-1);
            Push(seed,V.up,variation,1,1); Push(seed,V.up,variation,-1,1);
            Tri(a,a+1,a+2); Tri(a,a+2,a+3);
        }
        var m=new Material(SummerShader("Precipitation"));
        owned.Add(m);
        falling=Flush(district,"Passing showers",m);
        falling.localBounds=new Bounds(V.zero,66*V.one);
        falling.allowOcclusionWhenDynamic=false;
    }

    // A shallow basin around the urban plain. Sample noise in world space
    // so the ridgelines close cleanly across the azimuth seam.
    void MountainBasin()
    {
        const int sectors=704, bands=84;
        float Hill(float x,float z,float size,float seed)=>
            PerlinNoise(x/size+seed,z/size+44.7f-seed);
        float Peak(float x)=>Exp(-x*x);
        var grid=new V[(bands+1)*sectors];
        for(int i=0;i<sectors;i++)
        {
            float angle=i*(2*PI/sectors);
            V dir=new V(Sin(angle),0,Cos(angle));
            // Leave a lower opening toward the plain and a higher western spine.
            float high=.26f+.74f*SmoothStep(0,1,.49f-.54f*dir.x+.30f*dir.z);
            float near=1700+290*Hill(dir.x,dir.z,.32f,5.8f);
            float mid=2200+430*Hill(dir.x,dir.z,.28f,9.93f);
            float far=3060+610*Hill(dir.x,dir.z,.23f,21.34f);
            for(int j=0;j<=bands;j++)
            {
                float r=j==0?0:j==bands?5700:1170+j*35;
                float x=dir.x*r,z=dir.z*r;
                float n=Hill(x,z,643,21.3f);
                float detail=Hill(x,z,173,15.5f)*.64f+Hill(x,z,89,24.2f)*.29f+Hill(x,z,55,17.1f)*.07f;
                float ridge=1-Abs(2*Hill(x,z,355,32.4f)-1);
                float h=91*Peak((r-near)/274)+173*Peak((r-mid)/376)+306*Peak((r-far)/565);
                h*=high*(n*.61f+detail*.287f+ridge*.178f+.45f);
                h*=SmoothStep(0,1,(r-1270)/320);
                grid[j*sectors+i]=new V(x-42,h-4.08f,z-80);
            }
        }
        for(int j=0;j<=bands;j++)
        for(int i=0;i<sectors;i++)
        {
            int a=j*sectors+i,b=j*sectors+(i+1)%sectors;
            V normal=V.up;
            if(j>0 && j<bands)
            {
                var around=grid[b]-grid[j*sectors+(i+sectors-1)%sectors];
                var slope=grid[a+sectors]-grid[a-sectors];
                normal=V.Cross(slope,around).normalized;
            }
            Push(grid[a],normal,RGB(0xffffff));
            if(j==bands) continue;
            Tri(a,a+sectors,b+sectors);
            if(j!=0) Tri(a,b+sectors,b);
        }
        var m=new Material(SummerShader("Highlands"));
        owned.Add(m);
        Flush(district,"Western hills and river plain",m);
    }
}
