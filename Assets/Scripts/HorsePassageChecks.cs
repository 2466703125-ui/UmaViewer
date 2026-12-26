using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene {
    // -tokyo-check -horseway works with both original course IDs.
    // Route coordinates only give heading targets. No changes to the
    // transform, ground height or speed during a run.
    IEnumerator PassageChecks(string root,string tag,string[] args){
        bool tokyo=TokyoActive,photos=!args.Contains("-motion-only");
        string course=tokyo?"Tokyo":"Hanshin";
        string dir=Path.Combine(root,tag);Directory.CreateDirectory(dir);
        float Number(string v)=>float.Parse(v,CultureInfo.InvariantCulture);
        V P(float u,float n,float y=0)=>tokyo?HanshinDetail.FuchuLane(u,n,y):SapporoWalkSurface.HanshinCoord(u,n,y);
        var path=File.ReadLines(Path.Combine(root,course+"-route.csv")).Skip(1)
            .Select(s=>s.Split(',')).Select(a=>new V(Number(a[0]),Number(a[1]),Number(a[2]))).ToArray();
        int failures=0;
        void Check(bool ok,string info){
            if(!ok)failures++;
            Debug.Log("[Horseway] "+(ok?"OK ":"FAIL ")+info);
        }
        Check(HanshinNativeActive&&Screen.width==2560&&Screen.height==1440,course+" "+Screen.width+"x"+Screen.height+" "+SystemInfo.graphicsDeviceType);
        yield return null;
        if(CanUseLocalRunnerForProof())ToggleWalk();
        yield return null;
        if(!walking||walker==null||!walker.Animated||surface==null){
            Debug.LogError("[Horseway] no animated walker");Application.Quit(3);yield break;
        }
        var hud=FindObjectsOfType<Canvas>(true).Where(c=>c.enabled).ToArray();
        foreach(var x in hud)x.enabled=false;
        cam.fieldOfView=54;
        using(var frames=new CheckFrames(cam,true))
        using(var log=new StreamWriter(Path.Combine(dir,"travel.csv"))){
            void Shot(string name){
                if(!photos)return;
                Place();hanshinClimate.SyncCamera();if(tokyo)hanshin.TokyoImmediate(cam);
                frames.Draw();var photo=frames.Capture();
                File.WriteAllBytes(Path.Combine(dir,name+".png"),photo.EncodeToPNG());Destroy(photo);
            }
            bool Clear(out int mask){
                mask=0;
                if(!surface.ClearBody(feet))mask|=1;
                if(!surface.Snap(feet,out var g)||Mathf.Abs(feet.y-g.y)>.12f)mask|=2;
                if(!surface.WingHeadClear(walker.Model.HeadBone.transform.position))mask|=4;
                if(!surface.WingViewClear(focus,WalkRotation*V.back,radius))mask|=8;
                return mask==0;
            }
            log.WriteLine("run,frame,leg,x,y,z,step,mask,covered");
            for(int rev=0;rev<2;rev++){
                if(rev==1)Array.Reverse(path);
                string id=rev==0?"out":"back";
                if(!surface.Snap(path[0],out var start)||Mathf.Abs(path[0].y-start.y)>.28f){
                    Check(false,id+" spawn "+start.ToString("F3"));continue;
                }
                HanshinProofPose(start,(path[1]-path[0]).normalized);
                weather=rev==0?0:2;hanshinClimate.SetWeather(weather,true);
                yield return null;
                Shot(id+"-00");
                int count=0,bad=0,legs=0,photo=1;float meters=0,rise=0,next=tokyo?58:20;
                bool portal=false,overlook=false;
                for(int j=1;j<path.Length;j++){
                    var target=path[j];
                    var dirn=V.ProjectOnPlane(target-path[j-1],V.up).normalized;
                    float len=V.ProjectOnPlane(target-feet,V.up).magnitude;
                    int stale=0;
                    for(int k=0;k<Mathf.CeilToInt(len*69)+192;k++){
                        V aim=target-feet;
                        if(V.Dot(aim,dirn)<.045f)break;
                        float span=V.ProjectOnPlane(aim,V.up).magnitude;
                        if(pace.Jogging?span<4.35f:span>7f)pace.Shift(walkSpeed);
                        yaw=Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg;
                        V prev=feet;MoveWalk(Vector2.up,1f/60);
                        float travel=V.ProjectOnPlane(feet-prev,V.up).magnitude;
                        meters+=travel;rise=Mathf.Max(rise,Mathf.Abs(feet.y-prev.y));
                        if(!Clear(out var mask)){
                            if(++bad<=2)Debug.Log($"[Horseway] {id} frame {count} mask {mask} at {feet:F3} "+surface.TokyoContact(feet,dirn));
                        }
                        var h=walker.Model.HeadBone.transform.position;
                        log.WriteLine(FormattableString.Invariant($"{id},{count},{j},{feet.x:F4},{feet.y:F4},{feet.z:F4},{travel:F4},{mask},{hanshin.Architecture.Sheltered(h)}"));
                        if(rev==0&&!portal&&meters>(tokyo?73.6f:25.5f)){Shot("portal");portal=true;}
                        if(rev==0&&!overlook&&meters>(tokyo?249f:207f)){
                            var saved=(focus,yaw,pitch,radius);
                            V eye=tokyo?P(-110,319,9.65f):P(143,318,11.8f);
                            focus=tokyo?P(-135,310,1.35f):P(137,301,0);
                            V look=focus-eye;radius=look.magnitude;
                            yaw=Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg;
                            pitch=-Mathf.Asin(look.y/radius)*Mathf.Rad2Deg;
                            Shot("court");(focus,yaw,pitch,radius)=saved;Place();overlook=true;
                        }
                        if(meters>next){Shot(id+"-"+photo.ToString("00"));photo++;next+=rev==0?21:36;}
                        stale=travel<.0002f?stale+1:0;
                        if(++count%220==0)yield return null;
                        if(stale>35)break;
                    }
                    if(V.ProjectOnPlane(target-feet,V.up).magnitude>.34f){
                        Debug.Log($"[Horseway] {id} stop leg={j} feet={feet:F3} aim={target:F3} "+surface.TokyoContact(feet,dirn));
                        Shot(id+"-stuck");break;
                    }
                    legs++;
                }
                float gap=V.Distance(path.Last(),feet);
                Check(bad==0&&gap<.23f&&legs==path.Length-1&&rise<.185f,
                    $"{id} {legs}/{path.Length-1} legs, {meters:F2} m, frames={count}, bad={bad}, rise={rise:F4}, gap={gap:F3}");
                Shot(id+"-end");log.Flush();
            }
            int first=ActiveWalkSpots.Length-(tokyo?3:2);
            for(int k=first;k<ActiveWalkSpots.Length;k++){
                var s=ActiveWalkSpots[k];Travel(k);MoveWalk(Vector2.zero,0);
                yield return null;
                var head=walker.Model.HeadBone.transform.position;
                bool cover=hanshin.Architecture.Sheltered(head);
                Check(V.Distance(feet,s.point)<.25f&&Clear(out _)&&(s.en!="Horseway"||cover),
                      $"stop {s.en} {feet:F3} cover={cover}");
                Shot("spot-"+k);
                if(s.en=="Horseway"){
                    foreach(int w in new[]{0,1,2,3}){
                        weather=w;hanshinClimate.SetWeather(w,true);MoveWalk(Vector2.zero,0);
                        focus=walker.Model.HeadBone.transform.position-V.up*.09f;
                        yaw=heading+180;pitch=3;radius=1.64f;
                        Shot("indoor-"+w);
                    }
                }
            }
            weather=0;hanshinClimate.SetWeather(0,true);
            // Drive the actual capsule squarely into both handrails and
            // both retaining walls. Compare against the inner metal face.
            using(var file=new StreamWriter(Path.Combine(dir,"contact.csv"))){
                file.WriteLine("test,sign,advance,radius,skin,gapError,invalid");
                for(int i=0;i<(tokyo?4:3);i++)foreach(int side in new[]{-1,1}){
                    V anchor=tokyo?(i==0?P(-190,256,-5.27f):i==1?P(-190,289,-5.27f):i==2?P(-145,310.1f,-1.34f):P(-145,225.508f,-3.03f)):
                        (i==0?P(137,257,-4.19f):i==1?P(107,279,-4.19f):P(134,300.7f,-2.22f));
                    V d=(i>=2||!tokyo&&i==0?P(0,side):P(side,0)).normalized;
                    if(!surface.Snap(anchor,out var at)||Mathf.Abs(anchor.y-at.y)>.16f){Check(false,"contact spawn "+i);continue;}
                    HanshinProofPose(at,d);
                    int bad=0;
                    for(int k=0;k<165;k++){
                        MoveWalk(Vector2.up,1f/60);
                        if(!Clear(out _))bad++;
                    }
                    float range=V.Dot(feet-at,d);
                    float error=(i==3?1.805f:tokyo?2:2.2f)-(i==2?0:i==3?.1565f:.142f)-range-surface.TokyoRadius-surface.TokyoSkin;
                    file.WriteLine(FormattableString.Invariant($"{i},{side},{range:F4},{surface.TokyoRadius:F4},{surface.TokyoSkin:F4},{error:F4},{bad}"));
                    Check(Mathf.Abs(error)<.04f&&bad==0,$"wall {i}/{side} error={error:F4} bad={bad} "+surface.TokyoContact(feet,d));
                    yield return null;
                }
            }
        }
        foreach(var x in hud)if(x)x.enabled=true;
        Debug.Log("[Horseway] Finish "+course+" faults="+failures);Close();Application.Quit(failures==0?0:4);
    }
}
