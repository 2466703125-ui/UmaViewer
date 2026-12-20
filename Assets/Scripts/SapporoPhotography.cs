using System;
using System.IO;
using UnityEngine;

public sealed partial class CourseScene
{
    const string ReconstructionKey="Sapporo.Reconstruction.v1", ExposureKey="Sapporo.Exposure.v1";
    static readonly int ClimateId=Shader.PropertyToID("_SapporoWeather");
    static readonly string[] AANames={"MSAA","TAA","TAA + FSR 1","MSAA + FSR 1"};
    int reconstructionMode,photoTarget=128;
    SapporoReconstruction reconstruction;
    bool photoArmed,photoActive,exportPending,observedView;
    Vector3 lastPhotoEye,lastClimate;
    Quaternion lastPhotoRotation;
    float lastFov,stillSince,exposureAt,frozenSeconds,exportStarted,noticeUntil;
    int lastBudget,exportFrame,lastForecast;
    bool lastAudience;
    SapporoLight exposureLight;
    RenderTexture exportTarget,previousTarget;
    string lastStillPath,photoNotice;
    GUIStyle photoStyle;

    void InitializePhotography(string[] args,bool check)
    {
        int flag=Array.IndexOf(args,"-sapporo-aa");
        if(flag>=0 && flag+1<args.Length && int.TryParse(args[flag+1],out int mode))
            reconstructionMode=Mathf.Clamp(mode,0,3);
        else if(!check) reconstructionMode=Mathf.Clamp(PlayerPrefs.GetInt(ReconstructionKey),0,3);
        int target=check?128:PlayerPrefs.GetInt(ExposureKey,128);
        photoTarget=target==64 || target==256 ? target : 128;
    }

    void PhotoNotice(string text,float seconds=3)
    {
        photoNotice=text;
        noticeUntil=Time.unscaledTime+seconds;
    }

    void SelectReconstruction(int mode)
    {
        reconstructionMode=mode;
        if(saveQuality) { PlayerPrefs.SetInt(ReconstructionKey,mode); PlayerPrefs.Save(); }
        Place();
        panel.Refresh();
        PhotoNotice((UiLocale.Chinese?"游览   ":"Tour   ")+AANames[mode]);
    }

    void SelectSamples(int count)
    {
        if(exportPending) CancelStill();
        photoTarget=count;
        if(saveQuality) { PlayerPrefs.SetInt(ExposureKey,count); PlayerPrefs.Save(); }
        ReleaseExposure();
        panel.Refresh();
    }

    void TogglePhoto()
    {
        if(exportPending) CancelStill();
        photoArmed=!photoArmed;
        ReleaseExposure();
        noticeUntil=0;
        Place();
        panel.Refresh();
    }

    void ReleaseExposure()
    {
        if(photoActive && timeLapse) timeChanged+=Time.time-exposureAt;
        if(details && details.LightPass!=null) details.LightPass.PhotoSamples=0;
        photoActive=false;
        stillSince=Time.unscaledTime;
    }

    void EndPhotography()
    {
        if(exportPending) RestoreTarget();
        ReleaseExposure();
        photoArmed=observedView=false;
        reconstruction?.Dispose();
        reconstruction=null;
        noticeUntil=0;
    }

    void SetTourAA(int mode,bool cut)
    {
        if((reconstruction?.Mode??0)!=mode)
        {
            reconstruction?.Dispose();
            reconstruction=mode==0?null:new SapporoReconstruction(cam,mode);
        }
        if(cut) reconstruction?.ResetHistory();
    }

    // Called after the weather and camera are placed, before URP submits the view.
    // Never pause Unity time or change the animator, the viewer AA or the live camera.
    void UpdatePhotography()
    {
        if(!NaturalPreview)
        {
            if(observedView || exportPending || reconstruction!=null) EndPhotography();
            return;
        }
        var pass=details.LightPass;
        bool rays=pass!=null && !pass.Failed;
        Vector3 eye=cam.transform.position;
        Quaternion rotation=cam.transform.rotation;
        Vector4 climate=Shader.GetGlobalVector(ClimateId);
        int budget=EffectiveQuality.Packed;
        bool cut=!observedView || (lastPhotoEye-eye).sqrMagnitude>32*32 ||
                 Mathf.Abs(Quaternion.Dot(rotation,lastPhotoRotation))<.94f || lastBudget!=budget;
        bool changed=cut || !lastPhotoEye.Equals(eye) || !lastPhotoRotation.Equals(rotation) ||
            lastFov!=cam.fieldOfView || !lastClimate.Equals((Vector3)climate) ||
            lastForecast!=previewWeather || lastAudience!=emptyStands;
        lastPhotoEye=eye;
        lastPhotoRotation=rotation;
        lastFov=cam.fieldOfView;
        lastClimate=climate;
        lastForecast=previewWeather;
        lastAudience=emptyStands;
        lastBudget=budget;
        observedView=true;
        if(changed || (photoActive && !rays && !exportPending))
        {
            if(exportTarget) CancelStill();
            ReleaseExposure();
        }
        if(exportPending && Time.unscaledTime-exportStarted>90) CancelStill();
        bool settled=!changed && (Time.timeScale==0 || (Time.unscaledTime-stillSince>=.32f &&
            (timeLapse || Time.time-timeChanged>=1.6f)));
        if(!photoActive && settled && (exportPending || (photoArmed && rays)))
        {
            if(exportPending && !exportTarget && !BeginStill()) return;
            exposureLight=CurrentLight();
            exposureAt=Time.time;
            frozenSeconds=climate.w;
            photoActive=true;
        }
        SetTourAA(photoActive?0:reconstructionMode,cut);
        if(!photoActive) return;
        climate.w=frozenSeconds;
        Shader.SetGlobalVector(ClimateId,climate);
        if(rays)
        {
            pass.Stride=2;
            pass.PhotoSamples=photoTarget;
        }
        if(exportTarget && Time.frameCount>exportFrame+1 && (!rays || pass.PhotoCount>=photoTarget))
            FinishStill(rays);
    }

    void RequestStill()
    {
        if(exportPending || !NaturalPreview) return;
        StopNavigation();
        ReleaseExposure();
        lastStillPath=null;
        exportPending=true;
        exportStarted=Time.unscaledTime;
        panel.Refresh();
    }

    bool BeginStill()
    {
        try
        {
            previousTarget=cam.targetTexture;
            exportTarget=new RenderTexture(3840,2160,24,RenderTextureFormat.ARGB32)
                {name="Sapporo 4K",antiAliasing=4};
            if(!exportTarget.Create()) throw new InvalidOperationException("Cannot allocate the 4K render target");
            cam.targetTexture=exportTarget;
            exportFrame=Time.frameCount;
            return true;
        }
        catch(Exception e)
        {
            Debug.LogWarning("[Photo] "+e.Message);
            CancelStill();
            return false;
        }
    }

    void RestoreTarget()
    {
        if(exportTarget)
        {
            if(cam && cam.targetTexture==exportTarget) cam.targetTexture=previousTarget;
            if(RenderTexture.active==exportTarget) RenderTexture.active=previousTarget;
            exportTarget.Release();
            Destroy(exportTarget);
        }
        previousTarget=exportTarget=null;
        exportPending=false;
        ReleaseExposure();
    }

    void CancelStill()
    {
        RestoreTarget();
        PhotoNotice(UiLocale.Chinese?"已取消 4K 导出":"4K capture cancelled");
        panel.Refresh();
    }

    void FinishStill(bool rays)
    {
        var saved=RenderTexture.active;
        Texture2D image=null;
        try
        {
            RenderTexture.active=exportTarget;
            image=new Texture2D(3840,2160,TextureFormat.RGB24,false);
            image.ReadPixels(new Rect(0,0,3840,2160),0,0,false);
            string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Screenshots/Sapporo"));
            Directory.CreateDirectory(dir);
            string path=Path.Combine(dir,"Sapporo-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".png");
            byte[] bytes=image.EncodeToPNG();
            using(var file=new FileStream(path,FileMode.CreateNew,FileAccess.Write)) file.Write(bytes,0,bytes.Length);
            lastStillPath=path;
            Debug.Log($"[Photo] 3840x2160 samples={(rays?photoTarget:0)} path={path}");
            PhotoNotice((UiLocale.Chinese?"已保存 4K  ·  ":"Saved 4K  ·  ")+"Screenshots/Sapporo/"+Path.GetFileName(path),6);
        }
        catch(Exception e)
        {
            Debug.LogWarning("[Photo] "+e.Message);
            PhotoNotice(UiLocale.Chinese?"4K 保存失败，请检查输出目录":"Cannot save 4K. Check the output directory.");
        }
        finally
        {
            if(image) Destroy(image);
            RenderTexture.active=saved;
            RestoreTarget();
            panel.Refresh();
        }
    }

    void DrawPhotography()
    {
        if(Event.current.type!=EventType.Repaint) return;
        if(exportTarget && Time.frameCount>exportFrame)
            GUI.DrawTexture(new Rect(0,0,Screen.width,Screen.height),exportTarget,ScaleMode.ScaleToFit);
        bool zh=UiLocale.Chinese;
        string status=null;
        var pass=details.LightPass;
        if(exportPending || photoArmed)
        {
            status=exportPending?"4K   /   Esc   ·   ":(zh?"摄影   P   ·   ":"Photo   P   ·   ");
            if(pass==null || pass.Failed) status+=zh?"光栅模式，单帧输出":"Raster, single frame";
            else if(!photoActive) status+=zh?"停稳后开始累积":"Hold still to accumulate";
            else status+=$"{pass.PhotoCount} / {photoTarget}"+(zh?"  采样":"  samples");
        }
        if(!exportPending && Time.unscaledTime<noticeUntil) status=photoNotice;
        if(status==null) return;
        if(photoStyle==null) photoStyle=new GUIStyle(GUI.skin.box) {
            font=UiLocale.FontFor(LabelWeight.Medium),fontSize=16,alignment=TextAnchor.MiddleCenter
        };
        GUI.Box(new Rect(Screen.width*.5f-260,Screen.height-108,520,35),status,photoStyle);
    }

    sealed partial class CoursePanel
    {
        void PhotoPage()
        {
            bool zh=UiLocale.Chinese;
            Button("PhotoBack",zh?"‹  画质":"‹  Quality",14,60,100,42,()=>{page=Page.Quality;Refresh();},pale,19);
            Label(zh?"摄影与抗锯齿":"Photo & AA",119,60,199,42,20,ink,false,true);
            Label(zh?"游览画面   J":"Tour rendering   J",16,109,296,32,18,muted,true,true);
            for(int i=0;i<4;i++)
            {
                int n=i;
                Button("AA"+i,AANames[i],14+(i%2)*156,144+(i/2)*46,148,41,()=>scene.SelectReconstruction(n),
                       scene.reconstructionMode==i?chosen:Color.white,17);
            }
            Label(zh?"FSR 1 内部分辨率 77%":"FSR 1 renders at 77% scale",14,232,304,32,16,muted);
            Label(zh?"静止摄影采样数":"Still samples",16,266,296,32,18,muted,true,true);
            for(int i=0;i<3;i++)
            {
                int n=64<<i;
                Button("Samples"+n,n.ToString(),14+104*i,302,96,42,()=>scene.SelectSamples(n),
                       scene.photoTarget==n?chosen:Color.white,19);
            }
            bool on=scene.photoArmed;
            Button("ArmPhoto",on?(zh?"退出摄影   P":"End photo   P"):(zh?"静止摄影   P":"Photo mode   P"),
                   14,355,304,45,scene.TogglePhoto,on?chosen:pale,19);
            Button("Save4K",scene.exportPending?(zh?"取消导出   Esc":"Cancel   Esc"):(zh?"保存 4K 照片   F11":"Save 4K PNG   F11"),
                   14,408,304,47,()=>{if(scene.exportPending) scene.CancelStill(); else scene.RequestStill();},chosen,19);
            bool dxr=scene.details && scene.details.LightPass!=null && !scene.details.LightPass.Failed;
            Label(dxr?(zh?"移动时恢复游览，停稳后重新累积":"Move to tour, hold still to sample"):
                  (zh?"光追未启用，4K 将保存单帧":"DXR off. Single frame 4K output."),14,466,304,40,16,muted);
        }
    }
}
