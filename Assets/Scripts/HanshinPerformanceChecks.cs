using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene {
    // Real regular (non-batch) game frame loop: no synchronous RT reads,
    // no manual camera.Render and no forced capture clock.
    internal IEnumerator HanshinPerformanceChecks() {
        testing=true;
        var args=Environment.GetCommandLineArgs();
        if(Application.isBatchMode){Debug.LogError("[VenuePerf] needs actual rendered window");Application.Quit(3);yield break;}
        if(!CanUseLocalRunnerForProof()){Debug.LogError("[VenuePerf] local-only character needed");Application.Quit(3);yield break;}
        bool legacy=args.Contains("-shadow-legacy-perf"),previous=args.Contains("-hanshin-seams-baseline"),habit=args.Contains("-venue-perf-user");
        int oldAA=QualitySettings.antiAliasing,oldSync=QualitySettings.vSyncCount,oldRate=Application.targetFrameRate;
        var asset=UniversalRenderPipeline.asset;int oldSamples=asset.msaaSampleCount;
        bool oldCamera=cam.allowMSAA;var results=new List<string>();
        string prefix=previous?"previous-geometry":legacy?"legacy":"current";
        string folder=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","RealtimePerf");
        Directory.CreateDirectory(folder);
        int renderCount=0;
        void Rendered(ScriptableRenderContext ctx,Camera c){if(c==cam)renderCount++;}
        RenderPipelineManager.endCameraRendering+=Rendered;
        var sorted=Courses.Keys.OrderBy(x=>x).ToArray();
        int failure=0;
        try{
            if(selected!="10009"){panel.Click("Tracks");yield return null;int f=Array.IndexOf(sorted,selected)/8,t=Array.IndexOf(sorted,"10009")/8;
                while(f!=t){panel.Click(f<t?"Next":"Prev");f+=f<t?1:-1;yield return null;}
                panel.Click("Option"+Array.IndexOf(sorted,"10009"));yield return null;}
            if(!HanshinNativeActive){Debug.LogError("[VenuePerf] native selection failed");Application.Quit(3);yield break;}
            if(!walking)ToggleWalk();if(!walking||walker==null||!walker.Animated){Debug.LogError("[VenuePerf] runner unavailable");Application.Quit(3);yield break;}
            QualitySettings.vSyncCount=habit?oldSync:0;Application.targetFrameRate=habit?oldRate:-1;
            hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);hanshinClimate.SetQuality(2);hanshinClimate.SetAA(0);
            hanshinClimate.ProofShadowMode(legacy||previous,false);hanshinClimate.ShowWalkerShadow(true);
            float duration=args.Contains("-venue-perf-long")?8f:habit?4.5f:5f;
            Debug.Log($"[VenuePerf] mode={prefix} display={Screen.width}x{Screen.height} gfx={SystemInfo.graphicsDeviceType} originalNativeAA={oldAA} originalURPMSAA={oldSamples} target={Application.targetFrameRate} vsync={QualitySettings.vSyncCount} realGameLoop=true captureRate={Time.captureFramerate} frameTiming={FrameTimingManager.IsFeatureEnabled()}");
            using(var writer=new StreamWriter(Path.Combine(folder,prefix+"-"+Screen.width+"x"+Screen.height+".csv"))){
                writer.WriteLine("mode,scene,samples,ms,cpuFrameMs,gpuFrameMs,activeTris,activeCells,renderCount");
                foreach(int samples in habit?new[]{oldSamples,8,2}.Distinct():new[]{8,2}){
                    asset.msaaSampleCount=samples;QualitySettings.antiAliasing=samples;cam.allowMSAA=true;
                    foreach(string label in habit?(samples==oldSamples?new[]{"upper-concourse","upper-pan","upper-walk","turf-follow","turf-orbit","gallery","approach","food-walk","sixth-room","east-foyer","west-foyer","east-walk","west-walk","front-field","front-walk","front-podium","front-chute","vision-display","vision-court","vision-bend","brush-bank","brush-cane","brush-fork","dirt-follow","brush-grove"}:new[]{"upper-pan","turf-follow"}):new[]{"upper-concourse","paddock","turf-follow","turf-orbit"}){
                        Travel(0);
                        V C(float u,float n,float y=0)=>SapporoWalkSurface.HanshinCoord(u,n,y);
                        V origin=feet,bearing=Quaternion.Euler(0,heading,0)*V.forward;
                        if(label.StartsWith("upper")){
                            if(habit){
                                // Existing measured public-ledge top. Camera
                                // starts next to actual raised gallery/rails.
                                if(surface.Snap(C(157.75f,241.30f,2.75f),out var actual))origin=actual;
                                else origin=C(169,249,0);
                                bearing=(C(165,241.30f)-C(157.75f,241.30f)).normalized;
                            }else{
                                if(surface.Snap(C(106,237,11.1f),out var actual))origin=actual;else origin=C(169,249,0);
                                bearing=(C(150,234)-C(106,234)).normalized;
                            }
                        }
                        if(label=="gallery"||label=="approach"){
                            Travel(label=="gallery"?6:5);origin=feet;
                            bearing=V.ProjectOnPlane((label=="gallery"?C(204,304):C(161,340))-origin,V.up).normalized;
                        }
                        if(label=="food-walk"||label=="sixth-room"){
                            bool food=label=="food-walk";
                            V start=food?C(207,240.74f,9.26f):C(143.03f,244,25.85f);
                            if(surface.Snap(start,out V snapped))origin=snapped;
                            else{failure++;Debug.LogError("[VenuePerf] missing floor "+label);}
                            bearing=food?-C(1,0):C(0,1);
                        }
                        if(label=="east-foyer"||label=="west-foyer"||label=="east-walk"||label=="west-walk"){
                            bool west=label.StartsWith("west");
                            bool run=label.EndsWith("walk");
                            var initial=run?(west?C(269,240.74f,9.26f):C(83,240.74f,5.55f)):
                                (west?C(307.32f,242.32f,14.79f):C(71.06f,242.32f,5.55f));
                            if(!surface.Snap(initial,out origin))throw new InvalidOperationException("Unreachable wing station");
                            bearing=run?(west?C(1,0):-C(1,0)):C(0,1);
                        }
                        bool apron=label.StartsWith("front-");
                        if(apron){
                            var initial=label=="front-field"?C(208,163):label=="front-walk"?C(132,206):label=="front-podium"?C(258,193):C(168.91f,204);
                            if(!surface.Snap(initial,out origin))throw new InvalidOperationException("Unreachable front station "+label);
                            bearing=label=="front-field"?C(-.86f,1).normalized:label=="front-walk"?C(1,0):C(0,1);
                        }
                        if(label.StartsWith("vision-")){
                            int slot=label=="vision-display"?18:label=="vision-court"?19:20;
                            Travel(slot);
                            if(walkSpot!=slot)throw new InvalidOperationException("Cannot reach "+label);
                            origin=feet;bearing=Quaternion.Euler(0,heading,0)*V.forward;apron=true;
                        }
                        if(label=="brush-bank"||label=="brush-cane"||label=="brush-fork"){
                            int slot=label=="brush-bank"?21:label=="brush-cane"?22:23;
                            Travel(slot);
                            if(walkSpot!=slot)throw new InvalidOperationException("Cannot reach "+label);
                            origin=feet;bearing=Quaternion.Euler(0,heading,0)*V.forward;apron=true;
                        }
                        if(label=="brush-grove"||label=="dirt-follow"){
                            bool dirt=label=="dirt-follow";
                            if(!surface.Snap(dirt?C(144,140,-.67f):C(270,-13),out origin))throw new InvalidOperationException("Cannot place "+label);
                            bearing=(dirt?C(1,.011f):C(-.4f,1)).normalized;apron=true;
                        }
                        if(label=="paddock"){
                            if(surface.Snap(C(212,316,0),out var actual))origin=actual;
                            bearing=(C(260,311)-C(212,316)).normalized;
                        }
                        HanshinProofPose(origin,bearing);walkRadius=radius=3.5f;walkFov=40;cam.fieldOfView=40;pitch=apron?6:23;
                        bool moving=label=="dirt-follow"||label=="front-chute"||label=="front-walk"||label=="east-walk"||label=="west-walk"||label=="food-walk"||label=="turf-follow"||label=="upper-walk";
                        if(moving&&!pace.Jogging)pace.Shift(0);
                        // Allow asset loads, first GPU frame and local geometry to settle.
                        float begin=Time.realtimeSinceStartup;
                        while(Time.realtimeSinceStartup-begin<(habit?1.5f:2.0f)){MoveWalk(Vector2.zero,Time.unscaledDeltaTime);Place();yield return null;}
                        if(habit && samples==oldSamples){
                            yield return new WaitForEndOfFrame();
                            var still=ScreenCapture.CaptureScreenshotAsTexture();
                            File.WriteAllBytes(Path.Combine(folder,prefix+"-"+label+"-user.png"),still.EncodeToPNG());Destroy(still);
                            // Keep synchronous readback time out of the gameplay sample.
                            float ready=Time.realtimeSinceStartup+.5f;
                            do{Place();yield return null;}while(Time.realtimeSinceStartup<ready);
                        }
                        var nature=hanshin.Nature;
                        long createBefore=nature?.CreatedChunks??0,reuseBefore=nature?.ReusedChunks??0,recycledBefore=nature?.RecycledChunks??0;
                        float cpuBefore=nature?.UpdateCpuMs??0;
                        float t0=Time.realtimeSinceStartup;int renderedBefore=renderCount;var ms=new List<double>();var cpu=new List<double>();var gpu=new List<double>();var all=new List<string>();int maxTris=0,maxCells=0;
                        if(moving&&!pace.Jogging)pace.Shift(0);
                        var timings=new FrameTiming[1];
                        while(Time.realtimeSinceStartup-t0<duration){
                            float t=Time.realtimeSinceStartup-t0,dt=Mathf.Clamp(Time.unscaledDeltaTime,.001f,.1f);
                            MoveWalk(moving?Vector2.up:Vector2.zero,dt);
                            if(label=="turf-orbit")yaw=heading+t*34;
                            if(label=="upper-pan")yaw=heading+Mathf.Sin(t*1.5f)*45;
                            pitch=apron?6:23;walkRadius=radius=3.5f;Place();
                            FrameTimingManager.CaptureFrameTimings();
                            yield return null;
                            double ft=Time.unscaledDeltaTime*1000d;
                            double ct=0,gt=0;if(FrameTimingManager.GetLatestTimings(1,timings)>0){ct=timings[0].cpuFrameTime;gt=timings[0].gpuFrameTime;}
                            if(ft<=0)continue;
                            int tris=hanshin.Nature?.ActiveTriangles??0,cells=hanshin.Nature?.ActiveCells??0;
                            maxTris=Math.Max(maxTris,tris);maxCells=Math.Max(maxCells,cells);ms.Add(ft);if(ct>0)cpu.Add(ct);if(gt>0)gpu.Add(gt);
                            all.Add(FormattableString.Invariant($"{prefix},{label},{samples},{ft:F4},{ct:F4},{gt:F4},{tris},{cells},{renderCount}"));
                        }
                        foreach(var line in all)writer.WriteLine(line);writer.Flush();
                        if(ms.Count<20||renderCount-renderedBefore<ms.Count-4){failure++;Debug.LogError($"[VenuePerf] Actual rendered frames missing {label} n={ms.Count} rendered={renderCount-renderedBefore}");}
                        ms.Sort();cpu.Sort();gpu.Sort();
                        double P(List<double> x,double q)=>x.Count==0?0:x[Mathf.Clamp(Mathf.CeilToInt((float)(q*x.Count))-1,0,x.Count-1)];
                        double fps=ms.Count==0?0:1000/ms.Average(),one=ms.Count==0?0:1000/ms.Skip(Math.Max(0,ms.Count-Math.Max(1,ms.Count/100))).Average();
                        Debug.Log($"[VenuePerf] {prefix} {label} MSAA={samples} n={ms.Count} rendered={renderCount-renderedBefore} avgFPS={fps:F2} 1percentLow={one:F2} P95ms={P(ms,.95):F3} P99ms={P(ms,.99):F3} cpu50={P(cpu,.5):F3} gpu50={P(gpu,.5):F3} cpuSamples={cpu.Count} gpuSamples={gpu.Count} maxTris={maxTris} maxCells={maxCells} allocatedMiB={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576.0:F1} feet={feet:F2} builds={(nature?.CreatedChunks??0)-createBefore} reused={(nature?.ReusedChunks??0)-reuseBefore} evicted={(nature?.RecycledChunks??0)-recycledBefore} natureCpuMs={(nature?.UpdateCpuMs??0)-cpuBefore:F3} peakUpdateMs={(nature?.PeakUpdateTicks??0)*1000.0/System.Diagnostics.Stopwatch.Frequency:F3} cacheMiB={nature?.CachedBufferMib??0:F1}");
                    }
                }
            }
        }finally{
            RenderPipelineManager.endCameraRendering-=Rendered;asset.msaaSampleCount=oldSamples;QualitySettings.antiAliasing=oldAA;QualitySettings.vSyncCount=oldSync;Application.targetFrameRate=oldRate;cam.allowMSAA=oldCamera;
        }
        Debug.Log("[VenuePerf] failures="+failure);Close();yield return null;Application.Quit(failure==0?0:3);
    }
}
