using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface {
    internal bool StandFixtures(string dir){
        int total=0,safe=0;
        V C(float u,float n,float y=0)=>HanshinCoord(u,n,y);
        V U=C(1,0),N=C(0,1);
        using(var file=new StreamWriter(Path.Combine(dir,"fixtures.csv"))){
            file.WriteLine("fixture,stride,valid,contact,clear,advance,min,max,ok");
            void Test(string label,V point,V direction,float lo,float hi){
                foreach(float stride in new[]{.025f,.18f,.72f,1.8f}){
                    bool valid=Snap(point,out var p);V first=p;bool block=false,clear=valid;
                    if(valid)for(float rem=hi+1;rem>.0001f;rem-=stride){
                        p=Move(p,direction*Mathf.Min(rem,stride),out var hit);
                        block|=hit;clear&=Clear(p,Walls);
                    }
                    float advanced=V.Dot(p-first,direction);
                    bool ok=valid&&block&&clear&&advanced>lo&&advanced<hi;
                    file.WriteLine(FormattableString.Invariant($"{label},{stride:F3},{valid},{block},{clear},{advanced:F3},{lo:F2},{hi:F2},{ok}"));
                    if(ok)safe++;total++;
                }
            }
            // Begin on the validated aisle, clear of the pier at U174.6/N260.
            Test("media",C(175.88f,262.5f),-N,4.75f,5.55f);
            Test("info",C(175,252,5.55f),-U,2.1f,3.1f);
            Test("food",C(135,242,9.26f),N,3.4f,4.2f);
            Test("landing",C(235.5f,251.61f,17.555f),U,1.05f,1.5f);
            Test("pane",C(195.05f,234.5f,14.79f),-N,3.48f,4.36f);
            Test("desk",C(138.915f,244.5f,20.32f),N,.72f,1.25f);
            Test("stair-guard",C(233.30f,241.2f,25.85f),N,2.1f,2.82f);
            Test("group",C(143.03f,249.2f,25.85f),N,2.1f,3.15f);
        }
        Debug.Log($"[Levels] fixtures {safe}/{total}");
        return safe==total;
    }
}

public sealed partial class CourseScene {
    internal IEnumerator HanshinLevelsChecks(){
        testing=true;
        string dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","Levels");
        Directory.CreateDirectory(dir);
        int failures=0;
        void Check(bool ok,string label){
            if(!ok){failures++;Debug.LogError("[Levels] FAIL "+label);}
            else Debug.Log("[Levels] PASS "+label);
        }
        if(!HanshinNativeActive||!hanshin.Architecture||!hanshin.Architecture.Nigawa){
            Debug.LogError("[Levels] no live field");Application.Quit(3);yield break;
        }
        V C(float u,float n,float y=0)=>SapporoWalkSurface.HanshinCoord(u,n,y);
        V U=C(1,0),N=C(0,1);
        V[] Tower(float x,float baseY){
            var points=new List<V>{C(x+1.25f,242.2f,baseY)};
            float y=baseY;
            foreach(float top in new[]{14.79f,20.32f,25.85f}){
                if(y!=baseY)points.Add(C(x+1.25f,242.2f,y));
                points.Add(C(x+1.25f,251.65f,(y+top)*.5f));
                points.Add(C(x+3.75f,251.65f,(y+top)*.5f));
                points.Add(C(x+3.75f,242.2f,top));
                y=top;
            }
            return points.ToArray();
        }
        V[] east=Tower(122.05f,9.26f),west=Tower(232.05f,8.308f);
        var lower=new[]{C(172,250),C(172,262.5f),C(247,262.5f),C(247,280,5.55f),C(228.36f,280,5.55f)};
        var paths=new Dictionary<string,V[]>{
            {"lower",lower.Concat(new[]{C(228.36f,265,8.308f)}).ToArray()},
            {"info",new[]{C(175.9f,265,5.55f),C(175.9f,246.85f,5.55f)}},
            {"west",west},{"east",east},
            {"food",new[]{C(232.6f,240.74f,8.308f),C(112,240.74f,9.26f)}},
            {"box",new[]{C(195.24f,240.74f,14.79f),C(195.24f,251.13f,14.79f)}},
            {"group",new[]{C(143.03f,240.74f,25.85f),C(143.03f,251.13f,25.85f)}}
        };
        foreach(float h in new[]{14.79f,20.32f,25.85f})
            paths.Add("gallery"+Mathf.RoundToInt(h),new[]{C(105,240.74f,h),C(251,240.74f,h)});
        using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject))
        using(var file=new StreamWriter(Path.Combine(dir,"stride.csv"))){
            file.WriteLine("route,scale,stride,ok,snap,leg,travel,x,y,z,overlaps,unsupported,maxRise,firstBlock");
            Check(ph.StandFixtures(dir),"interior fixtures");
            foreach(var x in new[]{161f,247f}){
                // Aim back through the solid sign at the actual blocked pose.
                V eye=C(x,267.77f,2.91f),ray=C(x,264.32f,4.45f)-eye;
                float clipped=ph.CameraDistance(eye,ray,5.5f);
                Check(clipped>3.1f&&clipped<3.74f,$"sign {x} follow distance {clipped:F3}");
            }
            foreach(var pair in paths){
                int total=0,ok=0;
                foreach(float s in new[]{.84f,1f,1.13f})foreach(float stride in new[]{.0175f,.061f,.135f,.246f,.39f,.78f})
                for(int r=0;r<2;r++){
                    if(ph.FieldRoute(file,pair.Key+(r==0?"-out":"-back"),r==0?pair.Value:pair.Value.Reverse().ToArray(),stride,s))ok++;
                    total++;
                }
                Check(total==ok,$"{pair.Key} {ok}/{total}");
            }
        }
        foreach(var c in FindObjectsOfType<Canvas>())c.enabled=false;
        hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);hanshinClimate.SetAA(0);
        using(var frames=new CheckFrames(cam,true)){
            void Shot(string name){
                Place();hanshinClimate.SyncCamera();hanshin.Nature?.UpdateForCamera(cam,true);frames.Draw();
                var t=frames.Capture();File.WriteAllBytes(Path.Combine(dir,name+".png"),t.EncodeToPNG());Destroy(t);
            }
            void Eye(string name,V p,V q){
                focus=q;V d=q-p;radius=d.magnitude;d.Normalize();
                yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;pitch=-Mathf.Asin(d.y)*Mathf.Rad2Deg;
                cam.fieldOfView=61;Shot(name);
            }
            Eye("01-media",C(160.1f,261.4f,1.67f),C(165,255.71f,1.86f));yield return null;
            Eye("02-vault",C(161.5f,262.75f,1.65f),C(202,268,1.92f));yield return null;
            Eye("03-gate",C(176,264.7f,7.19f),C(175.9f,253.71f,7.32f));yield return null;
            Eye("04-service",C(178.32f,257.52f,7.18f),C(174.88f,246,7.04f));yield return null;
            Eye("05-food",C(131.6f,240.28f,10.86f),C(137.62f,247.27f,11.11f));yield return null;
            Eye("06-street",C(206,240.9f,10.92f),C(184,242.3f,11.05f));yield return null;
            Eye("07-stair",C(232.57f,240.51f,9.98f),C(234.71f,248.8f,10.29f));yield return null;
            Eye("08-west",C(191.4f,241.85f,16.44f),C(195.64f,249,16.21f));yield return null;
            Eye("09-reserved",C(170.62f,244,16.46f),C(166.62f,249.3f,15.88f));yield return null;
            Eye("10-gallery",C(182,241.84f,21.97f),C(126,240,22.06f));yield return null;
            Eye("11-desks",C(136.53f,252.9f,22.01f),C(140.98f,247.91f,21.19f));yield return null;
            Eye("12-group",C(143.03f,244.2f,27.48f),C(143.03f,250.26f,27.15f));yield return null;
            Eye("13-lounge",C(214.29f,244.18f,27.48f),C(207.6f,250.1f,27.12f));yield return null;
            Eye("15-window",C(191.41f,234.58f,16.51f),C(198,212,15.87f));yield return null;
            Eye("16-return",C(169.44f,240.2f,10.86f),C(186.3f,241.7f,11.1f));yield return null;
            Eye("17-seat",C(138.11f,247.92f,21.69f),C(140.33f,246.03f,21.21f));yield return null;
            hanshinClimate.SetTime(3,true);hanshinClimate.SetWeather(2,true);
            Eye("14-night",C(217.7f,240.79f,10.06f),C(222.78f,246.08f,10.12f));yield return null;
            hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);
            if(CanUseLocalRunnerForProof())ToggleWalk();
            Check(walking&&walker!=null&&walker.Animated&&surface!=null,"local avatar");
            if(walking&&walker!=null&&surface!=null){
                for(int i=8;i<ActiveWalkSpots.Length;i++){
                    Travel(i);yield return null;
                    Check(walkSpot==i&&V.Distance(feet,ActiveWalkSpots[i].point)<.15f,"travel "+i);
                    Shot("travel-"+i);
                }
                var route=lower.Concat(new[]{C(228.36f,265,8.308f),C(228.36f,240.74f,8.308f),C(233.30f,240.74f,8.308f)})
                    .Concat(west).Concat(new[]{C(235.8f,240.74f,25.85f),C(125.8f,240.74f,25.85f)})
                    .Concat(east.Reverse()).Concat(new[]{C(123.30f,240.74f,9.26f),C(228.36f,240.74f,8.308f),C(228.36f,265,8.308f)}).Concat(lower.Reverse()).ToArray();
                int reached=0,unsafeSteps=0,count=0;float distance=0,maxRise=0;
                using(var file=new StreamWriter(Path.Combine(dir,"avatar.csv"))){
                    file.WriteLine("frame,leg,u,n,height,clear,supported,distance,speed");
                    if(surface.Snap(route[0],out V first)){
                        HanshinProofPose(first,-N);
                        for(int i=1;i<route.Length;i++){
                            V d=V.ProjectOnPlane(route[i]-feet,V.up);float len=d.magnitude;d.Normalize();
                            V start=feet;HanshinProofPose(feet,d);pace.Shift(0);
                            for(int j=0;j<Mathf.CeilToInt(len*80)+120&&V.Dot(feet-start,d)<len-.039f;j++){
                                V before=feet;MoveWalk(Vector2.up,1f/60);
                                distance+=V.ProjectOnPlane(feet-before,V.up).magnitude;
                                maxRise=Mathf.Max(maxRise,Mathf.Abs(feet.y-before.y));
                                bool clear=surface.ClearBody(feet),supported=surface.Snap(feet,out V support)&&Mathf.Abs(feet.y-support.y)<.244f;
                                if(!clear||!supported)unsafeSteps++;
                                file.WriteLine(FormattableString.Invariant($"{++count},{i},{V.Dot(U,feet):F3},{V.Dot(N,feet):F3},{feet.y:F3},{clear},{supported},{distance:F3},{walkSpeed:F2}"));
                                if(j%120==0){Place();yield return null;}
                                if(j==78&&(len>9&&len<10||i==3||i==5||i==37||i==39))Shot("run-"+i.ToString("00"));
                            }
                            if(V.Distance(feet,route[i])>.21f){Debug.LogError($"[Levels] stopped leg {i} at {V.Dot(U,feet):F3}/{V.Dot(N,feet):F3}/{feet.y:F3}");break;}
                            reached++;
                        }
                    }
                }
                Check(reached==route.Length-1&&unsafeSteps==0&&maxRise<.244f,$"avatar {reached}/{route.Length-1} travel={distance:F2}m samples={count} unsafe={unsafeSteps} maxRise={maxRise:F4}");
                StopWalk();
            }
        }
        Close();yield return null;
        Debug.Log("[Levels] failures="+failures);Application.Quit(failures==0?0:3);
    }
}
