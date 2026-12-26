using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

// Only the continuous top edge of the service rail is a support. The original
// fence mesh remains responsible for the sides, legs and access openings.
internal sealed partial class SapporoDetail
{
    internal readonly List<(V a,V b)> fenceTops=new List<(V,V)>();

    void CollectServiceRails(int[] indices,V[] points,Vector2[] uv,Matrix4x4 local)
    {
        for(int i=0;i<indices.Length;i+=3)
        {
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            if(uv[a].y<uv[c].y) (a,c)=(c,a);
            if(uv[b].y<uv[c].y) (b,c)=(c,b);
            // One of the two faces sharing each top edge of the diamond.
            if(Mathf.Abs(uv[a].y-.4798f)>.001f || Mathf.Abs(uv[b].y-.4798f)>.001f ||
                Mathf.Abs(uv[c].y-.4677f)>.001f || uv[c].x>=(uv[a].x+uv[b].x)*.5f) continue;
            fenceTops.Add((local.MultiplyPoint3x4(points[a]),local.MultiplyPoint3x4(points[b])));
        }
    }
}

internal sealed partial class SapporoWalkSurface
{
    // A shoe can balance on a tube even though its sloping faces would not
    // pass the normal floor test. Index finite segments, never an infinite line.
    readonly Dictionary<Vector2Int,List<(V a,V b,bool course)>> tops=new Dictionary<Vector2Int,List<(V,V,bool)>>();
    static Vector2Int TopCell(V p)=>new Vector2Int(Mathf.FloorToInt(p.x/4),Mathf.FloorToInt(p.z/4));

    void IndexRailTops(SapporoDetail details)
    {
        void Add(V a,V b,bool course)
        {
            a=details.transform.TransformPoint(a);
            b=details.transform.TransformPoint(b);
            var min=TopCell(V.Min(a,b)-V.one*.12f);
            var max=TopCell(V.Max(a,b)+V.one*.12f);
            for(int x=min.x;x<=max.x;x++)
            for(int z=min.y;z<=max.y;z++)
            {
                var cell=new Vector2Int(x,z);
                if(!tops.TryGetValue(cell,out var list)) tops.Add(cell,list=new List<(V,V,bool)>());
                list.Add((a,b,course));
            }
        }
        foreach(var span in details.rails)
        {
            V crown=V.up*(Mathf.Max(.088f,span.radius+.012f)*Mathf.Sin(3*Mathf.PI/7)-.057f);
            Add(span.a+crown,span.b+crown,true);
        }
        foreach(var span in details.fenceTops) Add(span.a,span.b,false);
    }

    bool RailTop(V p,float tolerance,out V point,out V axis,out bool course)
    {
        point=axis=V.zero;
        course=false;
        if(!tops.TryGetValue(TopCell(p),out var list)) return false;
        float best=tolerance*tolerance;
        foreach(var edge in list)
        {
            V line=edge.b-edge.a,offset=p-edge.a;
            line.y=offset.y=0;
            float length=line.sqrMagnitude;
            if(length<1e-7f) continue;
            float t=Mathf.Clamp01(V.Dot(offset,line)/length);
            float gap=(offset-line*t).sqrMagnitude;
            if(gap>=best) continue;
            best=gap;
            point=V.Lerp(edge.a,edge.b,t);
            axis=line.normalized;
            course=edge.course;
        }
        return axis!=V.zero;
    }

    bool Platform(V p,out V point)
    {
        bool found=world.Raycast(new V(p.x,1.6f,p.z),V.down,out var hit,2,Platforms,QueryTriggerInteraction.Ignore);
        point=hit.point;
        return found && hit.normal.y>.85f;
    }

    bool OnTop(V p,out V point,out V axis)
    {
        if(RailTop(p,.026f,out point,out axis,out _) && Mathf.Abs(point.y-p.y)<.05f) return true;
        axis=V.zero;
        return Platform(p,out point) && Mathf.Abs(point.y-p.y)<.05f;
    }

    // A planned jump uses a moving reference plane for the camera and IK.
    // The physical sole still follows the original parabola until it strikes
    // the higher or lower surface. A step off an edge has no upward impulse.
    internal struct Landing
    {
        public V Start,End;
        public float Begin,Seconds,Wait;
        public bool Drop;
        public bool Planned=>Seconds>0;
        public float Rise=>End.y-Start.y;
        public float Lift(float time)
        {
            float t=time-Begin;
            return Rise*(Drop ? Mathf.Pow(Mathf.Clamp01((t-Wait)/(Seconds-Wait)),2) :
                Mathf.SmoothStep(0,1,t/Seconds));
        }
        public V At(float time)
        {
            float t=time-Begin;
            float u=Drop ? Mathf.Clamp01(t/Seconds) : Mathf.SmoothStep(0,1,(t-Wait)/(Seconds-Wait));
            V p=V.Lerp(Start,End,u);
            p.y=Start.y+Lift(time);
            return p;
        }
    }

    bool PlanLanding(V start,V end,ref SapporoWalker.JumpState jump,bool drop=false,float speed=0)
    {
        if(!Clear(end,Walls)) return false;
        var trial=jump;
        if(!trial.LandAt(start,end,drop,speed)) return false;
        var path=trial.Landing;
        int count=Mathf.CeilToInt(Mathf.Max(path.Seconds*60,(end-start).magnitude/.06f));
        V body=start+V.up*trial.Height;
        for(int i=1;i<=count;i++)
        {
            float t=path.Seconds*i/count;
            V next=path.At(path.Begin+t)+V.up*trial.HeightAt(t);
            if(!SweepClear(body,next,Walls,drop?0:.063f)) return false;
            body=next;
        }
        jump=trial;
        return true;
    }

    // Prefer a full vault when there is a clear exit on a running lane.
    // A short direction tap can choose the white pipe even at an open exit.
    bool TryTop(V feet,V dir,float reach,bool preferVault,ref SapporoWalker.JumpState jump)
    {
        if(!world.CapsuleCast(feet+Lower,feet+Upper,Radius,dir,out var hit,reach,Walls,
            QueryTriggerInteraction.Ignore)) return false;
        V inward=V.ProjectOnPlane(-hit.normal,V.up).normalized;
        float approach=V.Dot(dir,inward);
        if(approach<.42f) return false;
        V edge=feet+dir*hit.distance+inward*Radius;
        if(hit.collider.gameObject.layer==PlatformLayer)
        {
            // Land far enough inside a lip to support both shoes. A narrow
            // bench may have a back, so check the room above each candidate.
            for(float depth=.33f;depth>.02f;depth-=.05f)
            {
                V p=edge+dir*(depth/approach);
                if(Platform(p,out var top) && top.y>feet.y+.08f && PlanLanding(feet,top,ref jump)) return true;
            }
            return false;
        }
        if(!RailTop(edge,.119f,out var crown,out _,out bool course) || (course && preferVault)) return false;
        // Do not strand the runner on a pipe against a closed building
        // after a rejected forward vault. Keep other top landings.
        if(hanshinCollision&&course&&world.CapsuleCast(feet+Lower,feet+Upper,Radius,dir,out var barrier,
                hit.distance+1.28f,1<<WallLayer,QueryTriggerInteraction.Ignore)&&barrier.point.y>feet.y+.32f)return false;
        return PlanLanding(feet,crown,ref jump);
    }

    bool FromTop(V feet,V dir,bool forward,ref SapporoWalker.JumpState jump)
    {
        if(!OnTop(feet,out _,out var axis)) return false;
        float along=V.Dot(dir,axis);
        float distance=jump.Speed*jump.Duration;
        if(!forward && distance<.08f) return PlanLanding(feet,feet,ref jump);
        if(Mathf.Abs(along)>.92f && distance>.08f &&
            RailTop(feet+axis*(distance*along),.08f,out var onLine,out _,out _) &&
            PlanLanding(feet,onLine,ref jump)) return true;

        // Find an actual adjacent top before looking for the ground below it.
        // Don't leap over a higher wall to find a target on its far side.
        float reach=Mathf.Clamp(distance,1.55f,4f);
        if(forward && distance<1.55f)
        for(float d=.27f;d<=reach;d+=.045f)
        {
            V sample=feet+dir*d;
            if(RailTop(sample,.053f,out var rail,out _,out _) && Mathf.Abs(rail.y-feet.y)>.08f &&
                PlanLanding(feet,rail,ref jump)) return true;
            if(Platform(sample,out var bed) && Mathf.Abs(bed.y-feet.y)>.08f)
            {
                if(Platform(sample+dir*.29f,out var inside) && Mathf.Abs(inside.y-bed.y)<.05f) bed=inside;
                if(PlanLanding(feet,bed,ref jump)) return true;
            }
        }
        for(float d=reach;d>.31f;d-=.06f)
        {
            V p=feet+dir*d;
            if(Platform(p,out var top) && PlanLanding(feet,top,ref jump)) return true;
            if(Floor(p,out var ground) && !Platform(p,out _) && PlanLanding(feet,ground,ref jump)) return true;
        }
        return PlanLanding(feet,feet,ref jump);
    }

    internal V MoveGround(V feet,V step,float dt,ref SapporoWalker.JumpState jump,out bool hitWall,bool runningJump,bool pivoting,float desiredSpeed=0)
    {
        if(!OnTop(feet,out _,out var axis)){
            // Limit compensation to continued input against the same solid face.
            // No stored momentum across releases, teleports, jumps or rail crossings.
            bool drive=hanshinCollision&&!jump.Active&&desiredSpeed>0;
            V along=drive&&(lastSlideEnd-feet).sqrMagnitude<.000004f?lastSlideVelocity:V.zero;
            V moved=Move(feet,step,out hitWall,runningJump,along,drive?desiredSpeed*dt:0);
            if(hanshinCollision){
                lastSlideEnd=moved;
                lastSlideVelocity=drive&&hitWall?V.ProjectOnPlane(moved-feet,V.up).normalized:V.zero;
            }
            if(hanshinCollision&&hitWall&&!jump.Active&&step.sqrMagnitude>.0000001f&&TryHanshinDrop(moved,step,dt,ref jump,out var dropped)){hitWall=false;return dropped;}
            return moved;
        }
        hitWall=false;
        float length=step.magnitude;
        // Turn in place before the first lateral stride. Without this the
        // first few degrees of a turn can start a drop in the old direction.
        // A held direction can already advance along a supported top while
        // absorbing the landing. Only stepping off needs to wait for balance.
        if(length<.00001f || (axis!=V.zero && pivoting)) return feet;
        V dir=step/length;
        V p=Slide(feet,step,ref hitWall,runningJump);
        if(axis==V.zero)
        {
            if(Platform(p,out var top) && Mathf.Abs(top.y-feet.y)<.05f && Clear(top,Walls)) return top;
        }
        else if(Mathf.Abs(V.Dot(dir,axis))>.90f && RailTop(p,Mathf.Min(.09f,length*.48f+.0001f),
            out var rail,out _,out _) && Mathf.Abs(rail.y-feet.y)<.06f && Clear(rail,Walls)) return rail;

        // Finish the push on its support. After release the airborne solver
        // checks the entire new path, including the approach to the next top.
        if(jump.Active || hitWall) { hitWall=true; return feet; }
        float speed=length/dt;
        for(float d=.38f;d<.97f;d+=.035f)
        {
            V target=feet+dir*d;
            if(Platform(target,out var low) && low.y<feet.y-.07f &&
                PlanLanding(feet,low,ref jump,true,speed)) return jump.Landing.At(dt);
            if(!Platform(target,out _) && Floor(target,out var ground) && ground.y<feet.y-.07f &&
                PlanLanding(feet,ground,ref jump,true,speed)) return jump.Landing.At(dt);
        }
        hitWall=true;
        return feet;
    }
}
