using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface {
    internal static V HanshinCoord(float u,float n,float y=0)=>new V(.95246f*u+.30465f*n,y,-.30465f*u+.95246f*n);
    internal void HanshinAudit(HanshinDetail detail,string folder,string prefix) {
        hanshinAudit=true;
        string F(float n)=>n.ToString("F4",System.Globalization.CultureInfo.InvariantCulture);
        string P(V v)=>F(v.x)+","+F(v.y)+","+F(v.z);
        string StartBlock(V p){
            if(!Floor(p,out var f))return "no-support";
            var found=new Collider[12];int n=world.OverlapCapsule(f+Lower,f+Upper,Radius,found,Walls,QueryTriggerInteraction.Ignore);
            return n>0?"overlap:"+found[0].name.Replace(","," ")+"|"+F(f.x)+"|"+F(f.y)+"|"+F(f.z):"unresolved";
        }
        string Block(V start,V dir,float len){
            if(world.CapsuleCast(start+Lower,start+Upper,Radius,dir,out var hit,len,Walls,QueryTriggerInteraction.Ignore))
                return hit.collider.name.Replace(","," ")+"|"+hit.collider.gameObject.layer+"|"+F(hit.distance)+"|"+F(hit.point.x)+"|"+F(hit.point.y)+"|"+F(hit.point.z);
            return "-";
        }
        using(var f=new StreamWriter(Path.Combine(folder,prefix+"colliders.csv"))){
            f.WriteLine("name,layer,centerx,centery,centerz,sizex,sizey,sizez,triangles");
            foreach(var g in scene.GetRootGameObjects())foreach(var c in g.GetComponentsInChildren<Collider>()){
                var b=c.bounds;int count=c is MeshCollider mc&&mc.sharedMesh? (int)(mc.sharedMesh.GetIndexCount(0)/3):0;
                f.WriteLine(c.name.Replace(","," ")+","+g.layer+","+P(b.center)+","+P(b.size)+","+count);
            }
        }
        using(var file=new StreamWriter(Path.Combine(folder,prefix+"routes.csv"))){
            file.WriteLine("label,u,n,snap,sx,sy,sz,ex,ey,ez,travel,target,wall,collider");
            void Route(string id,float u,float n,V start,V dir,float len){
                bool snap=Snap(start,out var from);
                V end=snap?Move(from,dir*len,out _):from;
                bool wall=snap&&V.Dot(end-from,dir)<len-.025f;
                string first=snap?Block(from,dir,len):StartBlock(start);
                // The level cast at the original position can miss a riser after
                // a slope. For a stop, report the actual final contact and grade.
                if(wall&&first=="-"){
                    first=Block(end,dir,.32f);
                    if(first=="-"){
                        V q=end+dir*.05f;
                        bool found=HanshinFloor(q,out V support,true);
                        first=(found?"support|"+P(support):"no-support|"+P(q)).Replace(',','|');
                        if(found&&!Clear(support,Walls)){
                            DescribeHanshinBlock(end,support,Walls,0,"step");
                            first+="|"+lastHanshinArc.Replace(","," ");
                        }
                    }
                }
                file.WriteLine($"{id},{F(u)},{F(n)},{snap},{P(from)},{P(end)},{F(V.Dot(end-from,dir))},{F(len)},{wall},{first}");
            }
            V across=HanshinCoord(0,1),along=HanshinCoord(1,0);
            for(float u=10;u<=350;u+=4)for(float n=193;n<=259;n+=3){
                var from=HanshinCoord(u,n);
                Route("stand-cross",u,n,from,across,2.8f);
                Route("stand-length",u,n,from,along,2.8f);
            }
            for(float u=16;u<=345;u+=3.2f)Route("long-to-stand",u,205,HanshinCoord(u,205),across,21);
            for(float x=-425;x<=525;x+=20)for(float z=-285;z<=300;z+=20){
                Route("venue-x",x,z,new V(x,0,z),V.right,3);
                Route("venue-z",x,z,new V(x,0,z),V.forward,3);
            }
        }
        // Repeat short grid queries at walking strides, until the goal or three consecutive blocked frames.
        using(var w=new StreamWriter(Path.Combine(folder,prefix+"local-steps.csv"))){
            w.WriteLine("name,stride,scale,valid,travel,target,offaxis,sx,sy,sz,ex,ey,ez,clear,blocked,halt,frontStep,frontName,frontHit,body");
            void Replay(string label,V sample,V direction,float target,float stride,float body){
                SetHanshinBodyScale(body);
                bool ok=Snap(sample,out V p);V start=p;
                V dir=direction.normalized;
                bool stopped=false,blocked=false,safe=true;
                int rest=0;float travel=0;
                for(int i=0;ok&&i<640&&travel<target-.0002f;i++){
                    V q=Move(p,dir*Mathf.Min(target-travel,stride),out var hit);
                    blocked|=hit;
                    safe&=Clear(q,Walls);
                    rest=V.Dot(q-p,dir)<.0001f?rest+1:0;
                    p=q;travel=V.Dot(q-start,dir);
                    if(rest>=3){stopped=true;break;}
                }
                V probe=p+dir*.05f;
                string name="-";float grade=-99;
                if(world.Raycast(probe+V.up*(MaxStep+.05f),V.down,out var h,4f,Floors,QueryTriggerInteraction.Ignore)){
                    grade=h.point.y-p.y; name=h.collider.name.Replace(","," ");
                }
                string hitInfo=Block(p,dir,.5f);
                float offset=V.Dot(p-start,V.Cross(V.up,dir));
                string physical="-";
                if(HanshinFloor(probe,out var foot,true)&&!Clear(foot,Walls)){
                    DescribeHanshinBlock(p,foot,Walls,0,"step");physical=lastHanshinArc.Replace(","," ");
                }
                w.WriteLine($"{label},{F(stride)},{F(body)},{ok},{F(travel)},{F(target)},{F(offset)},{P(start)},{P(p)},{safe},{blocked},{stopped},{F(grade)},{name},{hitInfo},{physical}");
            }
            foreach(float size in new[]{.84f,1f,1.13f})foreach(float advance in new[]{.0175f,.061f,.135f,.246f,.39f,.78f,3f}){
                Replay("seat-rake",HanshinCoord(62,217),HanshinCoord(0,1),2.8f,advance,size);
                Replay("gate-cross",new V(315,0,215),V.forward,3,advance,size);
                Replay("gate-up",new V(315,0,215),V.right,3,advance,size);
                Replay("gate-down",new V(318,.58f,215),V.left,3,advance,size);
                Replay("gate-reverse",new V(315,.06f,218),V.back,3,advance,size);
            }
            SetHanshinBodyScale(1);
        }
        int attempted=0,crossed=0,block=0,bridged=0;
        using(var file=new StreamWriter(Path.Combine(folder,prefix+"rails.csv"))){
            file.WriteLine("i,side,x,y,z,relativeHeight,snapNear,snapFar,walkApproach,vaultCrossed,endX,endY,endZ,block,arcFailure,gapBridge,attempted,dirX,dirZ");
            var cells=new HashSet<Vector2Int>();int index=-1;
            foreach(var span in detail.WalkRailTops){
                index++;V top=detail.transform.TransformPoint((span.a+span.b)*.5f);
                var cell=new Vector2Int(Mathf.FloorToInt(top.x/12),Mathf.FloorToInt(top.z/12));if(!cells.Add(cell))continue;
                V bearing=V.Cross(detail.transform.TransformDirection((span.b-span.a).normalized),V.up).normalized;
                if(bearing.sqrMagnitude<.9f)continue;
                for(int side=-1;side<=1;side+=2){
                    V dir=bearing*side,near=top-dir*1.65f,far=top+dir*1.65f;near.y=far.y=top.y-0.82f;
                    bool a=Snap(near,out var start),b=Snap(far,out var exit);
                    V end=start;float walk=0;bool success=false,usedBridge=false,attempt=false;string reason="-";lastHanshinArc="";
                    if(a&&b&&Mathf.Abs(start.y-exit.y)<.48f){
                        V contact=Move(start,dir*2.6f,out bool wall);walk=V.Dot(contact-start,dir);
                        reason=Block(start,dir,3);
                        if(wall&&V.Dot(contact-top,dir)<.1f&&V.Dot(contact-top,dir)>-.85f){
                            attempt=true;attempted++;if(wall)block++;
                            var jump=new SapporoWalker.JumpState();jump.Begin(0);jump.Step(jump.UntilTakeoff,0);end=contact;
                            for(int i=0;i<50&&jump.Airborne;i++){
                                end=MoveAir(end,dir,1f/60,true,V.zero,ref jump,out _);usedBridge|=jump.Pass.GapBridge;
                                jump.Step(1f/60,jump.Speed);
                            }
                            success=V.Dot(end-top,dir)>.42f&&Snap(end,out _);
                            if(success){crossed++;if(usedBridge)bridged++;}
                        }
                    }
                    file.WriteLine($"{index},{side},{P(top)},{F(top.y-start.y)},{a},{b},{F(walk)},{success},{P(end)},{reason},{(success?"-":lastHanshinArc.Replace(","," "))},{usedBridge},{attempt},{dir.x:R},{dir.z:R}");
                }
            }
        }
        Debug.Log($"[HanshinArchitectureAudit] {prefix} representative rail attempts={attempted} crossed={crossed} retained blocking={block} validated airborne gaps={bridged}");
        V Udir=HanshinCoord(1,0),Ndir=HanshinCoord(0,1);
        using(var file=new StreamWriter(Path.Combine(folder,prefix+"specific.csv"))){
            file.WriteLine("label,snap,sx,sy,sz,ex,ey,ez,travel,target,block");
            void Route(string label,V p,V direction,float len){bool snap=Snap(p,out var from);V end=snap?Move(from,direction*len,out _):from;
               float travel=V.Dot(end-from,direction);string hit=snap?Block(from,direction,len):"-";file.WriteLine($"{label},{snap},{P(from)},{P(end)},{F(travel)},{F(len)},{hit}");Debug.Log($"[HanshinArchitectureAudit] {prefix}{label} snap={snap} travel={travel:F3}/{len:F2} height={from.y:F3}->{end.y:F3} hit={hit}");}
            Route("rear-open-plaza",HanshinCoord(155,274),Udir,32);
            Route("central-portal",HanshinCoord(172,270),-Ndir,18);
            Route("rear-solid-wall",HanshinCoord(100,269),-Ndir,20);
            Route("paddock-open-gates",HanshinCoord(165,304),Udir,78);
            Route("paddock-visible-fence",HanshinCoord(204,281),Ndir,17);
            Route("native-stair-ascending",HanshinCoord(281,207.5f),Ndir,18);
            Route("native-stair-descending",HanshinCoord(281.5f,224.4f,3.55f),-Ndir,17);
            Route("seat-row-solid",HanshinCoord(77,211),Ndir,14);
            void Hop(string name,V where,V dir){
                lastHanshinArc="";
                if(!Snap(where,out var start)){Debug.Log($"[HanshinArchitectureAudit] {prefix}{name} no initial walking surface");return;}
                V contact=Move(start,dir*5f,out var blocked);
                var j=new SapporoWalker.JumpState();j.Begin(0);j.Step(j.UntilTakeoff,0);V end=contact;
                for(int k=0;k<55&&j.Airborne;k++){end=MoveAir(end,dir,1f/60,true,V.zero,ref j,out _);j.Step(1f/60,j.Speed);}
                float cross=V.Dot(end-contact,dir);
                Debug.Log($"[HanshinArchitectureAudit] {prefix}{name} contact={Block(start,dir,5)} blocked={blocked} jumpTravel={cross:F3} end={end:F3} arc={(cross>.5f?"clear":lastHanshinArc)}");
            }
            Hop("hop-paddock-rail-in",HanshinCoord(204,286.0f),Ndir);
            Hop("hop-paddock-rail-out",HanshinCoord(204,291.0f),-Ndir);
            Hop("hop-real-high-wall",HanshinCoord(100,262.5f),-Ndir);
        }
    }
}

public sealed partial class CourseScene {
    internal IEnumerator HanshinArchitectureAudit(){
        testing=true;
        bool after=Environment.GetCommandLineArgs().Contains("-hanshin-architecture-after");
        string prefix=after?"after-":"before-";string folder=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","Architecture");Directory.CreateDirectory(folder);
        if(!HanshinNativeActive){Debug.LogError("[HanshinArchitectureAudit] no active native scene");Application.Quit(3);yield break;}
        using(var test=new SapporoWalkSurface(hanshin,gateObject,startObject))test.HanshinAudit(hanshin,folder,prefix);
        var canvases=FindObjectsOfType<Canvas>(true).Where(c=>c.enabled).ToArray();foreach(var c in canvases)c.enabled=false;
        using(var frames=new CheckFrames(cam,true)){
            hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);hanshinClimate.SetQuality(2);hanshinClimate.SetAA(0);
            V C(float u,float n,float y=0)=>SapporoWalkSurface.HanshinCoord(u,n,y);
            void Shot(string label,V eye,V look){
                focus=look;var d=look-eye;radius=d.magnitude;var a=d.normalized;
                yaw=Mathf.Atan2(a.x,a.z)*Mathf.Rad2Deg;pitch=-Mathf.Asin(a.y)*Mathf.Rad2Deg;
                Place();hanshinClimate.SyncCamera();frames.Draw();var t=frames.Capture();
                File.WriteAllBytes(Path.Combine(folder,prefix+label+".png"),t.EncodeToPNG());Destroy(t);
            }
            Shot("seats-front",C(104,202,3.4f),C(106,222,2.8f));yield return null;
            Shot("seats-close",C(77,211,2.2f),C(77,222,2.0f));yield return null;
            Shot("seats-aisle",C(81.7f,219,3.1f),C(82.1f,229,3.1f));yield return null;
            Shot("stand-under",C(173,211,2.4f),C(188,234,4.5f));yield return null;
            Shot("rear-paddock",C(180,278,14),C(174,248,3));yield return null;
            Shot("rear-structure",C(100,282,8),C(110,245,5));yield return null;
            Shot("paddock-overview",C(204,334,14),C(204,302,1));yield return null;
            Shot("paddock-walk",C(164,303,1.75f),C(205,304,1));yield return null;
            Shot("rear-plaza",C(170,276,2),C(200,256,2.5f));yield return null;
            Shot("verified-stair",C(281,206,1.65f),C(281.4f,221,2.45f));yield return null;
            Shot("display",hanshin.BoardFocus+new V(-16,5,-34),hanshin.BoardFocus);yield return null;
            HanshinView(1);hanshinClimate.SyncCamera();frames.Draw();var img=frames.Capture();
            File.WriteAllBytes(Path.Combine(folder,prefix+"track.png"),img.EncodeToPNG());Destroy(img);
            for(int k=0;k<4;k++){frames.Draw();var t=frames.Capture();Destroy(t);}
            var times=new List<double>();for(int k=0;k<15;k++){var sw=System.Diagnostics.Stopwatch.StartNew();frames.Draw();var t=frames.Capture();sw.Stop();Destroy(t);times.Add(sw.Elapsed.TotalMilliseconds);}
            times.Sort();Debug.Log($"[HanshinArchitectureAudit] 1440x810 track draw/readback median={times[7]:F2}ms p90={times[13]:F2}ms (not FPS)");
        }
        if(after&&hanshin.Architecture&&CanUseLocalRunnerForProof()){
            ToggleWalk();
            if(walking&&walker!=null&&surface.Snap(SapporoWalkSurface.HanshinCoord(165,272),out feet)){
                V start=feet;heading=yaw=Mathf.Atan2(.95246f,-.30465f)*Mathf.Rad2Deg;ResetWalkLook();walkCursorFree=false;walkRadius=4.5f;pitch=10;
                for(int k=0;k<150;k++){MoveWalk(Vector2.up,1f/60);Place();if(k%30==0)yield return null;}
                Debug.Log($"[HanshinArchitectureAudit] real avatar plaza travel={V.Distance(feet,start):F3}");
                using(var f=new CheckFrames(cam,true)){hanshinClimate.SyncCamera();f.Draw();var t=f.Capture();File.WriteAllBytes(Path.Combine(folder,prefix+"real-avatar-plaza.png"),t.EncodeToPNG());Destroy(t);}
                if(surface.Snap(SapporoWalkSurface.HanshinCoord(281,207.5f),out feet)){
                   start=feet;heading=yaw=Mathf.Atan2(.30465f,.95246f)*Mathf.Rad2Deg;ResetWalkLook();walkCursorFree=false;walkRadius=4.5f;pitch=12;
                   for(int k=0;k<1000;k++){MoveWalk(Vector2.up,1f/60);Place();if(k%60==0)yield return null;}
                   Debug.Log($"[HanshinArchitectureAudit] real avatar stair distance={V.Distance(start,feet):F3} gain={feet.y-start.y:F3}");
                   using(var f=new CheckFrames(cam,true)){hanshinClimate.SyncCamera();f.Draw();var t=f.Capture();File.WriteAllBytes(Path.Combine(folder,prefix+"real-avatar-stair.png"),t.EncodeToPNG());Destroy(t);}
                }
                StopWalk();
            }
        }
        foreach(var c in canvases)if(c)c.enabled=true;
        Close();yield return null;Debug.Log("[HanshinArchitectureAudit] complete "+prefix);Application.Quit(0);
    }
}
