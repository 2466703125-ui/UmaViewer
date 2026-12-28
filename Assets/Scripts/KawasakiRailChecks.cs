using System;
using System.Collections;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene
{
    // rails.csv: name,x,y,z,dx,dz,top. Probe both sides of an accessible
    // beam, centred at ground elevation, with a surveyed world-space top Y.
    // No jump timing, ground height or velocity is injected into the solver.
    IEnumerator KawasakiRails(string root,string dir,Action<string> shot,Action<bool,string> check)
    {
        var bones=walker.Model.GetHumanBones();
        var left=bones.Find(t=>t&&t.name=="Toe_L");
        var right=bones.Find(t=>t&&t.name=="Toe_R");
        if(!left||!right){check(false,"missing animated toes");yield break;}
        using(var file=new StreamWriter(Path.Combine(dir,"jumps.csv")))
        using(var trace=new StreamWriter(Path.Combine(dir,"flight.csv")))
        {
            file.WriteLine("run,sign,stop,drift,requested,takeoff,peak,crossingClearance,landing,after,assisted,invalid,passed");
            trace.WriteLine("run,sign,frame,x,y,z,progress,speed,pressed,airborne,lift,soleY,toeLY,toeRY,headY,radius,mask");
            int tests=0;
            foreach(var row in KawasakiRows(root,"rails"))
            foreach(int sign in new[]{-1,1})
            {
                string name=KawasakiKey(row[0]);
                V anchor=KawasakiPoint(row);
                V approach=new V(KawasakiNumber(row[4]),0,KawasakiNumber(row[5])).normalized*sign;
                float top=KawasakiNumber(row[6]);
                if(approach.sqrMagnitude<.9f||top<=anchor.y)throw new InvalidDataException(name);
                V origin=anchor-approach*2.5f;
                weather=sign<0?0:2;
                hanshinClimate.SetWeather(weather,true);
                if(!surface.Snap(origin,out var start)||V.Distance(start,origin)>.28f)
                {
                    check(false,$"rail {name}/{sign} spawn={origin:F4} "+surface.RailStartOccupant(origin));
                    continue;
                }
                tests++;
                HanshinProofPose(start,approach);
                pace.Shift(0);
                yield return null;
                float Position(V p)=>V.Dot(p-anchor,approach);
                int invalid=0,touch=-1;
                bool ready=false,pressed=false,off=false,assisted=false,crossed=false;
                float stop=0,drift=0,takeoff=0,peak=0,clearance=0,landing=0;
                string first="no hit";
                V rest=start;
                // Held W, including the full approach, run into the rail and
                // push-off. Press Space once, then keep running after touchdown.
                for(int k=-95;k<100;k++)
                {
                    V prev=feet+V.up*walker.Jump.Height,l0=left.position,r0=right.position;
                    if(k==0)
                    {
                        stop=Position(feet);
                        ready=walkSpeed<.05f&&walker.Gait>1.9f&&surface.AtRail(feet,approach);
                        first=surface.RailFirstSolid(feet,approach);
                        pressed=TryWalkJump(Vector2.up);
                    }
                    UpdateWalkLook(false,Vector2.up,KawasakiDt);
                    MoveWalk(Vector2.up,KawasakiDt);
                    var jump=walker.Jump;
                    var sole=feet+V.up*jump.Height;
                    float progress=Position(feet);
                    if(k==-20)rest=feet;
                    if(k>-20&&k<0)drift=Mathf.Max(drift,V.Distance(feet,rest));
                    if(k>=0&&jump.Airborne&&!off){takeoff=progress;off=true;}
                    if(off&&touch<0&&!jump.Airborne){touch=k;landing=progress;}
                    peak=Mathf.Max(peak,jump.Height);
                    assisted|=jump.Pass.Assisted;
                    var head=walker.Model.HeadBone.transform.position;
                    int mask=0;
                    if(!surface.KawasakiBodySweep(prev,sole))mask|=1;
                    if(!jump.Airborne&&(!surface.Snap(feet,out var ground)||Mathf.Abs(feet.y-ground.y)>.12f))mask|=2;
                    if(!surface.WingHeadClear(head))mask|=4;
                    if(!surface.WingViewClear(focus,WalkRotation*V.back,radius))mask|=8;
                    if(!surface.KawasakiToeSweep(l0,left.position))mask|=16;
                    if(!surface.KawasakiToeSweep(r0,right.position))mask|=32;
                    trace.WriteLine(FormattableString.Invariant($"{name},{sign},{k},{feet.x:F5},{feet.y:F5},{feet.z:F5},{progress:F5},{walkSpeed:F5},{k==0&&pressed},{jump.Airborne},{jump.Height:F5},{sole.y:F5},{left.position.y:F5},{right.position.y:F5},{head.y:F5},{radius:F4},{mask}"));
                    if(mask!=0&&++invalid<=2)
                        Debug.Log($"[KawasakiRun] {name}/{sign} jump frame={k} mask={mask} sole={sole:F4} L={left.position:F4} R={right.position:F4} "+surface.TokyoContact(sole,approach));
                    if(!crossed&&jump.Airborne&&progress>=0&&Position(prev)<0)
                    {
                        crossed=true;
                        float t=Mathf.InverseLerp(Position(prev),progress,0);
                        clearance=Mathf.Lerp(prev.y,sole.y,t)-top;
                        var saved=(focus,yaw,pitch,radius);
                        focus=sole+V.up*.55f;yaw=heading+75;pitch=10;radius=4.8f;
                        shot($"flight-{name}-{sign}");
                        (focus,yaw,pitch,radius)=saved;
                        Place();
                    }
                    if(touch>=0&&k>=touch+16)break;
                }
                float end=Position(feet);
                bool ok=ready&&stop<-.2f&&stop>-.85f&&drift<.025f&&pressed&&off&&takeoff<0&&crossed&&
                        clearance>0&&touch>=0&&landing>.30f&&end>landing+.6f&&invalid==0;
                file.WriteLine(FormattableString.Invariant($"{name},{sign},{stop:F5},{drift:F5},{pressed},{takeoff:F5},{peak:F5},{clearance:F5},{landing:F5},{end:F5},{assisted},{invalid},{ok}"));
                check(ok,$"rail {name}/{sign} from={start:F3} yaw={heading:F2} ready={ready} stop={stop:F3} drift={drift:F4} takeoff={takeoff:F3} peak={peak:F3} clearance={clearance:F3} landing={landing:F3} exit={end:F3} invalid={invalid} {first}");
                if(!ok)shot($"rail-fault-{name}-{sign}");
                yield return null;
            }
            check(tests>0,"rail approaches="+tests);
        }
    }
}

internal sealed partial class SapporoWalkSurface
{
    internal bool KawasakiBodySweep(V from,V to)=>SweepClear(from,to,Walls);
    // Track the animated toe bones separately. This is a small probe at each
    // bone, not an assertion that every vertex of every costume is clear.
    internal bool KawasakiToeSweep(V from,V to)
    {
        V delta=to-from;
        float length=delta.magnitude;
        const float toe=.025f;
        return world.OverlapCapsule(to,to,toe,overlap,Walls,QueryTriggerInteraction.Ignore)==0&&
               (length<.00001f||!world.SphereCast(from,toe,delta/length,out _,length,Walls,QueryTriggerInteraction.Ignore));
    }
}
