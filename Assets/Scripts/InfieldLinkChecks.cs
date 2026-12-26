using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene {
    // -tokyo-check -links-check works with both original course IDs.
    // Route coordinates only give heading targets. No changes to the
    // transform, ground height or speed during a run.
    IEnumerator LinkChecks(string root,string tag,string[] args){
        bool tokyo=TokyoActive,photos=!args.Contains("-motion-only");
        string course=tokyo?"Tokyo":"Hanshin";
        string dir=Path.Combine(root,tag);Directory.CreateDirectory(dir);
        float Number(string v)=>float.Parse(v,CultureInfo.InvariantCulture);
        V P(float u,float n,float y=0)=>tokyo?HanshinDetail.FuchuLane(u,n,y):SapporoWalkSurface.HanshinCoord(u,n,y);
        var runs=File.ReadLines(Path.Combine(root,course+"-links.csv")).Skip(1)
            .Select(s=>s.Split(',')).GroupBy(a=>a[0]);
        int failures=0;
        void Check(bool ok,string info){
            if(!ok)failures++;
            Debug.Log("[InfieldQA] "+(ok?"OK ":"FAIL ")+info);
        }
        Check(HanshinNativeActive&&Screen.width==2560&&Screen.height==1440,course+" "+Screen.width+"x"+Screen.height+" "+SystemInfo.graphicsDeviceType);
        yield return null;
        if(CanUseLocalRunnerForProof())ToggleWalk();
        yield return null;
        if(!walking||walker==null||!walker.Animated||surface==null){
            Debug.LogError("[InfieldQA] no animated walker");Application.Quit(3);yield break;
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
            foreach(var run in runs){
              if(args.Contains("-spot-check"))continue;
              if(args.Any(t=>t.StartsWith("-leg="))&&!args.Contains("-leg="+run.Key))continue;
              var path=run.Select(a=>new V(Number(a[1]),Number(a[2]),Number(a[3]))).ToArray();
              for(int rev=0;rev<2;rev++){
                if(rev==1)Array.Reverse(path);
                string id=run.Key+(rev==0?"-out":"-back");
                if(!surface.Snap(path[0],out var start)||Mathf.Abs(path[0].y-start.y)>.28f){
                    Check(false,id+" spawn "+start.ToString("F3"));continue;
                }
                HanshinProofPose(start,(path[1]-path[0]).normalized);
                weather=rev==0?0:2;hanshinClimate.SetWeather(weather,true);
                yield return null;
                Shot(id+"-00");
                int count=0,bad=0,legs=0,photo=1;float meters=0,rise=0,next=run.Key.StartsWith("rose-")?3:13;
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
                            if(++bad<=2)Debug.Log($"[InfieldQA] {id} frame {count} mask {mask} at {feet:F3} "+surface.TokyoContact(feet,dirn));
                        }
                        var h=walker.Model.HeadBone.transform.position;
                        log.WriteLine(FormattableString.Invariant($"{id},{count},{j},{feet.x:F4},{feet.y:F4},{feet.z:F4},{travel:F4},{mask},{hanshin.Architecture.Sheltered(h)}"));
                        if(meters>next){
                            if(rev==0||photo<3)Shot(id+"-"+photo.ToString("00"));
                            photo++;next+=run.Key.StartsWith("rose-")?4:meters<45?18:76;
                        }
                        stale=travel<.0002f?stale+1:0;
                        if(++count%220==0)yield return null;
                        if(stale>35)break;
                    }
                    if(V.ProjectOnPlane(target-feet,V.up).magnitude>.34f){
                        Debug.Log($"[InfieldQA] {id} stop leg={j} feet={feet:F3} aim={target:F3} "+surface.TokyoContact(feet,dirn));
                        Shot(id+"-stuck");break;
                    }
                    legs++;
                }
                float gap=V.Distance(path.Last(),feet);
                Check(bad==0&&gap<.23f&&legs==path.Length-1&&rise<.185f,
                    $"{id} {legs}/{path.Length-1} legs, {meters:F2} m, frames={count}, bad={bad}, rise={rise:F4}, gap={gap:F3}");
                Shot(id+"-end");log.Flush();
            }
            }
            weather=0;hanshinClimate.SetWeather(weather,true);
            int first=ActiveWalkSpots.Length-(tokyo?11:8);
            for(int k=first;k<ActiveWalkSpots.Length-(tokyo?3:2);k++){
                var s=ActiveWalkSpots[k];Travel(k);MoveWalk(Vector2.zero,0);
                yield return null;
                Check(V.Distance(feet,s.point)<.25f&&Clear(out _),$"stop {s.en} {feet:F3} gap={V.Distance(feet,s.point):F3}");
                Shot("spot-"+k);
            }
            var probes=tokyo?
                new[]{(P(-206,38,-7.67f),true,2.78f),(P(-64,6,-7.71f),false,2.78f),
                      (P(-109,-41,-7.54f),true,2f),(P(-199.75f,169,-4.32f),true,2.08f),
                      (P(-181.92f,217,-5.39f),true,2.08f),(P(-36,51.905f,-2.8f),false,1.265f)}:
                new[]{(P(5.3f,135,-5.5f),true,2f),(P(322,160,-5.49f),true,2.92f),
                      (P(-270,-65,-8.91f),false,2.27f),(P(-230.2f,-57,-8.28f),true,2f),
                      (P(0,185.714f,-4.635f),false,1.75f)};
            using(var file=new StreamWriter(Path.Combine(dir,"contact.csv"))){
                file.WriteLine("test,sign,advance,radius,skin,gapError,invalid");
                for(int i=0;i<probes.Length;i++)foreach(int side in new[]{-1,1}){
                    var (anchor,alongN,width)=probes[i];
                    V d=(alongN?P(side,0):P(0,side)).normalized;
                    if(!surface.Snap(anchor,out var at)||Mathf.Abs(anchor.y-at.y)>.16f){Check(false,"contact spawn "+i);continue;}
                    HanshinProofPose(at,d);
                    int bad=0;
                    bool garden=tokyo&&i==5;
                    bool roof=hanshin.Architecture.Sheltered(walker.Model.HeadBone.transform.position);
                    for(int k=0;k<158;k++){
                        MoveWalk(Vector2.up,1f/60);
                        if(!Clear(out _))bad++;
                    }
                    float range=V.Dot(feet-at,d);
                    float error=width-(garden?.0325f:.1265f)-range-surface.TokyoRadius-surface.TokyoSkin;
                    file.WriteLine(FormattableString.Invariant($"{i},{side},{range:F4},{surface.TokyoRadius:F4},{surface.TokyoSkin:F4},{error:F4},{bad}"));
                    Check(Mathf.Abs(error)<.045f&&bad==0&&roof!=garden,$"wall {i}/{side} error={error:F4} bad={bad} cover={roof} "+surface.TokyoContact(feet,d));
                    yield return null;
                }
            }
            if(photos){
                void Look(string label,V eye,V point){
                    V look=point-eye;focus=point;radius=look.magnitude;
                    yaw=Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg;
                    pitch=-Mathf.Asin(look.y/radius)*Mathf.Rad2Deg;
                    Shot("view-"+label);
                }
                if(tokyo){
                    Look("rose",P(-24,67,4.45f),P(-29,51,-2.42f));
                    Look("steps",P(-17.66f,53.84f,-1.98f),P(-23.9f,48.2f,-1.945f));
                    Look("ramp",P(-44,56,-1.27f),P(-33.1f,51.9f,-2.15f));
                    Look("canopy",P(-115,61,-.14f),P(-145,56.8f,-.85f));
                    Look("landing",P(-40.28f,58.42f,-1.75f),P(-37.63f,51.69f,-2.178f));
                    Look("dirt",P(-237,154.2f,.99f),P(-211,154.5f,-1.91f));
                    Look("fork",P(-199.75f,162,-1.94f),P(-199.75f,154.7f,-1.82f));
                }else{
                    Look("public",P(279,80.9f,-.26f),P(302,85,-2.1f));
                    Look("stand",P(277,193.16f,1.43f),P(292,194.3f,-.23f));
                    Look("inner",P(-17,94.22f,-.63f),P(-3,94.5f,-2.235f));
                    Look("under",P(-273,-65,-7.315f),P(-248,-65,-7.55f));
                }
            }
        }
        foreach(var x in hud)if(x)x.enabled=true;
        Debug.Log("[InfieldQA] Finish "+course+" faults="+failures);Close();Application.Quit(failures==0?0:4);
    }
}
