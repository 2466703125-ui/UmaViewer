using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface {
    internal bool WingHeadClear(V head)=>
        world.OverlapCapsule(head-V.up*.04f,head+V.up*.118f,.123f,overlap,Walls,QueryTriggerInteraction.Ignore)==0;
    internal bool WingViewClear(V pivot,V direction,float length)=>
        length>0 && CameraDistance(pivot,direction,length+.03f)>=length-.015f;
    internal bool WingContacts(string dir,List<(string name,V p,V d,float lo,float hi)> cases){
        SetHanshinBodyScale(1);
        int good=0,total=0;
        using(var f=new StreamWriter(Path.Combine(dir,"contacts.csv"))){
            f.WriteLine("case,stride,snap,hit,clear,advance,lo,hi,ok");
            foreach(var test in cases)foreach(float stride in new[]{.036f,.18f,.72f,1.8f}){
                bool valid=Snap(test.p,out V p),hit=false,clear=valid;
                V start=p;
                if(valid)for(float rem=test.hi+1f;rem>.001f;rem-=stride){
                    p=Move(p,test.d*Mathf.Min(stride,rem),out bool obstacle);
                    hit|=obstacle;clear&=Clear(p,Walls);
                }
                float d=V.Dot(p-start,test.d);
                bool ok=valid&&hit&&clear&&d>test.lo&&d<test.hi;
                if(ok)good++;total++;
                f.WriteLine(FormattableString.Invariant($"{test.name},{stride:F3},{valid},{hit},{clear},{d:F4},{test.lo:F2},{test.hi:F2},{ok}"));
            }
        }
        Debug.Log($"[Wings] contact points {good}/{total}");
        return good==total;
    }
    // Actual support heights and capsule occupancy at half-metre intervals.
    internal void WingGrid(string dir){
        using(var f=new BinaryWriter(File.Create(Path.Combine(dir,"floors.bin")))){
            foreach(float top in new[]{.9f,6.01f,9.74f,15.42f,21.02f,26.68f})
            for(int j=0;j<136;j++)for(int i=0;i<680;i++){
                var p=HanshinCoord(8+.5f*i,220+.5f*j,top);
                if(!world.Raycast(p,V.down,out var hit,2.54f,Floors,QueryTriggerInteraction.Ignore)){
                    f.Write(-80f);f.Write(0f);continue;
                }
                f.Write(Clear(hit.point,Walls)?hit.point.y:hit.point.y-40);
                var o=hit.point+V.up*.09f;
                f.Write(world.Raycast(o,V.up,out var roof,9f,Floors|Walls,QueryTriggerInteraction.Ignore)?roof.distance+.09f:10f);
            }
        }
    }
}

public sealed partial class CourseScene {
    internal IEnumerator HanshinWingsChecks(){
        testing=true;
        string dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","Wings");
        Directory.CreateDirectory(dir);
        if(!HanshinNativeActive||!hanshin.Architecture||!hanshin.Architecture.Nigawa){Debug.LogError("[Wings] no live field");Application.Quit(3);yield break;}
        if(Environment.GetCommandLineArgs().Contains("-wing-grid"))
            using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject))ph.WingGrid(dir);
        int failures=0;
        void Check(bool ok,string label){
            if(!ok){failures++;Debug.LogError("[Wings] FAIL "+label);}
            else Debug.Log("[Wings] PASS "+label);
        }
        bool fast=Environment.GetCommandLineArgs().Contains("-wing-fast");
        V C(float u,float n,float y=0)=>SapporoWalkSurface.HanshinCoord(u,n,y);
        V U=C(1,0),N=C(0,1);
        float[] height={0,5.55f,9.26f,14.79f,20.32f,25.85f};
        float[] lift={71.06f,307.32f},stairs={42.05f,292.05f};
        const float lane=240.74f;
        var paths=new Dictionary<string,V[]>();
        var blocks=new List<(string name,V p,V d,float lo,float hi)>();
        for(int i=0;i<6;i++){
            float h=height[i];
            string floor=(i+1).ToString();
            var across=new List<V>{C(21,lane,h)};
            if(i==1)across.AddRange(new[]{C(149,lane,h),C(152,240.1f,h),C(187,240.1f,h),C(190,lane,h)});
            across.Add(C(318,lane,h));paths.Add("level"+floor,across.ToArray());
            for(int s=0;s<2;s++){
                string key=(s==0?"E":"W")+floor;
                float x=stairs[s],u=lift[s];
                paths.Add(key+"-foyer",new[]{C(u,lane,h),C(u,246.86f,h),C(u-3.92f,246.86f,h),C(u+3.92f,246.86f,h),C(u+3.92f,lane,h)});
                foreach(int d in new[]{-1,1})
                    blocks.Add((key+(d<0?"-L":"-R"),C(u+2.04f*d,244.87f,h),N,3.07f,3.38f));
                blocks.Add((key+"-post",C(u,244.87f,h),N,2.68f,3.06f));
                blocks.Add((key+"-wall",C(u,246.1f,h),-U,4.54f,5.09f));
                blocks.Add((key+"-end",C(s==0?22.6f:316.41f,lane,h),s==0?-U:U,2.6f,3.09f));
                if(i<5){
                    float mid=(h+height[i+1])*.5f;
                    paths.Add(key+"-stairs",new[]{C(x+1.25f,lane,h),C(x+1.25f,251.65f,mid),C(x+3.75f,251.65f,mid),C(x+3.75f,lane,height[i+1])});
                    blocks.Add((key+"-landing",C(x+2.5f,251.69f,mid),N,.79f,1.13f));
                }
                if(i==1||i==2){
                    float seats=s==0?52.8f:288.13f;
                    paths.Add(key+"-seats",new[]{C(seats+5.25f,lane,h),C(seats+5.25f,232.47f,h),C(seats-5.25f,232.47f,h),C(seats-5.25f,lane,h)});
                    paths.Add(key+"-tier",new[]{C(seats+5.4f,lane,h),C(seats+5.4f,234.8f,h),C(seats+4.67f,234.8f,h+.17f)});
                    paths.Add(key+"-row",new[]{C(seats+5.4f,lane,h),C(seats+5.4f,234.134f,h),C(seats-5.4f,234.134f,h),C(seats-5.4f,lane,h)});
                    blocks.Add((key+"-seat",C(seats+.514f,238.53f,h),-N,2.83f,3.33f));
                }
                float centre=s==0?57.892f:280.94f;
                if(i>=3){
                    paths.Add(key+"-lounge",new[]{C(centre,lane,h),C(centre,250.687f,h)});
                    blocks.Add((key+"-sofa",C(centre,248.32f,h),U,.64f,1.17f));
                }else{
                    paths.Add(key+"-counter",new[]{C(centre,lane,h),C(centre,246.98f,h)});
                    blocks.Add((key+"-counter",C(centre,244.316f,h),N,(i==0&&s==1)?3.94f:3.012f,(i==0&&s==1)?4.65f:3.78f));
                }
                // Parallel rear bypass behind the doors and the stair enclosures.
                float a=s==0?40:289.24f,b=s==0?76.92f:313.21f;
                paths.Add(key+"-back",new[]{C(a,lane,h),C(a,254.74f,h),C(b,254.74f,h),C(b,lane,h)});
            }
        }
        paths.Add("gate",new[]{C(175.9f,256.16f,5.55f),C(175.9f,lane,5.55f)});
        using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject))
        using(var file=new StreamWriter(Path.Combine(dir,"stride.csv"))){
            file.WriteLine("route,scale,stride,ok,snap,leg,travel,x,y,z,overlaps,unsupported,maxRise,firstBlock");
            int total=0,ok=0;
            foreach(var pair in paths){
                foreach(float scale in fast?new[]{1f}:new[]{.84f,1f,1.13f})
                foreach(float stride in fast?new[]{.18f}:new[]{.04f,.135f,.246f,.78f})for(int r=0;r<2;r++){
                    if(ph.FieldRoute(file,pair.Key+(r==0?"-out":"-back"),r==0?pair.Value:pair.Value.Reverse().ToArray(),stride,scale))ok++;
                    total++;
                }
            }
            Check(total==ok,$"paths {ok}/{total}");
            Check(ph.WingContacts(dir,blocks),"geometry contacts");
        }
        foreach(var canvas in FindObjectsOfType<Canvas>())canvas.enabled=false;
        hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);hanshinClimate.SetAA(0);
        using(var frames=new CheckFrames(cam,true)){
            void Shot(string name){
                Place();hanshinClimate.SyncCamera();hanshin.Nature?.UpdateForCamera(cam,true);frames.Draw();
                var t=frames.Capture();File.WriteAllBytes(Path.Combine(dir,name+".png"),t.EncodeToPNG());Destroy(t);
            }
            void Eye(string name,V p,V q){
                focus=q;V d=q-p;radius=d.magnitude;d.Normalize();
                yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;pitch=-Mathf.Asin(d.y)*Mathf.Rad2Deg;
                cam.fieldOfView=59;Shot(name);
            }
            Eye("01-east",C(67.81f,242.187f,7.176f),C(71.477f,248.17f,7.038f));yield return null;
            Eye("02-west",C(310.37f,242.47f,16.44f),C(306.63f,248.104f,16.266f));yield return null;
            Eye("03-food",C(52.9f,242.2f,7.186f),C(58.13f,247.83f,7.19f));yield return null;
            Eye("04-seats",C(57.73f,236.55f,10.826f),C(52.9f,234.02f,10.18f));yield return null;
            Eye("05-aisle",C(22.4f,239.55f,1.66f),C(48,242.65f,1.9f));yield return null;
            Eye("06-wing",C(282.66f,239.87f,21.937f),C(297.15f,241.14f,22.129f));yield return null;
            Eye("07-lounge",C(279.16f,244.177f,27.49f),C(281.17f,250.17f,27.147f));yield return null;
            Eye("08-doors",C(73.61f,245.455f,16.46f),C(71.316f,248.1f,16.344f));yield return null;
            Eye("09-stair",C(40.14f,240.03f,1.67f),C(44.42f,245.71f,1.806f));yield return null;
            Eye("10-central",C(131.6f,240.28f,10.86f),C(137.62f,247.27f,11.11f));yield return null;
            Eye("11-gate",C(175.86f,250.63f,7.165f),C(175.83f,242.3f,7.151f));yield return null;
            Eye("12-windows",C(272.36f,237.275f,16.49f),C(267.11f,231.072f,15.986f));yield return null;
            Eye("13-rear",C(305.2f,255.821f,10.9f),C(282,254.2f,10.886f));yield return null;
            Eye("14-counter",C(278.58f,244.2f,1.61f),C(281.62f,249.19f,1.538f));yield return null;
            Eye("15-west2",C(271.76f,241.62f,7.122f),C(281.19f,247.43f,7.04f));yield return null;
            Eye("16-return",C(190.63f,240.72f,7.133f),C(181.51f,240.06f,7.044f));yield return null;
            Eye("19-rear",C(58.42f,254.18f,16.36f),C(41.9f,254.77f,16.48f));yield return null;
            Eye("20-banquette",C(304.07f,238.04f,21.933f),C(309.28f,232.74f,21.216f));yield return null;
            Eye("21-east2",C(37.59f,236.23f,7.183f),C(31.2f,232.49f,6.907f));yield return null;
            Eye("25-track-east",C(52.82f,233.37f,6.945f),C(54.06f,218.23f,5.97f));yield return null;
            Eye("26-track-west",C(288.11f,233.37f,6.945f),C(288.03f,216.76f,5.985f));yield return null;
            Eye("27-track-3",C(53.28f,233.42f,10.81f),C(51.77f,215.02f,9.46f));yield return null;
            Eye("29-west3",C(288.65f,234.82f,10.985f),C(289.2f,213.69f,9.52f));yield return null;
            Eye("30-tier",C(58.96f,236.71f,10.84f),C(54.83f,233.68f,10.29f));yield return null;
            Eye("28-link",C(165.76f,240.12f,7.112f),C(150,240.18f,7.171f));yield return null;
            Eye("22-stairwell",C(295.91f,252.24f,13.66f),C(295.83f,245.14f,15.61f));yield return null;
            hanshinClimate.SetTime(3,true);hanshinClimate.SetWeather(2,true);
            Eye("17-night",C(67.81f,242.187f,7.176f),C(71.477f,248.17f,7.038f));yield return null;
            Eye("18-night",C(282.66f,239.87f,21.937f),C(297.15f,241.14f,22.129f));yield return null;
            hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);
            hanshinClimate.SetTime(2,true);hanshinClimate.SetWeather(1,true);
            Eye("23-dusk",C(310.37f,242.47f,16.44f),C(306.63f,248.104f,16.266f));yield return null;
            hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(3,true);
            Eye("24-winter",C(57.73f,236.55f,10.826f),C(52.9f,234.02f,10.18f));yield return null;
            hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);
            if(CanUseLocalRunnerForProof())ToggleWalk();
            Check(walking&&walker!=null&&walker.Animated&&surface!=null,"local animated avatar");
            if(walking&&walker!=null&&surface!=null){
                for(int index=12;index<ActiveWalkSpots.Length;index++){
                    Travel(index);yield return null;
                    Check(walkSpot==index&&V.Distance(feet,ActiveWalkSpots[index].point)<.15f,"travel "+index);
                    Shot("travel-"+index);
                }
                // Full loop. Each floor uses its entire width, with returns
                // through both lift lobbies and both stairs, no floor warps.
                var circuit=new List<V>();
                for(int stage=0;stage<11;stage++){
                    int floor=stage<=5?stage:10-stage;
                    float h=height[floor];
                    bool right=stage%2==0;
                    var deck=paths["level"+(floor+1)].ToList();
                    for(int k=1;k>=0;k--){
                        float x=lift[k];
                        deck.InsertRange(k==0?1:deck.Count-1,new[]{C(x,lane,h),C(x,246.77f,h),
                            C(x-3.87f,246.77f,h),C(x+3.87f,246.77f,h),C(x+3.87f,lane,h)});
                    }
                    if(!right)deck.Reverse();
                    circuit.AddRange(deck);
                    if(stage==10)break;
                    int low=stage<5?floor:floor-1;
                    var steps=paths[(right?"W":"E")+(low+1)+"-stairs"];
                    circuit.AddRange(stage<5?steps:steps.Reverse());
                }
                var runs=new Dictionary<string,V[]>{{"circuit",circuit.ToArray()}};
                if(!fast)foreach(var pair in paths)
                    if(!pair.Key.StartsWith("level")&&!pair.Key.EndsWith("-foyer")&&!pair.Key.EndsWith("-stairs"))
                        runs.Add(pair.Key,pair.Value.Concat(pair.Value.Reverse().Skip(1)).ToArray());
                using(var file=new StreamWriter(Path.Combine(dir,"avatar.csv"))){
                    file.WriteLine("run,frame,leg,u,n,height,clear,supported,distance,speed,headClear,viewClear,follow,headY");
                    foreach(var pair in runs){
                        V[] route=pair.Value;
                        float distance=0,rise=0;int count=0,bad=0,legs=0,heads=0,cuts=0;
                        if(surface.Snap(route[0],out V first)){
                            HanshinProofPose(first,U);
                            for(int i=1;i<route.Length;i++){
                                V d=V.ProjectOnPlane(route[i]-feet,V.up);float len=d.magnitude;d.Normalize();
                                V start=feet;HanshinProofPose(feet,d);pace.Shift(0);
                                int stopped=0;
                                for(int j=0;j<Mathf.CeilToInt(len*70)+110&&V.Dot(feet-start,d)<len-.041f;j++){
                                    V before=feet;MoveWalk(Vector2.up,1f/60);
                                    float move=V.ProjectOnPlane(feet-before,V.up).magnitude;
                                    distance+=move;rise=Mathf.Max(rise,Mathf.Abs(feet.y-before.y));
                                    bool clear=surface.ClearBody(feet),supported=surface.Snap(feet,out V support)&&Mathf.Abs(feet.y-support.y)<.244f;
                                    if(!clear||!supported)bad++;
                                    V head=walker.Model.HeadBone.transform.position;
                                    bool headOK=surface.WingHeadClear(head),viewOK=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                                    if(!headOK)heads++;
                                    if(!viewOK)cuts++;
                                    file.WriteLine(FormattableString.Invariant($"{pair.Key},{++count},{i},{V.Dot(U,feet):F3},{V.Dot(N,feet):F3},{feet.y:F3},{clear},{supported},{distance:F3},{walkSpeed:F2},{headOK},{viewOK},{radius:F3},{head.y:F3}"));
                                    if(count%240==0){Place();yield return null;}
                                    stopped=move<.0001f?stopped+1:0;if(stopped>25)break;
                                    if(pair.Key=="circuit"&&j==54&&V.Dot(N,route[i])>246.5f&&V.Dot(N,route[i-1])<241.4f){
                                        Shot("route-"+i.ToString("000"));yield return null;
                                    }
                                    if(pair.Key!="circuit"&&i==1&&j==65)Shot("visit-"+pair.Key);
                                    if(pair.Key.EndsWith("-row")&&i==2&&j==75)Shot("between-"+pair.Key);
                                }
                                if(V.Distance(feet,route[i])>.214f){
                                    Debug.LogError($"[Wings] stopped {pair.Key} leg {i} at {V.Dot(U,feet):F3}/{V.Dot(N,feet):F3}/{feet.y:F3}");
                                    break;
                                }
                                legs++;
                            }
                        }
                        Check(legs==route.Length-1&&bad==0&&rise<.244f&&heads==0&&cuts==0,$"avatar {pair.Key} {legs}/{route.Length-1} travel={distance:F2}m samples={count} unsafe={bad} maxRise={rise:F4} headHits={heads} viewHits={cuts}");
                    }
                }
                // Independent forward presses against real solids. The start
                // poses use the same public approach as the multi-stride checks.
                int passed=0;
                using(var f=new StreamWriter(Path.Combine(dir,"push.csv"))){
                    f.WriteLine("case,snap,advance,lo,hi,clear,supported,headClear,viewClear,drift,ok");
                    foreach(var block in blocks){
                        bool valid=surface.Snap(block.p,out var from);
                        bool clear=valid,support=valid,head=valid,view=valid;
                        float drift=0,advance=0;
                        if(valid){
                            HanshinProofPose(from,block.d);pace.Shift(0);
                            for(int t=0;t<125;t++){
                                V prev=feet;
                                MoveWalk(Vector2.up,1f/60);
                                clear&=surface.ClearBody(feet);
                                support&=surface.Snap(feet,out var floorPoint)&&Mathf.Abs(floorPoint.y-feet.y)<.244f;
                                head&=surface.WingHeadClear(walker.Model.HeadBone.transform.position);
                                view&=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                                if(t>=112)drift+=V.Distance(feet,prev);
                            }
                            advance=V.Dot(feet-from,block.d);
                            if(block.name.EndsWith("-L")||block.name.EndsWith("-R")||
                                block.name=="E2-seat"||block.name=="W3-counter"){
                                Shot("stop-"+block.name);
                                yield return null;
                            }
                        }
                        bool passedHere=valid&&advance>block.lo&&advance<block.hi&&clear&&support&&head&&view&&drift<.025f;
                        f.WriteLine(FormattableString.Invariant($"{block.name},{valid},{advance:F4},{block.lo:F2},{block.hi:F2},{clear},{support},{head},{view},{drift:F5},{passedHere}"));
                        if(passedHere)passed++;
                    }
                }
                Check(passed==blocks.Count,$"avatar stops {passed}/{blocks.Count}");
                StopWalk();
            }
        }
        Close();yield return null;
        Debug.Log("[Wings] failures="+failures);Application.Quit(failures==0?0:3);
    }
}
