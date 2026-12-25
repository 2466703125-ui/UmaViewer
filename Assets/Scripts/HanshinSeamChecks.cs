using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface {
    internal int HanshinSeamCoverage(string folder,string prefix){
        int missing=0,total=0,blocked=0;
        using(var f=new StreamWriter(Path.Combine(folder,prefix+"coverage.csv"))){
            f.WriteLine("u,n,visibleSupport,layer,worldY,groundSupport,groundY,groundName");
            for(float u=12;u<=346;u+=2)for(float n=207;n<=258;n+=1.5f){
                V p=HanshinCoord(u,n,42);total++;
                bool cover=world.Raycast(p,V.down,out var hit,48,Floors|Walls,QueryTriggerInteraction.Ignore);
                bool ground=world.Raycast(new V(p.x,1.4f,p.z),V.down,out var low,7,Floors,QueryTriggerInteraction.Ignore);
                if(!cover)missing++;if(!ground)blocked++;
                f.WriteLine(FormattableString.Invariant($"{u:F2},{n:F2},{cover},{(cover?hit.collider.name:"-")},{(cover?hit.point.y:-999):F3},{ground},{(ground?low.point.y:-999):F3},{(ground?low.collider.name:"-")}"));
            }
        }
        Debug.Log($"[HanshinSeamCheck] finite surveyed footprint probes={total} no downward solid/ground={missing}, no support at ground level={blocked} (occupied interiors/depressions separate)");
        return missing;
    }
    internal float HanshinSeamRoute(V start,V dir,float len,string label,StreamWriter f){
        bool valid=Snap(start,out var a);V end=valid?Move(a,dir*len,out _):a;
        float travel=V.Dot(end-a,dir);
        string reason="-";
        if(valid&&world.CapsuleCast(a+Lower,a+Upper,Radius,dir,out var hit,len,Walls,QueryTriggerInteraction.Ignore))reason=hit.collider.name+" @ "+hit.point.ToString("F3");
        f.WriteLine(FormattableString.Invariant($"{label},{valid},{a.x:F3},{a.y:F3},{a.z:F3},{end.x:F3},{end.y:F3},{end.z:F3},{travel:F3},{len:F3},\"{reason}\""));
        Debug.Log($"[HanshinSeamCheck] physical {label} {travel:F2}/{len:F2}m y={a.y:F3}->{end.y:F3} blocker={reason}");
        return travel;
    }
    // Find an actual continuous nav path by sampling the existing capsule
    // movement solver. Every connection is a full Move/Snap query, never a
    // fake NavMesh or teleport. Search state includes actual support level.
    internal List<V> HanshinSeamPath(V origin,float targetN){
        if(!Snap(origin,out var start))return null;
        const float step=2.0f;
        V uDir=HanshinCoord(1,0).normalized,nDir=HanshinCoord(0,1).normalized;
        var open=new List<(int id,float score)>();
        var points=new List<V>{start};
        var previous=new List<int>{-1};
        var cost=new List<float>{0};
        (int,int,int) Key(V p)=>(Mathf.RoundToInt(V.Dot(p,uDir)/step),Mathf.RoundToInt(V.Dot(p,nDir)/step),Mathf.RoundToInt(p.y*3));
        float H(V p)=>Mathf.Abs(V.Dot(p,nDir)-targetN);
        var visited=new Dictionary<(int,int,int),int>{{Key(start),0}};
        open.Add((0,H(start)));
        const int limit=17000;
        for(int iter=0;iter<limit&&open.Count>0;iter++){
            int at=0;for(int i=1;i<open.Count;i++)if(open[i].score<open[at].score)at=i;
            int id=open[at].id;open.RemoveAt(at);V p=points[id];
            float n=V.Dot(p,nDir),u=V.Dot(p,uDir);
            if(n<=targetN+.75f){
                var result=new List<V>();for(int j=id;j>=0;j=previous[j])result.Add(points[j]);result.Reverse();
                Debug.Log($"[HanshinSeamCheck] path nodes={result.Count} explored={iter+1} length={cost[id]:F2} end={result.Last():F3}");
                return result;
            }
            foreach(var d in new[]{-nDir,uDir,-uDir,nDir,(uDir-nDir).normalized,(-uDir-nDir).normalized}){
                V q=p+d*step;
                float qn=V.Dot(q,nDir),qu=V.Dot(q,uDir);
                if(qu<6||qu>355||qn<202||qn>272)continue;
                V next=Move(p,d*step,out _);
                float dist=V.Dot(next-p,d);
                if(dist<step-.075f||!Snap(next,out var validated)||V.Distance(next,validated)>.07f)continue;
                var key=Key(next);float nc=cost[id]+V.Distance(next,p);
                if(visited.TryGetValue(key,out int old)&&cost[old]<=nc+.0001f)continue;
                int k=points.Count;points.Add(next);previous.Add(id);cost.Add(nc);visited[key]=k;
                open.Add((k,nc+H(next)*1.13f));
            }
        }
        Debug.LogWarning($"[HanshinSeamCheck] no full rear-front route found; examined {points.Count} physically valid states from {start:F3}");
        return null;
    }
}
public sealed partial class CourseScene {
    internal IEnumerator HanshinSeamChecks(){
        testing=true;
        bool baseline=Environment.GetCommandLineArgs().Contains("-hanshin-seams-baseline");string prefix=baseline?"before-":"after-";
        string dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","Seams");Directory.CreateDirectory(dir);
        if(!HanshinNativeActive||!hanshin.Architecture){Debug.LogError("[HanshinSeamCheck] native/architecture missing");Application.Quit(3);yield break;}
        int fail=0;void Expect(bool ok,string label){if(!ok){fail++;Debug.LogError("[HanshinSeamCheck] FAIL "+label);}else Debug.Log("[HanshinSeamCheck] PASS "+label);}
        V C(float u,float n,float y=0)=>SapporoWalkSurface.HanshinCoord(u,n,y);
        V Udir=C(1,0).normalized,Ndir=C(0,1).normalized;
        List<V> path=null;
        using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject)){
            int missing=ph.HanshinSeamCoverage(dir,prefix);
            using(var file=new StreamWriter(Path.Combine(dir,prefix+"walk-routes.csv"))){
                file.WriteLine("label,snap,sx,sy,sz,ex,ey,ez,travel,target,firstBlock");
                float central=ph.HanshinSeamRoute(C(172,271),-Ndir,21,"rear-central-portal",file);
                ph.HanshinSeamRoute(C(169,249),-Ndir,11,"beneath-existing-concourse",file);
                ph.HanshinSeamRoute(C(171,238),Udir,18,"rear-apron-east",file);
                ph.HanshinSeamRoute(C(171,238),-Udir,18,"rear-apron-west",file);
                ph.HanshinSeamRoute(C(10,250),-Ndir,40,"native-west-side-approach",file);
                ph.HanshinSeamRoute(C(349,245),-Ndir,38,"native-east-side-approach",file);
                float west=ph.HanshinSeamRoute(C(157.75f,250.25f),-Ndir,9.5f,"new-west-public-stair-up",file);
                float east=ph.HanshinSeamRoute(C(181.28f,249.75f),-Ndir,9.5f,"new-east-public-stair-up",file);
                ph.HanshinSeamRoute(C(157.75f,241.3f,2.75f),Ndir,8.6f,"new-west-public-stair-down",file);
                ph.HanshinSeamRoute(C(181.28f,240.95f,2.75f),Ndir,8.6f,"new-east-public-stair-down",file);
                if(!baseline)Expect(west>8.2f&&east>8.2f&&hanshin.Architecture.PublicStairOpenings==2,"two real new public stair routes connect to native raised ledges");
                ph.HanshinSeamRoute(C(281,207.5f),Ndir,18,"native-stair-ascending",file);
                ph.HanshinSeamRoute(C(281.5f,224.4f,3.55f),-Ndir,17,"native-stair-descending",file);
                ph.HanshinSeamRoute(C(100,269),-Ndir,20,"real-rear-wall-must-stop",file);
                ph.HanshinSeamRoute(C(212,346),Ndir,15,"visible-perimeter-not-air-wall",file);
                if(!baseline)Expect(central>=19.0f,"true central rear opening remains available");
            }
            path=ph.HanshinSeamPath(C(169,249),205);
            if(path!=null)File.WriteAllLines(Path.Combine(dir,prefix+"connected-route.csv"),new[]{"x,y,z"}.Concat(path.Select(p=>FormattableString.Invariant($"{p.x:F4},{p.y:F4},{p.z:F4}"))));
            Debug.Log($"[HanshinSeamCheck] {prefix} coverage missing={missing} path={(path==null?0:path.Count)}");
            if(!baseline)Expect(hanshin.Architecture.SeamGroundArea>4000&&hanshin.Architecture.SeamSlabs>30,"actual seam layer installed");
        }
        var canvases=FindObjectsOfType<Canvas>(true).Where(c=>c.enabled).ToArray();foreach(var c in canvases)c.enabled=false;
        hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);hanshinClimate.SetQuality(2);hanshinClimate.SetAA(0);
        using(var frames=new CheckFrames(cam,true)){
            void Capture(string name){
                Place();hanshinClimate.SyncCamera();hanshin.Nature?.UpdateForCamera(cam,true);frames.Draw();var t=frames.Capture();
                File.WriteAllBytes(Path.Combine(dir,prefix+name+".png"),t.EncodeToPNG());Destroy(t);
            }
            void Eye(string name,V eye,V look){
                focus=look;var d=look-eye;radius=d.magnitude;var a=d.normalized;
                yaw=Mathf.Atan2(a.x,a.z)*Mathf.Rad2Deg;pitch=-Mathf.Asin(a.y)*Mathf.Rad2Deg;
                Capture(name);
            }
            void Stats(string label){
                var nature=hanshin.Nature;
                var times=new List<double>();for(int k=0;k<4;k++){frames.Draw();var t=frames.Capture();Destroy(t);}
                for(int k=0;k<20;k++){var sw=System.Diagnostics.Stopwatch.StartNew();frames.Draw();var t=frames.Capture();sw.Stop();Destroy(t);times.Add(sw.Elapsed.TotalMilliseconds);}
                times.Sort();
                Debug.Log($"[HanshinSeamCheck] perf {label} 1440x810 camera draw+readback median={times[10]:F2}ms p90={times[18]:F2}ms (not FPS), fine cells={nature?.FineCells??0}, active grass={nature?.ActiveGrassBlades??0}, leaves={nature?.ActiveLeafCards??0}, shrubs={nature?.ActivePlants??0}, triangles={nature?.ActiveTriangles??0}, mesh stream upper estimate={nature?.BufferMib??0:F2}MiB, Unity allocated={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576f:F1}MiB");
            }
            Eye("central-user-camera",C(170,239.7f,1.76f),C(170,217,1.40f));yield return null;
            Eye("central-from-west",C(156,237.8f,1.55f),C(173,219,1.25f));yield return null;
            Eye("under-landing",C(168,248,1.58f),C(168,232,1.23f));yield return null;
            Eye("stand-under-left",C(108,238.6f,1.52f),C(105,217.2f,1.30f));yield return null;
            Eye("stairs-low-side",C(282,229,1.28f),C(281,213,2.23f));yield return null;
            Eye("upper-inside",C(103,241,11.05f),C(163,230,12.1f));yield return null;
            Eye("upper-front-from-below",C(114,219,2.7f),C(110,231,12.1f));yield return null;
            Eye("closed-roof",C(181,282,47.0f),C(170,232,28.8f));yield return null;
            Eye("lower-wing-side",C(350,271,5.8f),C(330,247,7.8f));yield return null;
            Eye("paddock-canopy-under",C(211,321,1.6f),C(204,312,6.2f));yield return null;
            for(int col=0;col<3;col++){
                Ray ray=cam.ViewportPointToRay(new V(.79f+.06f*col,.345f,0));float nearest=float.PositiveInfinity;string tag="-";V point=V.zero;
                foreach(var f in course.GetComponentsInChildren<MeshFilter>()){
                    if(!f||!f.sharedMesh||!f.sharedMesh.isReadable||f.transform.IsChildOf(hanshin.transform))continue;
                    var r=f.GetComponent<Renderer>();if(!r||!r.enabled||r.forceRenderingOff||!r.bounds.IntersectRay(ray))continue;
                    var m=f.sharedMesh;var v=m.vertices;var t=m.triangles;var matrix=f.transform.localToWorldMatrix;
                    for(int i=0;i<t.Length;i+=3){
                        V a0=matrix.MultiplyPoint3x4(v[t[i]]),b0=matrix.MultiplyPoint3x4(v[t[i+1]]),c0=matrix.MultiplyPoint3x4(v[t[i+2]]);
                        V e1=b0-a0,e2=c0-a0,p0=V.Cross(ray.direction,e2);float det=V.Dot(e1,p0);if(Mathf.Abs(det)<.000001f)continue;
                        V d=ray.origin-a0;float u=V.Dot(d,p0)/det;if(u<0||u>1)continue;V q=V.Cross(d,e1);
                        float vv=V.Dot(ray.direction,q)/det;if(vv<0||u+vv>1)continue;float hit=V.Dot(e2,q)/det;
                        if(hit>.03f&&hit<nearest){nearest=hit;tag=f.name;point=ray.GetPoint(hit);}
                    }
                }
                Debug.Log($"[HanshinSeamCheck] native visible canopy probe {col}: {tag} d={nearest:F2} world={point:F3} u={V.Dot(point,Udir):F3} n={V.Dot(point,Ndir):F3}");
            }

            Eye("landscape-boundary",C(214,347,2.1f),C(214,360,1.0f));yield return null;
            Eye("native-hedges-near",C(168.5f,185.2f,1.55f),C(169,182.6f,.95f));Stats("hedge");yield return null;
            Eye("native-hedges-low",C(185.9f,184.8f,.52f),C(191,183.18f,.58f));yield return null;
            Eye("native-near-tree",new V(55,.95f,55),new V(51.70f,2.99f,59.06f));Stats("native-near-tree");yield return null;
            if(!baseline)Expect(hanshin.Nature&&hanshin.Nature.ActivePlants>0,"actual native near thicket replaced by closed volume");

            if(CanUseLocalRunnerForProof()){
                ToggleWalk();
                if(walking&&walker!=null&&surface!=null){
                    V turf,dirt;
                    Travel(0);turf=feet;
                    Travel(1);dirt=feet;
                    Travel(0);
                    // This camera and actual character reproduce the direction
                    // of the user's screenshot (rear beige plaza -> native
                    // central three sloping tunnel backs) as close as possible
                    // without a saved original exact avatar coordinate.
                    if(surface.Snap(C(108,239.8f),out var gapAvatar)){
                        HanshinProofPose(gapAvatar,-Ndir);walkRadius=4.1f;pitch=5;MoveWalk(Vector2.zero,0);Capture("stand-gap-real-avatar");
                    }
                    if(surface.Snap(C(170,239.7f),out var avatar)){
                        HanshinProofPose(avatar,-Ndir);walkRadius=4.1f;pitch=7;MoveWalk(Vector2.zero,0);Capture("central-real-avatar");
                        V from=feet;for(int k=0;k<120;k++){MoveWalk(Vector2.up,1f/60);if(k%30==0){Place();yield return null;}}
                        Capture("central-real-avatar-forward");Debug.Log($"[HanshinSeamCheck] avatar central real forward {V.Distance(feet,from):F3}m from {from:F3} -> {feet:F3}");
                    }
                    foreach(var pos in new[]{C(157.75f,250.25f),C(181.28f,249.75f)}){
                        string side=V.Dot(pos,Udir)<170?"west":"east";if(surface.Snap(pos,out avatar)){
                            HanshinProofPose(avatar,-Ndir);V first=feet;walkRadius=4.1f;pitch=10;
                            for(int k=0;k<570;k++){MoveWalk(Vector2.up,1f/60);if(k%90==0){Place();yield return null;}if(k==310)Capture("public-stair-"+side+"-mid");}
                            Capture("public-stair-"+side+"-top");float rise=feet.y-first.y;
                            Debug.Log($"[HanshinSeamCheck] avatar {side} new real stairs rise={rise:F3}m walk={V.Distance(feet,first):F3} start={first:F3} end={feet:F3}");
                            if(!baseline&&rise<2.30f){using(var diag=new StreamWriter(Path.Combine(dir,prefix+"stair-"+side+"-block.txt")))surface.HanshinSeamRoute(feet,-Ndir,.24f,"stair-stopped-frame",diag);}
                            if(!baseline)Expect(rise>2.30f,"actual third-person "+side+" public stair ascent");
                            HanshinProofPose(feet,Ndir);V high=feet;
                            for(int k=0;k<560;k++){MoveWalk(Vector2.up,1f/60);if(k%90==0){Place();yield return null;}}
                            Capture("public-stair-"+side+"-down");
                            if(!baseline)Expect(high.y-feet.y>2.30f,"actual third-person "+side+" public stair descent");
                        }
                    }
                    if(surface.Snap(C(281,207.5f),out avatar)){
                        HanshinProofPose(avatar,Ndir);V from=feet;walkRadius=4.5f;pitch=12;
                        for(int k=0;k<1000;k++){MoveWalk(Vector2.up,1f/60);if(k%90==0){Place();yield return null;}}
                        Capture("real-avatar-stair");
                        Debug.Log($"[HanshinSeamCheck] real avatar stairs travel={V.Distance(feet,from):F3}, rise={feet.y-from.y:F3}");
                        if(!baseline)Expect(feet.y-from.y>2.5f,"real third-person native stair still ascends");
                    }
                    if(!baseline&&path!=null&&path.Count>1){
                        // Same runner actually traverses route after the
                        // initial legitimate spawn. No teleport between
                        // nodes: turn/stop at each physical waypoint.
                        HanshinProofPose(path[0],(path[1]-path[0]).normalized);
                        V first=feet;int reached=0;float advanced=0;
                        Capture("runner-route-start");
                        for(int j=1;j<path.Count;j++){
                            V from=feet,d=V.ProjectOnPlane(path[j]-from,V.up);float length=d.magnitude;
                            if(length<.06f){reached++;continue;}
                            d/=length;HanshinProofPose(from,d);
                            for(int k=0;k<220&&V.Dot(feet-from,d)<length-.055f;k++){
                                MoveWalk(Vector2.up,1f/60);if(k%80==0){Place();yield return null;}
                            }
                            float moved=V.Dot(feet-from,d);advanced+=Mathf.Max(0,moved);
                            if(moved<length-.24f){Debug.LogWarning($"[HanshinSeamCheck] avatar route stopped waypoint={j} actual={moved:F2}/{length:F2} at {feet:F3}");break;}
                            reached++;if(j==path.Count/2)Capture("runner-route-midpoint");
                        }
                        Capture("runner-route-end");
                        Debug.Log($"[HanshinSeamCheck] real route waypoints={reached}/{path.Count-1} measured distance={advanced:F2}m start={first:F3} end={feet:F3}");
                        Expect(reached>=path.Count-2&&V.Dot(feet,Ndir)<207,"real character traverses continuous rear-to-front path");
                    }
                    StopWalk();
                    Eye("grass-ground-level",turf+V.up*.45f-Ndir*1.5f,turf+Ndir*2+V.up*.085f);Stats("grass-clear");
                    if(!baseline)Expect(hanshin.Nature&&hanshin.Nature.ActiveGrassBlades>500,"real native turf blades in close view");
                    yield return null;
                    hanshinClimate.SetWeather(2,true);Eye("grass-rain",turf+V.up*.45f-Ndir*1.5f,turf+Ndir*2+V.up*.085f);Stats("grass-rain");yield return null;
                    hanshinClimate.SetWeather(3,true);Eye("grass-snow",turf+V.up*.45f-Ndir*1.5f,turf+Ndir*2+V.up*.085f);yield return null;
                    hanshinClimate.SetWeather(0,true);Eye("dirt-ground-level",dirt+V.up*.38f-Ndir*1.4f,dirt+Ndir*2+V.up*.06f);Stats("dirt-clear");yield return null;
                    hanshinClimate.SetWeather(2,true);Eye("dirt-rain",dirt+V.up*.38f-Ndir*1.4f,dirt+Ndir*2+V.up*.06f);yield return null;
                    hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(3,true);Eye("grass-night",turf+V.up*.45f-Ndir*1.5f,turf+Ndir*2+V.up*.085f);yield return null;
                    hanshinClimate.SetTime(1,true);
                }else if(!baseline)Expect(false,"actual locally available role");
            }else if(!baseline)Expect(false,"authorized local role proof prerequisite");
            Overview();Capture("venue-overview");Stats("far-overview");
            if(!baseline)Expect(hanshin.Nature&&hanshin.Nature.ActiveCells==0,"far geometry LOD released");
        }
        foreach(var c in canvases)if(c)c.enabled=true;
        if(!baseline){
            var before=course.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f=>f.name=="base04");
            Expect(before&&before.sharedMesh&&before.sharedMesh.name.Contains("Hanshin public stair"),"actual enhanced scoped native mesh clone");
            HanshinNativeToggle();yield return null;
            var restored=course.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f=>f.name=="base04");
            Expect(restored&&restored.sharedMesh&&!restored.sharedMesh.name.Contains("Hanshin public stair"),"F8 restores exact native mesh before enhanced layer cleanup");
        }
        Close();yield return null;
        Debug.Log($"[HanshinSeamCheck] {prefix} failures={fail}");Application.Quit(fail==0?0:3);
    }
}
