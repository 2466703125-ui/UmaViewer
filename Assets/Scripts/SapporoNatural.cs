using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class CourseScene
{
    bool natural,trace;
    float modeExpires;
    void SetLightingMode()
    {
        if(Input.GetKeyDown(KeyCode.F3)) natural=!natural;
        else if(Input.GetKeyDown(KeyCode.F4))
        {
            trace=!natural || !trace;
            natural=true;
        }
        else return;
        if(!summerTour)
        {
            summerTour=true;
            emptyStands=true;
            details.HideAudience(true);
        }
        if(!detailed) ToggleDetails();
        if(!details.StudyActive) details.SetStudy(true);
        studyMode=details.StudyActive;
        summerRequested=true;
        Place();
        panel.Refresh();
        modeExpires=Time.unscaledTime+3;
    }

    static bool CheckLightBuffer(SapporoRayLight pass,string view)
    {
        var tex=pass.Output;
        if(!tex || pass.Samples<2) return false;
        var prev=RenderTexture.active;
        var copy=new Texture2D(tex.width,tex.height,TextureFormat.RGBAFloat,false,true);
        try
        {
            RenderTexture.active=tex;
            copy.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0,false);
            var values=copy.GetRawTextureData<Color>();
            int pixels=0,dark=0,open=0,partial=0,distant=0;
            for(int i=0;i<values.Length;i+=5)
            {
                var p=values[i];
                if(!(p.a>0 && p.a<=2048 && p.r>=0 && p.g>=0 && p.b>=0 && p.r<=1 && p.g<=1 && p.b<=1)) return false;
                if(p.a>1350) continue;
                if(p.a>210 && p.r<.75f) distant++;
                pixels++;
                if(p.r<.25f) dark++;
                if(p.r>.75f) open++;
                if(p.g>.025f && p.g<.975f) partial++;
            }
            RenderTexture.active=pass.Indirect;
            copy.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0,false);
            values=copy.GetRawTextureData<Color>();
            int bounced=0,reflected=0,fresh=0,reused=0;
            for(int i=0;i<values.Length;i+=5)
            {
                var p=values[i];
                if(!(p.r>=0 && p.g>=0 && p.b>=0 && p.maxColorComponent<4 && p.a>=-32 && p.a<=1)) return false;
                if(p.a==-1) fresh++;
                if(p.a< -1) reused++;
                if(p.a>.5f) reflected++;
                else if(p.maxColorComponent>.001f) bounced++;
            }
            Debug.Log($"[Sun] {view} samples={pass.Samples} pixels={pixels} shadow={dark} sun={open} partialAO={partial} farShadow={distant} bounce={bounced} reflection={reflected}");
            if(view=="circuit") return distant>50 && open>100;
            if(view=="glass") return reflected>50;
            if(view=="sweep")
            {
                Debug.Log($"[Movement] turning reuse={reused} reset={fresh}");
                return reused>500 && fresh>10;
            }
            return pixels>200 && dark>5 && open>5 && partial>5 && bounced>5;
        }
        finally {RenderTexture.active=prev;Destroy(copy);}
    }

    IEnumerator CheckNatural()
    {
        bool dxr=SystemInfo.supportsRayTracing && SystemInfo.graphicsDeviceType==GraphicsDeviceType.Direct3D12;
        Debug.Log($"[Sun] {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType} supports={dxr}");
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Views/Natural"));
        Directory.CreateDirectory(dir);
        SwitchTo("10001",0);
        yield return new WaitForSecondsRealtime(.55f);
        foreach(var c in FindObjectsOfType<Canvas>()) c.enabled=false;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=-1;
        // Keep wind and flags at the same phase in all three comparison shots.
        float timeScale=Time.timeScale;
        Time.timeScale=0;
        int failed=0;
        void Check(bool ok,string step)
        {
            if(ok) return;
            failed++;
            Debug.LogError("[NaturalCheck] "+step);
        }
        Check(details && gateObject && details.AudienceMatches(true),"first load");
        var args=Environment.GetCommandLineArgs();
        using var frames=new CheckFrames(cam,Array.IndexOf(args,"-offscreen-check")>=0);
        if(Array.IndexOf(args,"-force-d3d12")>=0) Check(dxr,"DXR requested but unavailable");
        if(Array.IndexOf(args,"-force-d3d11")>=0) Check(!dxr,"DX11 fallback");

        summerRequested=true;
        for(int mode=0;mode<3;mode++)
        {
            natural=mode!=0;
            trace=mode==2;
            for(int i=0;i<SummerViews.Length;i++)
            {
                SummerView(i);
                for(int j=0;j<12;j++) {yield return null; frames.Draw();}
                bool active=dxr && trace;
                string label=SummerViews[i].name+(mode==0?"-old":mode==1?"-material":"-new");
                Check(details && details.StudyActive && details.AudienceMatches(true) &&
                    details.SummerActive && details.RayActive==active,label+" preview state");
                double t=Time.realtimeSinceStartupAsDouble;
                int count=0;
                do{count++;yield return null;frames.Draw();}while(Time.realtimeSinceStartupAsDouble-t<.47 || count<26);
                Debug.Log($"[Natural] {label} fps={count/(Time.realtimeSinceStartupAsDouble-t):F1}");
                yield return new WaitForEndOfFrame();
                if(active) Check(details.RayActive && CheckLightBuffer(details.LightPass,label),label+" GPU readback");
                var shot=frames.Capture();
                File.WriteAllBytes(Path.Combine(dir,label+".png"),shot.EncodeToPNG());
                Destroy(shot);
            }
        }
        bool Clear()=>!details.SummerActive && details.LightPass==null && Shader.GetGlobalFloat("_SapporoNatural")==0;
        trace=false;
        Place();
        Check(details.SummerActive && details.LightPass==null && Shader.GetGlobalFloat("_SapporoNatural")==1,"DXR off");
        natural=false;
        Place();
        Check(details.SummerActive && Shader.GetGlobalFloat("_SapporoNatural")==0,"previous lighting");
        natural=trace=true;
        Place();
        yield return null;
        frames.Draw();
        yield return new WaitForEndOfFrame();
        Check(details.RayActive==dxr,"DXR restored");
        ToggleDetails(); Place();
        Check(Clear() && details.StudyLayoutOK && details.AudienceMatches(false),"original model");
        ToggleDetails(); Place();
        yield return null;
        frames.Draw();
        yield return new WaitForEndOfFrame();
        Check(details.SummerActive && details.AudienceMatches(true) && details.RayActive==dxr,"preview restored");
        var pass=details.LightPass;
        bool capture=Array.IndexOf(args,"-movement-shots")>=0;
        bool circuit=Array.IndexOf(args,"-circuit-shots")>=0;
        if(circuit)
        {
            string folder=Path.Combine(dir,"Circuit");
            Directory.CreateDirectory(folder);
            IEnumerator Inspect(string name)
            {
                for(int j=0;j<40;j++) {yield return null; frames.Draw();}
                yield return new WaitForEndOfFrame();
                Check(details.SummerActive && details.LightPass==pass && details.RayActive==dxr,name);
                if(dxr) Check(details.RayActive && CheckLightBuffer(pass,name),name+" GPU readback");
                var image=frames.Capture();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());
                Destroy(image);
            }
            foreach(int j in new[]{0,2,4,9,10,11,12,13,14,15})
            {
                StudyView(j);
                yield return Inspect(StudyViews[j].name);
            }
            (focus,yaw,pitch,radius)=(new Vector3(24,18.8f,164.94f),-26,-4,12);
            Place();
            yield return Inspect("glass");
            (focus,yaw,pitch,radius)=(new Vector3(23,10,158),-28,-6,36);
            Place();
            yield return Inspect("steps");
            for(int j=0;j<24;j++)
            {
                yield return null;
                Turn(new Vector2(.36f,.065f),false);
                Place();
                frames.Draw();
                yield return new WaitForEndOfFrame();
            }
            Check(details.LightPass==pass && details.SummerActive,"continuous orbit");
            if(dxr) Check(details.RayActive && CheckLightBuffer(pass,"sweep"),"moving history");
        }
        IEnumerator CheckView(string label)
        {
            Place();
            for(int frame=0;frame<(capture?32:2);frame++) {yield return null; frames.Draw();}
            yield return new WaitForEndOfFrame();
            bool same=details.LightPass==pass;
            Debug.Log($"[Movement] {label} eye={cam.transform.position} preview={details.SummerActive} samePass={same}");
            Check(details.SummerActive && Shader.GetGlobalFloat("_SapporoNatural")==1 &&
                details.RayActive==dxr && same,label);
            if(!capture) yield break;
            string folder=Path.Combine(dir,"Movement");
            Directory.CreateDirectory(folder);
            var image=frames.Capture();
            File.WriteAllBytes(Path.Combine(folder,label+".png"),image.EncodeToPNG());
            Destroy(image);
        }
        // A single scroll step and a four-degree orbit cross the old Z=40
        // cutoff in opposite directions.
        (focus,yaw,pitch,radius)=(new Vector3(40,11.27f,121),-60,12,156);
        yield return CheckView("stand");
        Zoom(cam.pixelRect.center,-1,1);
        yield return CheckView("zoom-out");
        Turn(new Vector2(-4,0),false);
        yield return CheckView("orbit");
        var eye=cam.transform.position;
        Turn(new Vector2(12,-7),true);
        yield return CheckView("look");
        Check(Vector3.Distance(cam.transform.position,eye)<.001f,"stationary look");
        Overview();
        yield return CheckView("aerial");
        Zoom(cam.pixelRect.center,-120,1);
        yield return CheckView("max-zoom");
        Turn(new Vector2(180,85),true);
        yield return CheckView("sky");
        SummerView(0);
        yield return CheckView("return");
        summerRequested=false;
        Place();
        Check(Clear(),"preview off");
        summerRequested=true;
        Place();
        SwitchTo("10001",2);
        Check(details && details.ClimateActive && DisplayWeather==2 && !precipitation,"rain");
        SwitchTo("10009",0);
        yield return null;
        Check(course && FindObjectsOfType<SapporoStudy>(true).Length==0,"change course");
        Time.timeScale=timeScale;
        Close();
        Debug.Log("[NaturalCheck] failed="+failed);
        Application.Quit(failed==0?0:3);
    }

    GUIStyle courseStatus;
    void OnGUI()
    {
        if(!testing && NaturalPreview) DrawPhotography();
        if(cabin!=null){DrawTokyoCar();return;}
        if(details && statsVisible) meter.Draw(details);
        if(!details || testing) return;
        bool hint=Time.unscaledTime<modeExpires;
        if(walking)
        {
            var ui=UmaViewerUI.Instance;
            if(photoArmed || exportPending || !ui || !ui.canvasScaler.isActiveAndEnabled ||
                !ui.SceneList.transform.parent.parent.gameObject.activeInHierarchy) return;
            if(sprintView>0 && Event.current.type==EventType.Repaint) DrawAirflow();
        }
        bool resume=walking && walkCursorFree;
        if(!hint && !resume) return;
        if(courseStatus==null) courseStatus=new GUIStyle(GUI.skin.box) {
            font=UiLocale.FontFor(LabelWeight.Medium),fontSize=15,alignment=TextAnchor.MiddleCenter
        };
        if(walking)
        {
            bool zh=UiLocale.Chinese;
            string paceName=racing?(zh?$"{pace.Gear} 挡  {pace.GearKmh:F1} km/h":$"Gear {pace.Gear}  {pace.GearKmh:F1} km/h"):
                (pace.Jogging?(zh?"慢跑":"Jog"):(zh?"步行":"Walk"));
            string help=resume?(zh?"点击场景继续控制角色    V 返回自由镜头":"Click the scene to resume    V Free camera"):
                (zh?$"WASD {paceName}   空格 跳跃   Shift 换挡   R 模式   K 时速表   L 位置":
                    $"WASD {paceName}   Space Jump   Shift Pace   R Mode   K Gauge   L Position")+
                (zh?"\n按住 C 鼠标环视，WASD 转向    Alt 操作界面    Esc 释放鼠标    V 退出":
                    "\nHold C to look, WASD to steer    Alt UI    Esc Free cursor    V Exit");
            if(racing && !resume)
            {
                var p=pace.Profile;
                help+=$"\n{(zh?"四挡目标":"Top gear")}  {p.kmh:F1} km/h    ·    {p.Basis(zh)}    {p.date}  {p.GradeLabel(zh)}";
            }
            float width=Mathf.Min(Screen.width-16,resume?380:636);
            GUI.Box(new Rect((Screen.width-width)*.5f,Screen.height*.1f,width,resume?32:racing?76:54),help,courseStatus);
            return;
        }
        string text;
        if(UiLocale.Chinese)
        {
            string status=!trace?"关":details.RayActive?"开":"不可用";
            text=!details.SummerActive ? "札幌   /   写实预览已关闭" : !natural ? "札幌   /   盛夏" :
                $"T   {(timeLapse?"自动循环":DayLabel(period))}     /     0   {WeatherNames[DisplayWeather]}     /     F4   光追{status}";
        }
        else
        {
            string status=!trace?"off":details.RayActive?"on":"unavailable";
            text=!details.SummerActive ? "Sapporo   /   Preview off" : !natural ? "Sapporo   /   Summer" :
                $"T   {(timeLapse?"Time lapse":DayLabel(period))}     /     0   {ForecastNames[DisplayWeather]}     /     F4   DXR {status}";
        }
        if(NaturalPreview) text+=(UiLocale.Chinese?"     /     F1   画质":"     /     F1   Quality");
        GUI.Box(new Rect(Screen.width*.5f-274,Screen.height-67,548,35),text,courseStatus);
    }
}

internal sealed partial class SapporoDetail
{
    internal bool RayActive => study && study.LightPass!=null && study.LightPass.Samples>0 && !study.LightPass.Failed;
    internal SapporoRayLight LightPass => study ? study.LightPass : null;
}

internal sealed partial class SapporoStudy
{
    internal SapporoRayLight LightPass {get;private set;}
    int lightingMode;
    RenderTexture photo;
    Material glazing;
    static readonly int naturalId=Shader.PropertyToID("_SapporoNatural");

    void SetLighting(Camera cam,int mode)
    {
        if(lightingMode==mode) return;
        if(LightPass!=null)
        {
            LightPass.Dispose();
            LightPass=null;
        }
        lightingMode=mode;
        Shader.SetGlobalFloat(naturalId,mode==0?0:1);
        if(mode!=0 && !photo)
        {
            var hdri=Resources.Load<Texture2D>(Folder+"kloofendal_48d_partly_cloudy_puresky_4k");
            if(hdri)
            {
                var tone=new Material(SummerShader("DaylightDome"));
                owned.Add(tone);
                photo=new RenderTexture(panorama.descriptor)
                    {name="Kloofendal daylight",wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
                owned.Add(photo);
                if(photo.Create()) DrawSky(hdri,photo,tone);
                else photo=null;
            }
        }
        var sky=mode!=0 && photo ? photo:panorama;
        glazing.SetTexture("_Sky",sky);
        air.SetTexture("_Sky",sky);
        if(mode<2 || !SystemInfo.supportsRayTracing || SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Direct3D12) return;
        try {LightPass=new SapporoRayLight(cam,air,summer.transform,casters,surveyedGround,glazing);}
        catch(Exception ex){Debug.LogWarning("[Sun] DXR unavailable. "+ex);}
    }
}
