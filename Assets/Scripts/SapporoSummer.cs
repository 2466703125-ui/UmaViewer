using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene
{
    bool summerTour,summerRequested;
    static readonly (string name,V point,float heading,float angle,float distance)[] SummerViews={
        ("finish",new V(40,11.27f,121),-48,-5.8f,72),
        ("grass",new V(75,.83f,111),-65,-5.2f,5.2f),
        ("rail",new V(64,.86f,89.7f),-53,-5.2f,4.7f),
        ("stand",new V(43,15.2f,151),-31,-.4f,77),
        ("flowers",new V(52,1.34f,117.3f),-68,7.4f,6.7f),
        ("grove",new V(101,3.57f,134.7f),-33,-3.2f,14.55f)
    };

    void SummerView(int i)
    {
        StopWalk();
        var v=SummerViews[i];
        (focus,yaw,pitch,radius)=(v.point,v.heading,v.angle,v.distance);
        Place();
    }

    IEnumerator CheckSummer()
    {
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Views/Summer"));
        Directory.CreateDirectory(dir);
        SwitchTo("10001",0);
        yield return new WaitForSecondsRealtime(.55f);
        foreach(var c in FindObjectsOfType<Canvas>()) c.enabled=false;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=-1;
        int failed=details && gateObject && details.AudienceMatches(true)?0:1;
        Debug.Log($"[Summer] {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceName}");
        for(int i=0;i<SummerViews.Length;i++)
        foreach(bool hd in new[]{false,true})
        {
            summerRequested=hd;
            SummerView(i);
            for(int j=0;j<12;j++) yield return null;
            if(!details || !details.StudyActive || !details.AudienceMatches(true) || details.SummerActive!=hd) failed++;
            string label=SummerViews[i].name+(hd?"-new":"-old");
            double t=Time.realtimeSinceStartupAsDouble;
            int count=0;
            do{count++; yield return null;}while(Time.realtimeSinceStartupAsDouble-t<.68);
            Debug.Log($"[Summer] {label} fps={count/(Time.realtimeSinceStartupAsDouble-t):F1}");
            yield return new WaitForEndOfFrame();
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir,label+".png"),shot.EncodeToPNG());
            Destroy(shot);
        }
        details.HideAudience(false);
        if(!details.AudienceMatches(false)) failed++;
        details.HideAudience(true);
        ToggleDetails(); Place();
        if(details.SummerActive || !details.StudyLayoutOK || !details.AudienceMatches(false)) failed++;
        ToggleDetails(); Place();
        if(!details.SummerActive || !details.StudyLayoutOK || !details.AudienceMatches(true)) failed++;
        Overview(); Place();
        if(!details.SummerActive) failed++;
        SummerView(0);
        SwitchTo("10001",2);
        if(!details || details.SummerActive) failed++;
        SwitchTo("10009",0);
        yield return null;
        if(!course || FindObjectsOfType<SapporoStudy>(true).Length!=0) failed++;
        Close();
        Debug.Log("[SummerCheck] failed="+failed);
        Application.Quit(failed==0?0:3);
    }
}

internal sealed partial class SapporoDetail
{
    internal bool SummerActive => study && study.SummerActive;
    internal bool ClimateActive => study && study.ClimateActive;
    internal void SetSummer(bool requested,Camera cam,GameObject sky,int mode,int weather,SapporoLight light)
    {
        if(!study) return;
        // Orbiting a fixed target can take the eye outside the home straight.
        // Keep the selected look alive. Only individual effects fade with distance.
        study.Summer(requested && study.isActiveAndEnabled,cam,sky,mode,weather,light);
    }
}

internal sealed partial class SapporoStudy
{
    GameObject summer;
    Material air;
    Transform atmosphere;
    RenderTexture panorama;
    UniversalAdditionalCameraData cameraData;
    CameraOverrideOption depthOption,opaqueOption;
    Renderer[] dome;
    bool summerFailed;
    internal bool SummerActive => summer && summer.activeInHierarchy;
    Shader SummerShader(string name)
    {
        var s=Resources.Load<Shader>(Folder+name);
        if(!s || !s.isSupported) throw new System.InvalidOperationException("Missing summer shader "+name);
        return s;
    }

    void BuildSummer(GameObject sky)
    {
        summer=new GameObject("Sapporo • home straight");
        summer.transform.SetParent(transform,false);
        summer.SetActive(false);
        var noise=new Texture3D(64,64,64,TextureFormat.R8,false)
            {wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
        owned.Add(noise);
        var bytes=new byte[64*64*64];
        new System.Random(807).NextBytes(bytes);
        noise.SetPixelData(bytes,0);
        noise.Apply(false,true);
        var clouds=new Material(SummerShader("SummerSky"));
        owned.Add(clouds);
        clouds.SetTexture("_Noise",noise);
        panorama=new RenderTexture(4096,1024,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)
            {name="Sapporo daylight",wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp};
        owned.Add(panorama);
        if(!panorama.Create()) throw new System.InvalidOperationException("Sky map allocation failed");
        DrawSky(null,panorama,clouds);
        air=new Material(SummerShader("SummerLight"));
        owned.Add(air);
        air.SetTexture("_Sky",panorama);
        Push(new V(-1,-1,0),V.up,RGB(0xffffff));
        Push(new V(3,-1,0),V.up,RGB(0xffffff));
        Push(new V(-1,3,0),V.up,RGB(0xffffff));
        Tri(0,1,2);
        var r=Flush(summer,"Summer atmosphere",air);
        // The vertex shader draws a full-screen triangle in clip space.
        // Its culling bounds must follow the eye even when facing away.
        atmosphere=r.transform;
        r.localBounds=new Bounds(V.zero,V.one*2);
        r.allowOcclusionWhenDynamic=false;
        dome=System.Array.FindAll(sky.GetComponentsInChildren<Renderer>(true),x=>!x.forceRenderingOff);
        BuildFinishGarden();
        BuildClimate(noise);
    }

    void EndSummer()
    {
        if(!summer || !summer.activeSelf) return;
        SetClimate(null,false,0);
        SetLighting(null,0);
        summer.SetActive(false);
        foreach(var r in dome) if(r) r.forceRenderingOff=false;
        if(cameraData)
        {
            cameraData.requiresColorOption=opaqueOption;
            cameraData.requiresDepthOption=depthOption;
        }
        field.SetFloat("_Summer",0);
        railPaint.SetFloat("_Summer",0);
        prevEye=V.positiveInfinity;
    }

    static void DrawSky(Texture source,RenderTexture target,Material material)
    {
        var saved=RenderTexture.active;
        try { Graphics.Blit(source,target,material,0); }
        finally { RenderTexture.active=saved; }
    }

    internal void Summer(bool active,Camera cam,GameObject sky,int mode,int weather,SapporoLight light)
    {
        if(!active || summerFailed) {EndSummer();return;}
        if(!summer)
        {
            try { BuildSummer(sky); }
            catch(System.Exception ex)
            {
                Debug.LogException(ex);
                summerFailed=true;
                return;
            }
        }
        if(!summer.activeSelf)
        {
            cameraData=cam.GetUniversalAdditionalCameraData();
            opaqueOption=cameraData.requiresColorOption;
            depthOption=cameraData.requiresDepthOption;
            cameraData.requiresColorOption=cameraData.requiresDepthOption=CameraOverrideOption.On;
            foreach(var r in dome) if(r) r.forceRenderingOff=true;
            summer.SetActive(true);
            field.SetFloat("_Summer",1);
            railPaint.SetFloat("_Summer",1);
            prevEye=V.positiveInfinity;
        }
        SetClimate(cam,mode>0,weather);
        SetLighting(cam,mode);
        if(mode>0) SetSun(light);
        atmosphere.position=cam.transform.position;
        // Preserve haze near the track without washing out an aerial view.
        float separation=Sqrt(groundBounds.SqrDistance(cam.transform.position));
        air.SetFloat("_MistScale",1/(1+.012f*Max(0,separation-18)));
        float tan=Tan(cam.fieldOfView*Deg2Rad*.5f);
        air.SetVector("_Forward",cam.transform.forward);
        air.SetVector("_Right",cam.transform.right*tan*cam.aspect);
        air.SetVector("_Up",cam.transform.up*tan);
    }
}
