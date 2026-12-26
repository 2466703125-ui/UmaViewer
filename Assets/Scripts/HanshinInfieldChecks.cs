using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

// Invoked only by the explicit -hanshin-vision-check CLI with a surveyed
// circuit file. No course-specific steering or test code runs in free play.
public sealed partial class CourseScene {
    bool CheckNativeStems(string dir,List<(string name,V p,V d,float lo,float hi)> cases){
        var trees=hanshin.Nature.InfieldStems;
        using(var surf=new SapporoWalkSurface(hanshin,gateObject,startObject))
        using(var f=new StreamWriter(Path.Combine(dir,"timber.csv"))){
            f.WriteLine("tree,x,y,z,side,snap,contact,clear,offset,ok,solid,alternate");
            int passed=0,stops=0;
            for(int j=0;j<trees.Count;j++){
                V t=hanshin.Nature.transform.TransformPoint(trees[j]);
                int hits=0,closed=0;
                for(int side=0;side<4;side++){
                    V d=Quaternion.Euler(0,side*90,0)*V.right;
                    bool snap=surf.Snap(t-d*1.14f,out V p);
                    string solid=snap?surf.RailFirstSolid(p,d).Split(new[]{" point="},StringSplitOptions.None)[0]
                                     :surf.RailStartOccupant(t-d*1.14f);
                    // If a start is inside an actual hedge, keep its occupied
                    // reading and test the opposite approach. No phantom hits.
                    bool alternate=false;
                    if(!snap&&solid=="Hanshin building shell"){
                        // At the exercise-yard hedge (base04) the two rear
                        // starts would be inside the hedge itself. Keep the
                        // negative controls and approach obliquely on the
                        // open side instead. Require an actual trunk hit.
                        V oblique=Quaternion.Euler(0,side==0?120:150,0)*V.right;
                        if(surf.Snap(t-oblique*1.14f,out V entry)&&surf.RailFirstSolid(entry,oblique).StartsWith(
                            "Hanshin infield trunks ",StringComparison.Ordinal)){
                            V last=surf.Move(entry,oblique*1.7f,out bool hit);
                            float gap=V.Dot(t-last,oblique);
                            alternate=hit&&gap>.26f&&gap<.77f&&surf.ClearBody(last);
                        }
                        if(alternate)closed++;
                    }
                    bool contact=false;
                    V end=snap?surf.Move(p,d*1.7f,out contact):t;
                    float offset=V.Dot(t-end,d);
                    bool clear=snap&&surf.ClearBody(end);
                    bool ok=solid=="Hanshin infield trunks"&&contact&&clear&&offset>.26f&&offset<.77f;
                    if(ok&&hits++==0)cases.Add(("timber-"+j,p,d,.34f,.902f));
                    if(ok)stops++;
                    f.WriteLine(FormattableString.Invariant($"{j},{t.x},{t.y},{t.z},{side},{snap},{contact},{clear},{offset:F4},{ok},{solid},{alternate}"));
                }
                if(hits>=2&&hits+closed==4)passed++;
            }
            Debug.Log($"[Infield] native trunks verified={passed}/{trees.Count} sides={stops}/{trees.Count*4}");
            return trees.Count>0&&passed==trees.Count;
        }
    }
    static void InfieldRouteSamples(Dictionary<string,V[]> samples,Dictionary<string,V[]> paths,
        List<(string name,V p,V d,float lo,float hi)> blocks,Action<string,V,V,float> eye){
        for(int j=1;j<=9;j++){
            var f=samples["obstacle"+j];
            V p=f[0],dir=f[1],side=V.Cross(dir,V.up);
            float depth=j==2?1:f[2].y;
            // Test the entrance and landing face at the centre and near each wing.
            foreach(int sign in new[]{1,-1})foreach(int t in new[]{-7,0,7}){
                V a=p+side*t-dir*(sign*(depth*.5f+2.66f));
                blocks.Add(($"brush-{j}-{sign}-{t}",a,dir*sign,2.26f,2.58f));
            }
            paths.Add($"runup-{j}",new[]{p-dir*16,p-dir*4.4f,p-dir*4.4f+side*5.35f,p-dir*4.4f-side*5.35f});
            eye($"jump-{j:00}",p-dir*9.7f+side*6.8f+V.up*2.34f,p+V.up*.72f,54);
        }
        var water=samples["obstacle2"];
        V q=water[0],d=water[1],v=V.Cross(d,V.up);
        eye("pool",q+d*5.63f+v*6.7f+V.up*1.43f,q+d*.71f+v*3.18f+V.up*.31f,53);
        paths.Add("water-lip",new[]{q+5.9f*d+v*5.5f,q+d*1.46f+v*5.5f,q+d*1.46f-v*5.5f,q+d*5.9f-v*5.5f});
        var fork=samples["obstacle9"];
        q=fork[0];d=fork[1];v=V.Cross(d,V.up);
        paths.Add("bypass",new[]{q+14*v+24*d,q+14*v,q+14*v-21*d});
        eye("fork",q+d*30+v*11+V.up*21,q+v*8,51);
        var bamboo=samples["obstacle6"];
        q=bamboo[0];d=bamboo[1];v=V.Cross(d,V.up);
        eye("lashing",q-d*2.83f+v*4.51f+V.up*1.64f,q+V.up*.755f+v*2.06f,42);
        eye("diagonal",q+d*67+V.up*70,q-d*61,53);
        V C(float u,float n,float h=0)=>SapporoWalkSurface.HanshinCoord(u,n,h);
        eye("meadow",C(270,-13,.73f),C(267,-5,.04f),59);
        eye("timber",new V(-86.51f,1.12f,90.53f),new V(-89.46f,.75f,85.48f),58);
        eye("woodland",C(273,2,2),C(259,24,3),54);
        eye("orchard",C(181,96,63),C(259,24,1),52);
        eye("north",C(-362,-117,42),C(-215,-36,0),55);
        // Keep an open walking route alongside the exercise track and service lane.
        paths.Add("woodland",new[]{C(282,-11),C(274,-12),C(251,-22),C(219,-26)});
        paths.Add("central",new[]{C(112,70,-.7f),C(70,70,-.7f),C(28,70,-.7f)});
        foreach(string key in new[]{"inner","outer","dirt"}){
            var line=samples[key];
            int i=key=="inner"?538:key=="outer"?655:89;
            q=line[i]; d=(line[i+3]-q).normalized; v=V.Cross(d,V.up);
            eye(key+"-bend",q+V.up*1.32f,line[i+18]+v*4.9f+V.up*1.06f,60);
            eye(key+"-macro",q+V.up*.53f+v*.17f,q+d*1.2f+v*.27f,53);
            eye(key+"-plan",q+V.up*84+v*24-d*55,line[i+27]+v*7,56);
        }
    }

    // Two extra lateral lines per circuit. Tight chord spacing protects the
    // inside of a turn. Run both directions using the production solver.
    bool CheckParallelLanes(string dir,Dictionary<string,V[]> samples){
        using(var file=new StreamWriter(Path.Combine(dir,"lanes.csv")))
        using(var surf=new SapporoWalkSurface(hanshin,gateObject,startObject)){
            file.WriteLine("route,scale,stride,ok,snap,leg,travel,x,y,z,overlaps,unsupported,maxRise,firstBlock");
            int count=0;
            foreach(string key in new[]{"inner","outer","dirt"}){
                var line=samples[key];int n=line.Length;
                foreach(int offset in new[]{-2,12}){
                    var lane=new List<V>();
                    for(int j=0;j<n;j+=2){
                        V right=V.Cross(line[(j+1)%n]-line[(j+n-1)%n],V.up).normalized;
                        V p=line[j]+offset*right;
                        if(!surf.Snap(p,out V at)||Mathf.Abs(at.y-p.y)>.6f){
                            Debug.LogError($"[Infield] no lateral support {key} {j}/{offset} {p:F2}");return false;
                        }
                        lane.Add(at);
                    }
                    lane.Add(lane[0]);
                    foreach(bool back in new[]{false,true}){
                        if(back)lane.Reverse();
                        if(surf.FieldRoute(file,key+"-"+offset+(back?"-back":"-out"),lane.ToArray(),.286f,1.13f))count++;
                    }
                }
            }
            return count==12;
        }
    }
    IEnumerator SteepleTrials(string dir,Dictionary<string,V[]> samples,Action<bool,string> check,Action<string> shot){
        using(var file=new StreamWriter(Path.Combine(dir,"jumps.csv")))
        using(var trace=new StreamWriter(Path.Combine(dir,"flight.csv"))){
            file.WriteLine("id,sign,start,press,takeoff,speed,peak,landing,end,bodyHits,headHits,cuts,ok");
            trace.WriteLine("id,sign,frame,progress,lateral,speed,airborne,sole,air,body,head,view,flight");
            for(int j=1;j<=9;j++){
                var f=samples["obstacle"+j];
                V p=f[0];
                foreach(int sign in j==4||j==7||j==8?new[]{1,-1}:new[]{1}){
                    V dirn=f[1]*sign,side=V.Cross(dirn,V.up);
                    if(!surface.Snap(p-dirn*25,out V start)){check(false,"jump start "+j);continue;}
                    HanshinProofPose(start,dirn);pace.ToggleMode(0);
                    bool tried=false,pressed=false,landed=false,seen=false,air=false;
                    int body=0,head=0,cuts=0;
                    float at=-99,off=-99,landing=-99,peak=0,speed=0;
                    float Pos()=>V.Dot(feet-p,dirn);
                    for(int k=0;k<360&&Pos()<9;k++){
                        if(!tried && Pos()>=-(.393f+.149f)*walkSpeed+(j==2?.41f:0f)){
                            at=Pos();tried=true;pressed=TryWalkJump(Vector2.up);
                        }
                        MoveWalk(Vector2.up,1f/60);
                        var state=walker.Jump;
                        if(!air&&state.Airborne){off=Pos();speed=walkSpeed;air=true;}
                        if(air&&!landed&&!state.Airborne){landing=Pos();landed=true;}
                        peak=Mathf.Max(peak,state.Height);
                        bool valid=surface.ClearBody(feet+V.up*state.Height);
                        bool headOK=surface.WingHeadClear(walker.Model.HeadBone.transform.position);
                        bool view=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                        if(!valid)body++;if(!headOK)head++;if(!view)cuts++;
                        trace.WriteLine(FormattableString.Invariant($"{j},{sign},{k},{Pos():F4},{V.Dot(feet-p,side):F4},{walkSpeed:F3},{state.Airborne},{feet.y+state.Height:F4},{state.Height:F4},{valid},{headOK},{view},{state.Pass.Seconds:F3}"));
                        if(!seen&&state.Airborne&&Pos()>-.11f){
                            seen=true;var save=(focus,yaw,pitch,radius);
                            focus=feet+V.up*1.87f;radius=6.3f;pitch=12;yaw=heading+74;
                            shot($"flight-{j}-{sign}");(focus,yaw,pitch,radius)=save;
                            Place();yield return null;
                        }
                        if(k%30==0)yield return null;
                    }
                    bool ok=pressed&&seen&&landed&&landing>(j==2?3.5f:f[2].y*.5f+.31f)&&Pos()>=8.9f&&
                        body==0&&head==0&&cuts==0&&surface.Snap(feet,out V land)&&Mathf.Abs(land.y-feet.y)<.08f;
                    file.WriteLine(FormattableString.Invariant($"{j},{sign},{V.Dot(start-p,dirn):F3},{at:F3},{off:F3},{speed:F3},{peak:F4},{landing:F3},{Pos():F3},{body},{head},{cuts},{ok}"));
                    check(ok,$"Steeple {j}/{sign} takeoff={off:F2} apex={peak:F2} landing={landing:F2} body={body} head={head} camera={cuts}");
                }
            }
        }
    }
}
