using System;
using System.Collections;
using System.IO;
using UnityEngine;

public sealed partial class CourseScene
{
    // Only used by the interactive benchmark player. Leave the real swap chain,
    // MSAA, frame cap, UI, animation clock and wind running. No manual renders.
    IEnumerator MeasureQuality(string[] args)
    {
        bool tour=Array.IndexOf(args,"-quality-tour")>=0;
        bool walk=Array.IndexOf(args,"-measure-walk")>=0;
        bool rain=Array.IndexOf(args,"-measure-rain")>=0;
        if(rain)
        {
            SwitchTo("10001",2);
            ChangeTime(2);
            MaterialView(0);
        }
        if(walk)
        {
            ToggleWalk();
            if(!walking) { Application.Quit(3); yield break; }
            pace.Shift(walkSpeed);
        }
        int flag=Array.IndexOf(args,"-measure-quality");
        if(flag+1>=args.Length || !int.TryParse(args[flag+1],out int duration)) duration=12;
        duration=Mathf.Clamp(duration,5,120);
        // The first frame can include an entire cold shader compilation.
        // The weather and daylight transitions run on scaled simulation time.
        yield return null;
        float ready=Time.time+4,deadline=Time.realtimeSinceStartup+15;
        while(Time.time<ready && Time.realtimeSinceStartup<deadline)
        {
            yield return null;
            if(walk) MoveWalk(Vector2.zero,Time.deltaTime);
            Place();
        }
        if(rain && (Shader.GetGlobalVector("_SapporoWeather").y!=1 || Shader.GetGlobalVector("_SapporoTime").y!=1))
        {
            Debug.LogError($"[Measure] Weather {Shader.GetGlobalVector(ClimateId)} or sunset {Shader.GetGlobalVector("_SapporoTime")} did not settle");
            StopWalk();
            yield return null;
            Application.Quit(3);
            yield break;
        }
        double start=Time.realtimeSinceStartupAsDouble,previous=start;
        var timings=new System.Collections.Generic.List<double>(duration*120);
        var initial=(focus,yaw,pitch,radius);
        Debug.Log($"[Measure] start {Screen.width}x{Screen.height} {QualityNames[qualityIndex]} tour={tour} rain={rain} walk={walk} limit={Application.targetFrameRate} sync={QualitySettings.vSyncCount}");
        double now;
        do
        {
            yield return null;
            now=Time.realtimeSinceStartupAsDouble;
            timings.Add((now-previous)*1000);
            previous=now;
            if(walk)
            {
                float t=(float)(now-start)*Mathf.PI*2/duration;
                yaw=initial.yaw+22*Mathf.Sin(t);
                MoveWalk(Vector2.up,Mathf.Min(.09f,Time.deltaTime));
            }
            else if(tour)
            {
                float t=(float)(now-start)*Mathf.PI*2/duration;
                yaw=initial.yaw+32*Mathf.Sin(t);
                pitch=initial.pitch+7*Mathf.Sin(t*2);
                radius=initial.radius*(.72f+.28f*Mathf.Cos(t));
            }
            Place();
        } while(now-start<duration);
        timings.Sort();
        double P(float p)=>timings[Mathf.CeilToInt(p*timings.Count)-1];
        var output=details.LightPass?.Output;
        Debug.Log($"[Reconstruction] mode={reconstructionMode} TAA={reconstruction?.Temporal} FSR={reconstruction?.Upscaled}");
        Debug.Log($"[Measure] frames={timings.Count} s={now-start:F3} fps={timings.Count/(now-start):F2} p95={P(.95f):F2} p99={P(.99f):F2} sectors={details.ReducedCitySectors} rays={output?.width}x{output?.height}");
        if(walk)
        {
            StopWalk();
            yield return null;
        }
        Application.Quit();
    }

    IEnumerator CheckQuality()
    {
        int errors=0;
        void Expect(bool ok,string step)
        {
            if(ok) return;
            Debug.LogError("[QualityCheck] "+step);
            errors++;
        }
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Views/Quality"));
        Directory.CreateDirectory(folder);
        yield return new WaitForSecondsRealtime(.5f);
        var loaded=course;
        var eye=cam.transform.position;
        bool dxr=SapporoQuality.SupportsRays;
        var pass=details.LightPass;
        panel.Show();
        using(var frames=new CheckFrames(cam,true))
        {
            yield return null;
            panel.Click("Quality");
            foreach(int level in new[]{3,2,1,0})
            {
                yield return null;
                panel.Click("Preset"+level);
                for(int j=0;j<12;j++) { yield return null; frames.Draw(); }
                var active=details.LightPass;
                Expect(course==loaded && eye==cam.transform.position && details.ClimateActive &&
                    qualityIndex==level && details.AudienceMatches(true),"preserve scene "+level);
                Expect(level==3?details.ReducedCitySectors==0:details.ReducedCitySectors>0,"sectors "+level);
                if(dxr && level>0)
                {
                    int step=5-level;
                    Expect(active==pass && details.RayActive && active.Stride==step &&
                        active.Output.width==(Screen.width+step-1)/step &&
                        active.Output.height==(Screen.height+step-1)/step &&
                        CheckLightBuffer(active,"quality"+level),"DXR "+level);
                }
                else Expect(active==null && !details.RayActive,"raster "+level);
                Debug.Log($"[Quality] {QualityName(level)} reduced={details.ReducedCitySectors} rays={active?.Output?.width}x{active?.Output?.height}");
                var shot=frames.Capture();
                File.WriteAllBytes(Path.Combine(folder,QualityNames[level]+".png"),shot.EncodeToPNG());
                Destroy(shot);
            }
            foreach(string key in new[]{"Detail0-1","Detail1-3","Detail2-2","Preset0","Preset4","Stats"})
            {
                yield return null;
                panel.Click(key);
            }
            frames.Draw();
            Expect(qualityIndex==Custom && quality.City==1 && quality.Grass==3 && quality.Rays==2 &&
                   trace && statsVisible && details.RayActive==dxr,"custom restore");
            trace=false;
            Place();
            Expect(details.LightPass==null && EffectiveQuality.Rays==0 && customQuality.Rays==2,"F4 off");
            trace=true;
            Place();
            frames.Draw();
            Expect(EffectiveQuality.Packed==customQuality.Packed && details.RayActive==dxr,"F4 restore");
            yield return null;
            panel.Click("Back");
            pass=details.LightPass;
            int reduced=details.ReducedCitySectors;
            Turn(new Vector2(75,5),true);
            Place();
            Expect(details.ReducedCitySectors==reduced && details.LightPass==pass,"stationary turn");
            foreach(int view in new[]{8,2,0})
            {
                WeatherView(view);
                frames.Draw();
                Expect(details.LightPass==pass && details.ClimateActive && loaded==course,"travel "+view);
            }
            ToggleDetails();
            Expect(!details.ClimateActive && details.LightPass==null,"F8 off");
            ToggleDetails();
            frames.Draw();
            Expect(qualityIndex==Custom && details.ClimateActive && details.RayActive==dxr,"F8 restore");
            Expect(panel.Misses==0,"click targets");
        }
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"-quality-ui-shot")>=0)
        {
            panel.ToggleQuality();
            SelectQuality(2);
            yield return new WaitForSecondsRealtime(1.5f);
            yield return new WaitForEndOfFrame();
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,"Panel.png"),shot.EncodeToPNG());
            Destroy(shot);
        }
        Close();
        Debug.Log($"[QualityCheck] dxr={dxr} failed={errors}");
        Application.Quit(errors==0?0:3);
    }
}
