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
    // Opt-in, real camera/moving character shadow diagnostics. No music,
    // generated actor, or replacement scene. Compare the same rendered pose.
    internal IEnumerator HanshinShadowChecks() {
        testing=true;
        var args=Environment.GetCommandLineArgs();
        bool quick=args.Contains("-shadow-quick"),dxr=args.Contains("-shadow-dxr");
        string dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","Shadow",SystemInfo.graphicsDeviceType.ToString()+(dxr?"-dxr":""));
        Directory.CreateDirectory(dir);
        int fail=0;
        void Expect(bool ok,string txt){if(!ok)fail++;Debug.Log($"[ShadowCheck] {(ok?"PASS":"FAIL")} {txt}");}
        if(!CanUseLocalRunnerForProof()){Expect(false,"local-only config required");Application.Quit(3);yield break;}
        var canvases=FindObjectsOfType<Canvas>(true).Where(c=>c.enabled).ToArray();foreach(var c in canvases)c.enabled=false;
        var asset=UniversalRenderPipeline.asset;int oldMSAA=asset.msaaSampleCount;
        int oldAA=QualitySettings.antiAliasing;bool oldCamAA=cam.allowMSAA;
        int framesSeen=0,missing=0,legacyMissing=0,baselineMaskEmpty=0;
        var sorted=Courses.Keys.OrderBy(x=>x).ToArray();
        try {
            using(var csv=new StreamWriter(Path.Combine(dir,"samples.csv"))) {
            csv.WriteLine("track,case,frame,feetX,feetY,feetZ,kmh,maskPixels,legacyDark,legacyEnergy,fixedDark,fixedEnergy,biasDark,biasEnergy,brightPixels");
            foreach(var id in dxr?new[]{"10009"}:new[]{"10009","10001"}){
                if(selected!=id){
                    panel.Click("Tracks");yield return null;int f=Array.IndexOf(sorted,selected)/8,t=Array.IndexOf(sorted,id)/8;
                    while(f!=t){panel.Click(f<t?"Next":"Prev");f+=f<t?1:-1;yield return null;}
                    panel.Click("Option"+Array.IndexOf(sorted,id));yield return null;
                }
                bool hanshinTrack=id=="10009";
                Expect(selected==id&&ExplorationPreview,"existing selector "+id);
                if(!ExplorationPreview)continue;
                if(!walking)ToggleWalk();if(!walking||walker==null||!walker.Animated){Expect(false,"actual animated role");continue;}
                if(hanshinTrack){hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);hanshinClimate.SetQuality(2);hanshinClimate.SetAA(0);if(dxr)hanshinClimate.SetRays(true);}
                var role=walker.Model.transform;
                var mask=walker.ShadowMask;
                if(!mask){Expect(false,"skinned mask texture");continue;}
                Color32[] Shot(CheckFrames f,string save=null){
                    f.Draw();var im=f.Capture();var p=im.GetPixels32();
                    if(save!=null)File.WriteAllBytes(Path.Combine(dir,save+".png"),im.EncodeToPNG());
                    Destroy(im);return p;
                }
                int MaskPixels(){
                    var current=RenderTexture.active;var m=new Texture2D(mask.width,mask.height,TextureFormat.RGBA32,false,true);
                    try{RenderTexture.active=mask;m.ReadPixels(new Rect(0,0,mask.width,mask.height),0,0,false);int n=0;foreach(var px in m.GetPixels32())if(px.r>64)n++;return n;}
                    finally{RenderTexture.active=current;Destroy(m);}
                }
                (int dark,double energy,int bright) Compare(Color32[] a,Color32[] b){
                    int dark=0,bright=0;double sum=0;
                    for(int i=0;i<a.Length;i++){
                        float d=(a[i].r-b[i].r)*.22f+(a[i].g-b[i].g)*.70f+(a[i].b-b[i].b)*.08f;
                        if(d>10){dark++;sum+=d;}else if(d < -10)bright++;
                    }
                    return(dark,sum,bright);
                }
                void On(bool on,bool old=false,bool biasOnly=false) {
                    if(hanshinTrack){hanshinClimate.ProofShadowMode(old,biasOnly);hanshinClimate.ShowWalkerShadow(on);}
                    else walker.ProofShadowEnabled(on);
                }
                string[] cases=hanshinTrack?(quick?new[]{"turf-motion8","turf-orbit8","paving-static8"}:new[]{"turf-motion8","turf-orbit8","turf-fixed8","turf-idle8","dirt-motion8","paving-static8","turf-motion2","turf-motion1","turf-rain","turf-snow","turf-taa"}):new[]{"turf-motion8","turf-orbit8","turf-idle8"};
                if(dxr)cases=new[]{"turf-motion8","turf-rain","turf-taa"};
                foreach(var label in cases){
                    bool dirt=label.StartsWith("dirt"),pave=label.StartsWith("paving"),orbit=label.Contains("orbit"),fixedCam=label.Contains("fixed"),stationary=orbit||label.Contains("idle")||pave;
                    int samples=label.EndsWith("2")?2:label.EndsWith("1")||label.EndsWith("taa")?1:8;
                    int fps=label.EndsWith("2")?60:label.EndsWith("1")?144:30;
                    asset.msaaSampleCount=samples;QualitySettings.antiAliasing=samples==1?0:samples;cam.allowMSAA=samples>1;
                    if(hanshinTrack){hanshinClimate.SetWeather(label.EndsWith("rain")?2:label.EndsWith("snow")?3:0,true);hanshinClimate.SetTime(1,true);hanshinClimate.SetAA(label.EndsWith("taa")?1:0);}
                    Travel(dirt?1:pave?3:0);
                    var start=feet;var bearing=Quaternion.Euler(0,heading,0)*V.forward;
                    HanshinProofPose(start,bearing);walkRadius=radius=3.2f;walkFov=40;cam.fieldOfView=40;pitch=29;
                    if(!stationary){if(!pace.Jogging)pace.Shift(0);for(int j=0;j<fps/2;j++)MoveWalk(Vector2.up,1f/fps);}
                    var fixedEye=cam.transform.position;var fixedLook=cam.transform.rotation;
                    int n=quick?90:label.EndsWith("taa")?40:90;
                    int localLegacy=0,localMissing=0,badMask=0;double min=double.MaxValue,max=0;int preFrames=0;
                    using(var f=new CheckFrames(cam,true,samples)){
                        for(int i=0;i<n;i++){
                            if(stationary){MoveWalk(Vector2.zero,1f/fps);if(orbit)yaw=heading+i*2.8f;}
                            else{UpdateWalkLook(false,Vector2.up,1f/fps);MoveWalk(Vector2.up,1f/fps);}
                            pitch=29;walkRadius=radius=3.2f;Place();
                            if(fixedCam){cam.transform.position=fixedEye;cam.transform.rotation=fixedLook;}
                            if(hanshinTrack){hanshinClimate.SyncCamera();if(i==0)hanshin.Nature?.UpdateForCamera(cam,true);}
                            // Each off/on pair is same pose and time. Avoid TAA
                            // history contamination by warming each state separately.
                            bool temporal=label.EndsWith("taa");
                            On(false);if(temporal)for(int j=0;j<8;j++)f.Draw();
                            var off=Shot(f,i==0?label+"-off":null);
                            (int dark,double energy,int bright) legacy=(0,0,0),bias=legacy;
                            int mp=0;
                            if(hanshinTrack&&!temporal){On(true,true);var old=Shot(f);legacy=Compare(off,old);mp=MaskPixels();
                                On(true,false,true);bias=Compare(off,Shot(f));
                                On(true);var good=Shot(f);var scored=Compare(off,good);
                                // Save the first genuine missing legacy frame and its paired on/off images.
                                if(legacy.dark<100&&scored.dark>350&&localLegacy==0){
                                    On(true,true);Shot(f,label+"-legacy-drop");On(true,false,true);Shot(f,label+"-bias-only");On(true);Shot(f,label+"-fixed-same-pose");On(false);Shot(f,label+"-same-pose-off");On(true);
                                }
                                if(i==0){On(true,true);Shot(f,label+"-legacy-0");On(true);Shot(f,label+"-fixed-0");}
                                csv.WriteLine(FormattableString.Invariant($"{id},{label},{i},{feet.x:F3},{feet.y:F3},{feet.z:F3},{walkSpeed*3.6f:F3},{mp},{legacy.dark},{legacy.energy:F0},{scored.dark},{scored.energy:F0},{bias.dark},{bias.energy:F0},{scored.bright}"));
                                if(scored.dark>200 && legacy.dark < scored.dark*.15f)localLegacy++;
                                if(mp<100)badMask++;
                                // A fixed camera actor walks away and exits the ROI;
                                // count only if the projected silhouette remains visible.
                                if(!fixedCam&&i>4&&mp>100){preFrames++; if(scored.dark<80)localMissing++;min=Math.Min(min,scored.energy);max=Math.Max(max,scored.energy);}
                            }else{
                                On(true);if(temporal)for(int j=0;j<16;j++)f.Draw();var scored=Compare(off,Shot(f,i==0?label+"-visible":null));mp=MaskPixels();
                                csv.WriteLine(FormattableString.Invariant($"{id},{label},{i},{feet.x:F3},{feet.y:F3},{feet.z:F3},{walkSpeed*3.6f:F3},{mp},0,0,{scored.dark},{scored.energy:F0},0,0,{scored.bright}"));
                                if(mp<100)badMask++;
                                if(i>4&&mp>100){preFrames++;if(scored.dark<80)localMissing++;min=Math.Min(min,scored.energy);max=Math.Max(max,scored.energy);}
                            }
                            framesSeen++;
                            if(i%12==11){csv.Flush();yield return null;}
                        }
                    }
                    On(true);if(!stationary)for(int j=0;j<fps;j++)MoveWalk(Vector2.zero,1f/fps);
                    legacyMissing+=localLegacy;missing+=localMissing;baselineMaskEmpty+=badMask;
                    Debug.Log($"[ShadowCheck] {id} {label} msaa={samples} movementFps={fps} frames={n} maskEmpty={badMask} legacyDrops={localLegacy} fixedDrops={localMissing} eligible={preFrames} energy={min:F0}..{max:F0}");
                    Expect(badMask==0,$"nonempty animated caster {id} {label}");
                    if(!fixedCam&&!label.EndsWith("taa"))Expect(localMissing==0&&preFrames>=n-7,$"continuous rendered shadow {id} {label}");
                    if(hanshinTrack&&label.EndsWith("taa"))Expect(hanshinClimate.Temporal,$"TAA enabled for receiver test");
                    if(dxr)Expect(hanshinClimate.RayActive,"real DXR active during caster proof");
                    csv.Flush();
                }
                On(true);StopWalk();
            }
            }
        }finally{
            if(walker!=null){walker.ProofShadowEnabled(true);if(HanshinNativeActive){hanshinClimate.ProofShadowMode(false,false);hanshinClimate.ShowWalkerShadow(true);}}
            asset.msaaSampleCount=oldMSAA;QualitySettings.antiAliasing=oldAA;cam.allowMSAA=oldCamAA;
            foreach(var c in canvases)if(c)c.enabled=true;
        }
        Debug.Log($"[ShadowCheck] total={framesSeen} legacyDrops={legacyMissing} fixedDrops={missing} maskEmpty={baselineMaskEmpty} failures={fail}");
        Close();yield return null;Application.Quit(fail==0?0:3);
    }
}
