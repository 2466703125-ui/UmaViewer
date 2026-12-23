using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

// Static queries in a private physics scene. Nothing here changes the course
// prefab, the active scene, global physics settings or the viewer's pick rays.
internal sealed class SapporoWalkSurface : IDisposable
{
    const int FloorLayer=0, WallLayer=1, RailLayer=2;
    const int Floors=1<<FloorLayer, Solid=1<<WallLayer, Walls=Solid|(1<<RailLayer);
    const float Radius=.32f, Skin=.018f, MaxStep=.24f, MinRailApproach=.42f;
    // A held jog can take a diagonal step across a rail. A nearly parallel
    // runner, or a walk from rest, should not be pulled sideways into a vault.
    const float MinJogApproach=.17f, MinCrossing=.60f;
    static readonly V Lower=V.up*(Radius+.085f), Upper=V.up*(1.76f-Radius);
    // Relative to the tangent, ignore grazing noise under ~4 degrees.
    const float MinSideAim=.075f, MaxSideApproach=.46f;
    static int serial;
    readonly Scene scene;
    readonly PhysicsScene world;
    readonly Collider[] overlap=new Collider[1];
    bool disposed;

    public SapporoWalkSurface(SapporoDetail details,GameObject finish,GameObject stalls)
    {
        if(!details) throw new ArgumentNullException(nameof(details));
        scene=SceneManager.CreateScene("Sapporo walk "+(++serial),
            new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        try
        {
            world=scene.GetPhysicsScene();
            int ground=0,rails=0,buildings=0;
            // Use the same six surveyed meshes as TrackSurface, including the
            // chutes and underpasses. The original fences include the access
            // lanes, support legs and actual openings in the running rails.
            foreach(Transform part in details.transform.parent)
            {
                if(!part.name.StartsWith("pfb_env_race10001_0000_",StringComparison.Ordinal)) continue;
                foreach(var filter in part.GetComponentsInChildren<MeshFilter>(true))
                {
                    string id=filter.name;
                    bool rail=id.StartsWith("fence0",StringComparison.Ordinal);
                    bool floor=id=="base_lm00" || id=="base_lm01" || id=="turf_lm00" ||
                        id=="turf_lm01" || id=="dirt_lm00" || id=="dirt_lm01";
                    if(floor) ground++;
                    else if(id=="base01" || id=="base02" || id=="base03" || id=="base04") buildings++;
                    else if(rail) rails++;
                    else continue;
                    var mesh=filter.sharedMesh;
                    if(!mesh) throw new InvalidOperationException("Missing Sapporo walk mesh "+id);
                    var node=Node(id,filter.transform,floor?FloorLayer:rail?RailLayer:WallLayer);
                    node.AddComponent<MeshCollider>().sharedMesh=mesh;
                }
            }
            if(ground!=6 || buildings!=4 || rails==0)
                throw new InvalidOperationException($"Incomplete Sapporo walk geometry {ground}/{buildings}/{rails}");
            var props=Node("Course fittings",details.transform,WallLayer);
            details.AddWalkTrees(props);
            SapporoStudy.AddWalkFittings(props,Node("Plaza paving",details.transform,FloorLayer));
            AddGate(finish);
            AddGate(stalls);
            Debug.Log($"[WalkSurface] ground={ground} buildings={buildings} fences={rails}");
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    void AddGate(GameObject gate)
    {
        if(!gate) return;
        foreach(var filter in gate.GetComponentsInChildren<MeshFilter>())
        {
            var mesh=filter.sharedMesh;
            if(!mesh || !filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled) continue;
            if(renderer.bounds.min.y>2.5f || renderer.bounds.size.y<.12f) continue;
            Node(filter.name,filter.transform,WallLayer).AddComponent<MeshCollider>().sharedMesh=mesh;
        }
    }

    GameObject Node(string name,Transform source,int layer)
    {
        var node=new GameObject(name) {layer=layer};
        SceneManager.MoveGameObjectToScene(node,scene);
        node.transform.SetPositionAndRotation(source.position,source.rotation);
        node.transform.localScale=source.lossyScale;
        return node;
    }

    bool Floor(V proposed,out V feet)
    {
        feet=proposed;
        // The surveyed range is -3.0 to +0.4 m. A roof or canopy cannot
        // become a landing surface because it lives on the obstacle layer.
        if(disposed || !world.Raycast(new V(proposed.x,2,proposed.z),V.down,out var hit,6,
            Floors,QueryTriggerInteraction.Ignore) || hit.normal.y<.8f) return false;
        feet=hit.point;
        return true;
    }

    bool Clear(V feet,int mask,float sole=0)
    {
        return world.OverlapCapsule(feet+Lower-V.up*sole,feet+Upper,Radius,overlap,mask,QueryTriggerInteraction.Ignore)==0;
    }

    public bool Snap(V proposed,out V feet)
    {
        return Floor(proposed,out feet) && Clear(feet,Walls);
    }

    V Slide(V feet,V remaining,ref bool hitWall,bool runningJump)
    {
        // The second cast catches the adjacent wall after rounding a corner.
        for(int pass=0;pass<2;pass++)
        {
            float length=remaining.magnitude;
            if(length<.00001f) break;
            V direction=remaining/length;
            if(!world.CapsuleCast(feet+Lower,feet+Upper,Radius,direction,out var hit,
                length+Skin,Walls,QueryTriggerInteraction.Ignore)) return feet+remaining;
            hitWall=true;
            float travel=Mathf.Clamp(hit.distance-Skin,0,length);
            feet+=direction*travel;
            V normal=hit.normal;
            normal.y=0;
            if(normal.sqrMagnitude<.0001f) break;
            remaining=V.ProjectOnPlane(direction*(length-travel),normal);
            // The incoming speed already reflects the slide. Reapplying
            // the projection at every substep brakes faster at high fps.
            if(runningJump && pass==0 && travel<=Skin && hit.collider.gameObject.layer==RailLayer &&
                -V.Dot(direction,normal.normalized)<=MaxSideApproach)
                remaining=remaining.normalized*(length-travel);
        }
        return feet;
    }

    bool Land(V previous,V candidate,out V next)
    {
        return Snap(candidate,out next) && Mathf.Abs(next.y-previous.y)<=MaxStep;
    }

    public V Move(V feet,V horizontalStep)=>Move(feet,horizontalStep,out _);

    public V Move(V feet,V horizontalStep,out bool hitWall,bool runningJump=false)
    {
        hitWall=false;
        if(disposed) return feet;
        horizontalStep.y=0;
        // Short substeps keep the capsule on the local grade, even if a frame
        // stalls. A missing triangle at the outside boundary stops that step.
        int count=Mathf.CeilToInt(horizontalStep.magnitude/.25f);
        if(count==0) return feet;
        V step=horizontalStep/count;
        for(int i=0;i<count;i++)
        {
            V candidate=Slide(feet,step,ref hitWall,runningJump);
            if(!Land(feet,candidate,out var next))
            {
                // At the edge of the floor retain the supported component.
                V delta=candidate-feet;
                if(!Land(feet,feet+V.right*delta.x,out next) &&
                   !Land(feet,feet+V.forward*delta.z,out next)) break;
            }
            if((next-feet).sqrMagnitude<1e-10f) break;
            feet=next;
        }
        return feet;
    }

    // feet always denotes the terrain reference used by IK, shadow and camera.
    // A passage is a short, pre-swept part of the current jump. The query
    // scene is static. Hold its bearing only until there is room to stand again.
    internal struct RailPass
    {
        public V Start,Direction,EntryVelocity,Offset;
        public float Length,Seconds,Elapsed,ExitSpeed;
        public bool Assisted,Steered;
        public bool Active=>Elapsed<Seconds;
        public V At(float t)
        {
            float u=Mathf.Clamp01(t/Seconds);
            // Hermite tangents carry the slide into the jump, then return to
            // the requested heading. Only the middle of the arc bends across.
            float blend=Assisted?Mathf.SmoothStep(0,1,u):u;
            return Start+Direction*(Length*blend+ExitSpeed*Seconds*u*u*(u-1))+
                Offset*blend+EntryVelocity*(Seconds*u*(1-u)*(1-u));
        }
    }

    bool SweepClear(V start,V end,int mask,float sole=0)
    {
        V delta=end-start;
        float length=delta.magnitude;
        return Clear(end,mask,sole) && (length<.00001f ||
            !world.CapsuleCast(start+Lower-V.up*sole,start+Upper,Radius,delta/length,out _,length,mask,QueryTriggerInteraction.Ignore));
    }

    bool CheckArc(RailPass path,in SapporoWalker.JumpState jump)
    {
        // Include the soles and a small margin when checking the lower cap.
        const float sole=.12f;
        V ground=path.Start,body=ground+V.up*jump.Height;
        if(!Clear(body,Walls,sole)) return false;
        int n=Mathf.CeilToInt(Mathf.Max(path.Seconds*60,path.Length/.09f));
        for(int i=1;i<=n;i++)
        {
            float t=path.Seconds*i/n;
            if(!Floor(path.At(t),out var next) || Mathf.Abs(next.y-ground.y)>MaxStep ||
                !SweepClear(ground,next,Solid)) return false;
            V raised=next+V.up*jump.HeightAt(t);
            if(!SweepClear(body,raised,Walls,sole)) return false;
            ground=next;
            body=raised;
        }
        return Clear(ground,Walls);
    }

    bool HitRail(V feet,V dir,float reach,out RaycastHit hit)=>
        world.CapsuleCast(feet+Lower,feet+Upper,Radius,dir,out hit,reach,Walls,QueryTriggerInteraction.Ignore) &&
        hit.collider.gameObject.layer==RailLayer;

    internal bool AtRail(V feet,V dir)=>!disposed && HitRail(feet,dir,2*Skin,out _);

    bool TryPass(V feet,V dir,float dt,bool forward,ref SapporoWalker.JumpState jump,out V slide)
    {
        float speed=jump.Speed,remaining=-jump.After;
        slide=dir*speed;
        // Standing/walking with forward intent can push off near a rail.
        // On open ground Space alone stays vertical. Runs keep their momentum.
        bool jog=jump.RailJog && !jump.Pass.Assisted;
        bool assist=forward && (jog ? jump.BeforeApex : jump.Progress<.37f && jump.Run<.7f && speed<4.5f);
        float reach=assist?1.35f:speed*dt+Skin;
        if((!assist && speed<.01f) || !HitRail(feet,dir,reach,out var hit)) return false;
        V crossing=dir;
        if(jog)
        {
            V inward=V.ProjectOnPlane(-hit.normal,V.up).normalized;
            float approach=V.Dot(dir,inward);
            V along=V.ProjectOnPlane(dir,inward).normalized;
            // Until the soles clear the top, slide at the actual entry speed.
            // Projecting the same heading every frame would brake exponentially.
            if(hit.distance<=2*Skin) slide=along*speed;
            if(!assist || approach<MinJogApproach) return false;
            // Bound the across-rail component of the chord, not the yaw or
            // landing velocity. Reject it if the full capsule sweep fails.
            if(approach<MinCrossing)
                crossing=inward*MinCrossing+along*Mathf.Sqrt(1-MinCrossing*MinCrossing);
        }
        else if(assist && V.Dot(dir,hit.normal)>-MinRailApproach) return false;

        // Walk the footprint past the real posts, including the long, sloped
        // braces. The end must accommodate the whole capsule on the far side.
        float margin=assist?.44f:.32f;
        float limit=Mathf.Min(hit.distance+2.25f,remaining*(assist?5.35f:speed));
        float first=hit.distance+2*Radius;
        for(float d=first;d+margin<=limit;d+=.08f)
        {
            if(!Snap(feet+crossing*d,out _) || !Snap(feet+crossing*(d+margin),out _)) continue;
            var plan=new RailPass { Start=feet,Direction=dir,Length=d+margin,
                Seconds=assist?remaining:(d+margin)/speed,Assisted=assist };
            if(jog)
            {
                plan.Offset=(crossing-dir)*plan.Length;
                plan.EntryVelocity=slide;
                plan.ExitSpeed=SapporoWalker.Jog;
                // Shorten the push when we already have speed along the rail.
                plan.Seconds=Mathf.Min(remaining,1.5f*plan.Length/(plan.ExitSpeed+.5f*speed));
            }
            if(!CheckArc(plan,jump)) return false;
            jump.Pass=plan;
            return true;
        }
        return false;
    }

    // A runner who turns towards a side rail during ascent needs a safe
    // landing before the current velocity would hit the rail on the descent.
    bool TrySidePass(V feet,V dir,V wish,ref SapporoWalker.JumpState jump)
    {
        float u=jump.Progress,speed=jump.Speed;
        if(wish==V.zero || speed<=SapporoWalker.Jog || jump.RailJog || jump.Pass.Seconds>0 ||
            u<.18f || !jump.BeforeApex) return false;
        // Find the rail beside the runner even when a shallow aim would
        // intersect it several metres ahead.
        V side=V.Cross(V.up,dir);
        if(!HitRail(feet,side,.60f,out var hit) && !HitRail(feet,-side,.60f,out hit)) return false;
        V inward=V.ProjectOnPlane(-hit.normal,V.up).normalized;
        float aim=V.Dot(wish,inward),approach=V.Dot(dir,inward);
        if(aim<MinSideAim || approach<0 || approach>MaxSideApproach) return false;
        V along=V.ProjectOnPlane(dir,inward).normalized;
        float gap=hit.distance*Mathf.Abs(V.Dot(side,inward));
        if(gap>.50f) return false;
        // Finish the crossing before touchdown. Trade some distance along
        // the rail for lateral travel, keeping both endpoint speeds unchanged.
        float time=(.86f-u)*jump.Duration;
        float length=speed*time;
        float across=gap+2*Radius+.65f;
        if(across>.55f*length) return false;
        V chord=along*Mathf.Sqrt(length*length-across*across)+inward*across;
        float exit=Mathf.Min(aim,across/length);
        V heading=along*Mathf.Sqrt(1-exit*exit)+inward*exit;
        var plan=new RailPass { Start=feet,Direction=heading,Length=length,Seconds=time,
            Offset=chord-heading*length,EntryVelocity=dir*speed,ExitSpeed=speed,Assisted=true,Steered=true };
        if(!CheckArc(plan,jump)) return false;
        jump.Pass=plan;
        return true;
    }

    public V MoveAir(V feet,V direction,float dt,bool forward,V wish,ref SapporoWalker.JumpState jump,out bool hitWall)
    {
        hitWall=false;
        if(disposed) return feet;
        if(!jump.Pass.Active && !TrySidePass(feet,direction,wish,ref jump) &&
            !TryPass(feet,direction,dt,forward,ref jump,out var slide))
            return Move(feet,slide*dt,out hitWall,wish!=V.zero && jump.BeforeApex);
        ref var pass=ref jump.Pass;
        float used=Mathf.Min(dt,pass.Seconds-pass.Elapsed);
        pass.Elapsed=Mathf.Min(pass.Seconds,pass.Elapsed+used);
        // The exact same terrain queries remain valid throughout this static
        // chord. Never teleport to the exit or add the vertical offset twice.
        if(!Floor(pass.At(pass.Elapsed),out var next)) return feet;
        if(pass.Active || (pass.Assisted && pass.ExitSpeed==0)) return next;
        float exit=pass.Assisted?pass.ExitSpeed:jump.Speed;
        return Move(next,pass.Direction*(exit*(dt-used)),out hitWall);
    }

    public float CameraDistance(V pivot,V backDirection,float desiredDistance)
    {
        if(disposed || desiredDistance<=0 || backDirection.sqrMagnitude<1e-8f) return 0;
        // Leave room for the corners of the near clip plane, including on
        // steep downward camera orbits next to a pitch change or a low rail.
        if(world.SphereCast(pivot,.18f,backDirection.normalized,out var hit,desiredDistance,
            Floors|Walls,QueryTriggerInteraction.Ignore))
            return Mathf.Max(0,hit.distance-.04f);
        return desiredDistance;
    }

    public void Dispose()
    {
        if(disposed) return;
        disposed=true;
        if(scene.IsValid() && scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
    }
}

internal sealed partial class SapporoDetail
{
    internal void AddWalkTrees(GameObject props)
    {
        foreach(var tree in sprites)
        {
            if(!tree) continue;
            var trunk=props.AddComponent<CapsuleCollider>();
            trunk.center=transform.InverseTransformPoint(tree.transform.position)+V.up*2;
            trunk.radius=Mathf.Clamp(tree.bounds.size.y*.017f,.15f,.38f);
            trunk.height=4;
        }
        foreach(var tip in bushes)
        {
            var bush=props.AddComponent<SphereCollider>();
            bush.center=tip-V.up*(tip.y*.48f);
            bush.radius=Mathf.Clamp(tip.y*.62f,.78f,1.26f);
        }
    }
}

internal sealed partial class SapporoStudy
{
    // The additional render meshes are uploaded without CPU copies. Match
    // their physical footprints, omitting flowers, leaves and surface decals.
    internal static void AddWalkFittings(GameObject props,GameObject paving)
    {
        void Box(V center,float width,float height,float depth)
        {
            var box=props.AddComponent<BoxCollider>();
            box.center=center;
            box.size=new V(width,height,depth);
        }
        foreach(var apron in Aprons)
        {
            var pad=paving.AddComponent<BoxCollider>();
            pad.center=new V(apron.x,.003f,apron.y);
            pad.size=new V(apron.z*2,.03f,apron.w*2);
        }
        foreach(var tree in AvenueTrees)
        {
            Box(tree+V.up*.12f,1.98f,.24f,1.98f);
            Box(tree+V.up*2,.39f,4,.39f);
        }
        foreach(var tree in new[]{new V(-95.9f,0,-12.78f),new V(-88.23f,0,-19.77f),new V(-90.2f,0,-20.9f)})
            Box(tree+V.up*2,.35f,4,.35f);
        foreach(var shelter in Shelters)
            Box(new V(shelter.x,.39f,shelter.z),2.13f,.78f,2.13f);
        foreach(float x in new[]{92,106,122,130,138})
            Box(new V(x,.46f,138.86f),2.44f,.92f,.74f);
        for(int i=0;i<3;i++)
        {
            Box(new V(91+7.6f*i,.24f,128),5.98f,.48f,1.98f);
            Box(new V(123.5f+6.5f*i,.24f,140.55f),5.98f,.48f,1.98f);
        }
        for(int i=0;i<7;i++)
            Box(i<4?new V(88+i*7.6f,2.32f,126.45f):new V(121+(i-4)*8,2.32f,134.44f),.22f,4.64f,.22f);
        Box(new V(29.1f,.24f,117.17f),72,.48f,.92f);
    }
}
