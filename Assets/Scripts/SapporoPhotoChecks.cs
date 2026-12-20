using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public sealed partial class CourseScene
{
    IEnumerator CheckPhotos(string[] args)
    {
        int errors=0;
        void Expect(bool ok,string test)
        {
            if(ok) return;
            Debug.LogError("[PhotoCheck] FAILED "+test);
            errors++;
        }
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Views/Photos"));
        Directory.CreateDirectory(dir);
        yield return new WaitForSecondsRealtime(.5f);
        var loaded=course;
        bool dxr=SapporoQuality.SupportsRays;
        var pass=details.LightPass;
        var pipeline=UniversalRenderPipeline.asset;
        float scale=pipeline.renderScale;
        var data=cam.GetComponent<UniversalAdditionalCameraData>();
        bool post=data.renderPostProcessing,msaa=cam.allowMSAA;
        var initialAA=data.antialiasing;
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=-1;
        panel.Show();
        using(var frames=new CheckFrames(cam,true))
        {
            void Save(string name)
            {
                var shot=frames.Capture();
                File.WriteAllBytes(Path.Combine(dir,name+".png"),shot.EncodeToPNG());
                Destroy(shot);
            }
            var original=cam.targetTexture;
            foreach(var key in new[]{"Quality","PhotoPage","Samples64","Samples256","Samples128","ArmPhoto","ArmPhoto"})
            {
                yield return null;
                panel.Click(key);
            }
            Expect(!photoArmed && photoTarget==128,"sample and photo buttons");
            foreach(int mode in new[]{1,2,3,0})
            {
                yield return null;
                panel.Click("AA"+mode);
                for(int f=0;f<18;f++) { yield return null; Place(); frames.Draw(); }
                bool taa=reconstruction?.Temporal??false,fsr=reconstruction?.Upscaled??false;
                Debug.Log($"[Reconstruction] mode={mode} TAA={taa} FSR={fsr} rays={pass?.Output?.width}x{pass?.Output?.height}");
                Expect(taa==(mode==1 || mode==2) && fsr==(mode>=2),"URP mode "+mode);
                Expect(pipeline.renderScale==scale && data.renderPostProcessing==post &&
                    cam.allowMSAA==msaa && data.antialiasing==initialAA,"restore settings "+mode);
                int width=(int)(Screen.width*(mode>=2?.77f:1));
                if(dxr) Expect(pass?.Output && pass.Output.width==(width+1)/2,"render size "+mode);
                Save("aa-"+mode);
            }
            Expect(panel.Misses==0,"button hit tests");
            foreach(var canvas in FindObjectsOfType<Canvas>()) canvas.enabled=false;
            // Keep the clock running for the debounce and time-lapse tests.
            // Render deliberately without settling to exercise a moving camera.
            MaterialView(0);
            ChangeTime(3,true);
            SelectReconstruction(2);
            SelectSamples(64);
            TogglePhoto();
            for(int i=0;i<20;i++)
            {
                yield return null;
                yaw+=.1f;
                Place();
                frames.Draw();
                Expect(!photoActive && reconstruction?.Mode==2,"tour while rotating");
            }
            if(dxr)
            {
                float until=Time.unscaledTime+3;
                while(!photoActive && Time.unscaledTime<until) { yield return null; Place(); frames.Draw(); }
                var heldLight=CurrentLight();
                var heldClimate=Shader.GetGlobalVector(ClimateId);
                for(int i=0;i<66;i++) { yield return null; Place(); frames.Draw(); }
                Expect(photoActive && pass?.PhotoCount==64 && CurrentLight().Sun==heldLight.Sun &&
                    Shader.GetGlobalVector(ClimateId)==heldClimate && reconstruction==null,"freeze local animation");
                Debug.Log($"[PhotoCheck] active clock samples={pass?.PhotoCount}");
            }
            TogglePhoto();
            Expect(!photoActive && reconstruction?.Mode==2,"leave exposure");
            SelectReconstruction(0);
            Time.timeScale=0;
            ChangeTime(1);
            SelectSamples(256);
            TogglePhoto();
            if(dxr)
            {
                for(int i=0;i<258;i++) { yield return null; Place(); frames.Draw(); }
                Expect(pass?.PhotoCount==256 && pass.PathFrameCount==256,"256 samples and auto stop");
                Debug.Log($"[PhotoCheck] extended samples={pass?.PhotoCount}");
            }
            TogglePhoto();
            SelectSamples(128);
            foreach(var state in new[]{(index:3,hour:2,sky:0),(index:1,hour:1,sky:0),(index:0,hour:3,sky:2)})
            {
                string name=MaterialViews[state.index].name;
                MaterialView(state.index);
                ChangeTime(state.hour);
                SwitchTo("10001",state.sky);
                for(int i=0;i<36;i++) { yield return null; Place(); frames.Draw(); }
                yield return new WaitForEndOfFrame();
                Save(name+"-tour");
                TogglePhoto();
                for(int i=0;i<(dxr?photoTarget+3:3);i++) { yield return null; Place(); frames.Draw(); }
                yield return new WaitForEndOfFrame();
                Save(name+"-photo");
                Debug.Log($"[PhotoCheck] {name} dxr={dxr} samples={pass?.PhotoCount} dispatches={pass?.PathFrameCount}");
                Expect(dxr?photoActive && pass!=null && pass.PathFrameCount==128 && pass.PhotoCount==128 &&
                    CheckLightBuffer(pass,name):!photoActive && pass==null,"accumulation "+name);
                yaw+=1;
                Place();
                Expect(!photoActive && (!dxr || pass?.PhotoSamples==0),"motion reset");
                yaw-=1;
                Place();
                yield return null;
                Place();
                frames.Draw();
                if(dxr) Expect(photoActive && pass?.PhotoCount==1,"resume from one sample");
                TogglePhoto();
                if(state.index!=3) continue;
                RequestStill();
                Place();
                Expect(exportTarget && cam.targetTexture==exportTarget,"start export");
                ChangeTime(state.hour);
                Expect(!exportPending && !exportTarget && cam.targetTexture==original,"cancel export");
                if(Array.IndexOf(args,"-photo-4k")<0) continue;
                RequestStill();
                for(int i=0;i<photoTarget+30 && exportPending;i++) { yield return null; Place(); frames.Draw(); }
                Expect(!exportPending && cam.targetTexture==original && File.Exists(lastStillPath),"4K PNG and camera restore");
                if(exportPending) CancelStill();
                if(File.Exists(lastStillPath)) File.Copy(lastStillPath,Path.Combine(dir,"track-4k.png"),true);
            }
            Expect(course==loaded && details.LightPass==pass,"single scene");
            SelectReconstruction(2);
            TogglePhoto();
            Place();
            frames.Draw();
            SwitchTo("10001",0);
            Expect(!photoActive && reconstruction?.Mode==2,"weather resumes tour");
            ToggleDetails();
            Expect(reconstruction==null && !photoArmed && !exportPending,"exit preview");
        }
        Time.timeScale=1;
        Close();
        Debug.Log("[PhotoCheck] failed="+errors);
        Application.Quit(errors==0?0:3);
    }
}
