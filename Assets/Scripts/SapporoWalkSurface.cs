using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

// Static queries in a private physics scene. Nothing here changes the course
// prefab, the active scene, global physics settings or the viewer's pick rays.
internal sealed partial class SapporoWalkSurface : IDisposable
{
    const int FloorLayer=0, WallLayer=1, RailLayer=2, PlatformLayer=3;
    const int Floors=1<<FloorLayer, Platforms=1<<PlatformLayer;
    const int BushLayer=4;
    const int Solid=(1<<WallLayer)|(1<<BushLayer)|Platforms, Walls=Solid|(1<<RailLayer);
    const float Skin=.018f, MaxStep=.24f, MinRailApproach=.42f;
    bool hanshinCollision;
    float hanshinRadius=.28f,hanshinHeight=1.76f;
    float Radius=>hanshinCollision?hanshinRadius:.32f;
    // A held jog can take a diagonal step across a rail. A nearly parallel
    // runner, or a walk from rest, should not be pulled sideways into a vault.
    const float MinJogApproach=.17f, MinCrossing=.60f;
    V Lower=>V.up*(Radius+.085f);
    V Upper=>V.up*((hanshinCollision?hanshinHeight:1.76f)-Radius);
    // Relative to the tangent, ignore grazing noise under ~4 degrees.
    const float MinSideAim=.075f, MaxSideApproach=.46f;
    static int serial;
    readonly Scene scene;
    readonly PhysicsScene world;
    readonly Collider[] overlap=new Collider[1];
    readonly List<Mesh> ownedMeshes=new List<Mesh>();
    bool disposed;

    Mesh Own(Mesh mesh)
    {
        ownedMeshes.Add(mesh);
        return mesh;
    }

    public SapporoWalkSurface(SapporoDetail details,GameObject finish,GameObject stalls)
    {
        if(!details) throw new ArgumentNullException(nameof(details));
        scene=SceneManager.CreateScene("Sapporo walk "+(++serial),
            new CreateSceneParameters(LocalPhysicsMode.Physics3D));
        try
        {
            var timer=System.Diagnostics.Stopwatch.StartNew();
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
                    if(id=="base04") { AddStand(filter,details); continue; }
                    var node=Node(id,filter.transform,floor?FloorLayer:rail?RailLayer:WallLayer);
                    node.AddComponent<MeshCollider>().sharedMesh=mesh;
                }
            }
            if(ground!=6 || buildings!=4 || rails==0)
                throw new InvalidOperationException($"Incomplete Sapporo walk geometry {ground}/{buildings}/{rails}");
            var props=Node("Course fittings",details.transform,WallLayer);
            var study=details.GetComponentInChildren<SapporoStudy>();
            var running=Node("Running rails",study.transform,RailLayer);
            foreach(var mesh in study.walkRails) running.AddComponent<MeshCollider>().sharedMesh=mesh;
            details.AddFenceFrames(props);
            details.AddWalkPlants(props);
            study.AddWalkFittings(props,Node("Plaza paving",details.transform,FloorLayer),
                Node("Standable fittings",details.transform,PlatformLayer));
            IndexRailTops(details);
            AddGate(finish);
            AddGate(stalls);
            Debug.Log($"[WalkSurface] ground={ground} buildings={buildings} fences={rails} " +
                $"railSectors={study.walkRails.Count} build={timer.ElapsedMilliseconds}ms");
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
            // Include lintels within reach of the head at the jump apex.
            if(renderer.bounds.min.y>3.2f || renderer.bounds.size.y<.12f) continue;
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

    internal float MudFactorAt(V feet)
    {
        if(disposed || !world.Raycast(feet+V.up*.22f,V.down,out var hit,.54f,Floors|Platforms,QueryTriggerInteraction.Ignore)) return 0;
        string id=hit.collider.gameObject.name;
        return id.StartsWith("dirt_",StringComparison.Ordinal)?1f:
            id.StartsWith("turf_",StringComparison.Ordinal)?.38f:0;
    }

    bool Floor(V proposed,out V feet)
    {
        feet=proposed;
        if(hanshinCollision)return HanshinFloor(proposed,out feet,false);
        // Follow the current stair flight up to the stands. A runner in the
        // passage underneath must never be lifted onto the upper landing.
        float origin=Mathf.Max(2,proposed.y+.4f);
        if(disposed || !world.Raycast(new V(proposed.x,origin,proposed.z),V.down,out var hit,origin+4,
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
        if(!disposed && OnTop(proposed,out feet,out _)) return Clear(feet,Walls);
        if(!Floor(proposed,out feet))return false;
        if(Clear(feet,Walls))return true;
        return hanshinCollision && HanshinTread(proposed,feet,out feet);
    }

    V lastSlideEnd,lastSlideVelocity;
    V Slide(V feet,V remaining,ref bool hitWall,bool runningJump,V along=default,float targetDistance=0)
    {
        // The second cast catches the adjacent wall after rounding a corner.
        int limit=hanshinCollision?4:2;
        for(int pass=0;pass<limit;pass++)
        {
            float length=remaining.magnitude;
            if(length<.00001f) break;
            V direction=remaining/length;
            if(!world.CapsuleCast(feet+Lower,feet+Upper,Radius,direction,out var hit,
                length+Skin,Walls,QueryTriggerInteraction.Ignore)) return feet+remaining;
            hitWall=true;
            if(hit.collider.gameObject.layer==RailLayer)limit=2;
            float travel=Mathf.Clamp(hit.distance-Skin,0,length);
            feet+=direction*travel;
            V normal=hit.normal;
            normal.y=0;
            if(normal.sqrMagnitude<.0001f) break;
            // Ignore a residual tangent within two degrees of a head-on
            // push into a stand wall. Never damp an intentional strafe,
            // a jump, or contact with a track rail.
            if(hanshinCollision&&!runningJump&&hit.collider.gameObject.layer==WallLayer&&
               -V.Dot(direction,normal.normalized)>.99939f&&
               (along.sqrMagnitude<.0001f||-V.Dot(along.normalized,normal.normalized)>.99939f))break;
            remaining=V.ProjectOnPlane(direction*(length-travel),normal);
            // Last step's measured speed has already lost its wall-normal
            // component. Project the desired speed once and cap travel by
            // the accelerated request. Reprojecting the measured speed every
            // frame used to cause a frame-rate dependent stop against walls.
            if(pass==0&&targetDistance>length&&travel<=Skin&&(hit.collider.gameObject.layer==WallLayer||hit.collider.gameObject.layer==BushLayer)&&
               V.Dot(along,remaining.normalized)>.98f&&remaining.magnitude>(length-travel)*.12f)
                remaining=remaining.normalized*Mathf.Min(length-travel,remaining.magnitude*targetDistance/length);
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
        if(hanshinCollision)return HanshinLand(previous,candidate,out next);
        return Snap(candidate,out next) && Mathf.Abs(next.y-previous.y)<=MaxStep;
    }

    public V Move(V feet,V horizontalStep)=>Move(feet,horizontalStep,out _);

    public V Move(V feet,V horizontalStep,out bool hitWall,bool runningJump=false,V along=default,float targetDistance=0)
    {
        hitWall=false;
        if(disposed) return feet;
        horizontalStep.y=0;
        // Short substeps keep the capsule on the local grade, even if a frame
        // stalls. A missing triangle at the outside boundary stops that step.
        // Keep at least two samples per normal tread in the multi-level stand.
        // A stride can cross a lip even when both endpoints are well supported.
        // Keep the original approach cadence on the racecourse. Smaller
        // strides are needed under the stand, on the station route and in
        // multi-level galleries. Also test the end of travel at the boundary.
        bool stairs=hanshinCollision&&Mathf.Max(V.Dot(feet,HanshinCoord(0,1)),
            V.Dot(feet+horizontalStep,HanshinCoord(0,1)))>203;
        int count=Mathf.CeilToInt(horizontalStep.magnitude/(stairs ? .155f : .25f));
        if(count==0) return feet;
        V step=horizontalStep/count;
        for(int i=0;i<count;i++)
        {
            bool collided=false;
            V candidate=Slide(feet,step,ref collided,runningJump,along,targetDistance/count);
            if(hanshinCollision&&collided&&HanshinStepUp(feet,step,out var stepped)){feet=stepped;continue;}
            hitWall|=collided;
            if(!Land(feet,candidate,out var next))
            {
                // Keep the supported component at a ledge. Refine the stop
                // to within 2 mm instead of losing the entire 25 cm substep.
                hitWall=true;
                V delta=candidate-feet;
                next=feet;
                if(Mathf.Abs(delta.x)>.00001f && Land(feet,feet+V.right*delta.x,out var x) &&
                   (!hanshinCollision||SweepClear(feet,x,Walls))) next=x;
                if(Mathf.Abs(delta.z)>.00001f && Land(feet,feet+V.forward*delta.z,out var z) &&
                    (z-feet).sqrMagnitude>(next-feet).sqrMagnitude && (!hanshinCollision||SweepClear(feet,z,Walls))) next=z;
                V limit=candidate;
                for(int k=0;k<7;k++)
                {
                    V mid=(next+limit)*.5f;
                    if(Land(feet,mid,out var supported)&&(!hanshinCollision||SweepClear(feet,supported,Walls))) next=supported;
                    else limit=mid;
                }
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
        public bool Assisted,Steered,GapBridge,OverBrush;
        public float BridgeEndY,PlantFraction;
        public bool Active=>Elapsed<Seconds;
        public V At(float t)
        {
            float u=Mathf.Clamp01(t/Seconds);
            // Push vertically before extending over the rail. Continuous
            // velocity and position at liftoff and at the landing.
            if(OverBrush){
                float hold=PlantFraction>0?PlantFraction:.12f;
                float f=Mathf.Clamp01((u-hold)/(1-hold));
                return Start+(Direction*Length+Offset)*Mathf.SmoothStep(0,1,f);
            }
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

    bool CheckArc(RailPass path,in SapporoWalker.JumpState jump,bool lowObstacle=false)
    {
        // Include the soles and a small margin when checking the lower cap.
        const float sole=.12f;
        V ground=path.Start,body=ground+V.up*jump.Height;
        if(!Clear(body,Walls,sole)){if(hanshinAudit)DescribeHanshinBlock(body,body,Walls,sole,"takeoff");return false;}
        // Assisted crossings still require a free strip behind the rail.
        // Ordinary jumps may clear low scenery, but never skip a running rail.
        int protectedLayer=lowObstacle?1<<RailLayer:Solid;
        int n=Mathf.CeilToInt(Mathf.Max(path.Seconds*60,path.Length/.09f));
        for(int i=1;i<=n;i++)
        {
            float t=path.Seconds*i/n;
            V target=path.At(t);
            target.y=ground.y;
            if(!Floor(target,out var next)){hanshinGapFailure=hanshinCollision;if(hanshinAudit)lastHanshinArc=$"missing support at {target:F3}";return false;}
            if(Mathf.Abs(next.y-ground.y)>MaxStep){hanshinGapFailure=hanshinCollision;if(hanshinAudit)lastHanshinArc=$"abrupt ground {ground:F3} to {next:F3}";return false;}
            if(!SweepClear(ground,next,protectedLayer)){if(hanshinAudit)DescribeHanshinBlock(ground,next,protectedLayer,0,"protected ground");return false;}
            V raised=next+V.up*jump.HeightAt(t);
            if(!SweepClear(body,raised,Walls,sole)){if(hanshinAudit)DescribeHanshinBlock(body,raised,Walls,sole,"raised sweep");return false;}
            ground=next;
            body=raised;
        }
        // A thin mesh can appear empty on the inside. Sweep all the way
        // down so that the exit cannot sit inside a closed planter or bench.
        bool clear=SweepClear(body,ground,Walls);if(!clear&&hanshinAudit)DescribeHanshinBlock(body,ground,Walls,0,"landing");return clear;
    }

    bool TryClearLow(V feet,V dir,float distance,ref SapporoWalker.JumpState jump)
    {
        // No boost or steering. Only release the ground footprint for the
        // shortest segment the runner can really clear at takeoff speed.
        float speed=jump.Speed,limit=-jump.After*speed;
        for(float d=distance+2*Radius+Skin;d<=limit;d+=.08f)
        {
            if(!Snap(feet+dir*d,out var exit)) continue;
            float seconds=d/speed;
            if(!SweepClear(exit+V.up*jump.HeightAt(seconds),exit,Walls)) continue;
            var path=new RailPass {Start=feet,Direction=dir,Length=d,Seconds=seconds};
            if(!ValidatedHanshinArc(ref path,jump,true)){if(hanshinCollision)continue;return false;}
            jump.Pass=path;
            return true;
        }
        return false;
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
        if((!assist && speed<.01f) || !world.CapsuleCast(feet+Lower,feet+Upper,Radius,dir,
            out var hit,reach,Walls,QueryTriggerInteraction.Ignore)) return false;
        if(hit.collider.gameObject.layer!=RailLayer){
            if(hanshinCollision&&assist&&hit.collider.gameObject.layer==BushLayer&&TryPlantingVault(feet,dir,ref jump))return true;
            if(hanshinCollision&&assist&&TryHanshinLowAssist(feet,dir,hit.distance,ref jump))return true;
            return speed>.01f && hit.distance<=speed*dt+Skin && TryClearLow(feet,dir,hit.distance,ref jump);
        }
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
            if(!ValidatedHanshinArc(ref plan,jump,false)){if(hanshinCollision)continue;return false;}
            jump.Pass=plan;
            return true;
        }
        return hanshinCollision&&assist&&TryPlantingVault(feet,dir,ref jump);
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
        // A capsule grazing a tube joint can return a skewed edge normal.
        // Use the local span for steering, keeping the actual hit and sweep.
        if(RailTop(hit.point,.12f,out var crown,out var axis,out bool course) && course &&
            Mathf.Abs(hit.point.y-crown.y)<.20f)
        {
            V normal=V.Cross(V.up,axis);
            inward=V.Dot(normal,crown-feet)<0 ? -normal : normal;
        }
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
        if(!ValidatedHanshinArc(ref plan,jump,false)) return false;
        jump.Pass=plan;
        return true;
    }

    internal bool Headroom(V feet,float rise)
    {
        return rise<=0 || !world.SphereCast(feet+Upper,Radius,V.up,out _,rise+Skin,Walls,
            QueryTriggerInteraction.Ignore);
    }

    public V MoveAir(V feet,V direction,float dt,bool forward,V wish,ref SapporoWalker.JumpState jump,out bool hitWall)
    {
        hitWall=false;
        if(disposed) return feet;
        if(jump.Landing.Planned) return jump.Landing.At(jump.TimeInAir+dt);
        if(yodoVault && forward && jump.AimTop && jump.Pass.Seconds==0 && jump.Progress<.04f)
            TryYodoVault(feet,direction,ref jump);
        if(yodoTable && AimYodoTable(feet,direction,ref jump))return jump.Landing.At(jump.TimeInAir+dt);
        bool top=jump.AimTop && !jump.FastRun && jump.BeforeApex && jump.Pass.Seconds==0;
        float reach=Mathf.Max(.14f,jump.Speed*dt+Skin);
        if(jump.Pass.Seconds==0 && jump.BeforeApex &&
            (FromTop(feet,direction,forward || jump.AimTop,ref jump) ||
             (top && jump.Speed<2 && TryTop(feet,direction,reach,forward,ref jump))))
            return jump.Landing.At(jump.TimeInAir+dt);
        if(!jump.Pass.Active && !TrySidePass(feet,direction,wish,ref jump) &&
            !TryPass(feet,direction,dt,forward,ref jump,out var slide))
        {
            // A normal assisted vault may only become clear late in the
            // ascent. Keep testing it before committing to a blocked crest.
            if(top && jump.Progress>=.42f && TryTop(feet,direction,reach,false,ref jump))
                return jump.Landing.At(jump.TimeInAir+dt);
            V moved=Move(feet,slide*dt,out hitWall,wish!=V.zero && jump.BeforeApex);
            if(Headroom(moved,jump.RemainingHeight)) return moved;
            hitWall=true;
            return feet;
        }
        ref var pass=ref jump.Pass;
        float used=Mathf.Min(dt,pass.Seconds-pass.Elapsed);
        pass.Elapsed=Mathf.Min(pass.Seconds,pass.Elapsed+used);
        // The exact same terrain queries remain valid throughout this static
        // chord. Never teleport to the exit or add the vertical offset twice.
        V target=pass.At(pass.Elapsed);
        V next;
        if(hanshinCollision&&(pass.GapBridge||pass.OverBrush)){
            target.y=Mathf.Lerp(pass.Start.y,pass.BridgeEndY,Mathf.Clamp01(pass.Elapsed/pass.Seconds));
            next=target; // airborne only, endpoints were pre-swept and snapped
        }else{
            target.y=feet.y;
            if(!Floor(target,out next))return feet;
        }
        if(pass.Active || (pass.Assisted && pass.ExitSpeed==0)) return next;
        float exit=pass.Assisted?pass.ExitSpeed:jump.Speed;
        return Move(next,pass.Direction*(exit*(dt-used)),out hitWall);
    }

    public float CameraDistance(V pivot,V backDirection,float desiredDistance)
    {
        if(disposed || desiredDistance<=0 || backDirection.sqrMagnitude<1e-8f) return 0;
        // Leave room for the corners of the near clip plane, including on
        // steep downward camera orbits next to a pitch change or a low rail.
        // At full boom extension include the setback in the query. Otherwise
        // the last four centimetres can repeatedly pop in and out of range.
        const float setback=.04f;
        float reach=hanshinCollision?desiredDistance+setback:desiredDistance;
        if(world.SphereCast(pivot,.18f,backDirection.normalized,out var hit,reach,
            Floors|Walls,QueryTriggerInteraction.Ignore))
            return Mathf.Clamp(hit.distance-setback,0,desiredDistance);
        return desiredDistance;
    }

    public void Dispose()
    {
        if(disposed) return;
        disposed=true;
        if(scene.IsValid() && scene.isLoaded) SceneManager.UnloadSceneAsync(scene);
        foreach(var mesh in ownedMeshes) if(mesh) UnityEngine.Object.Destroy(mesh);
        ownedMeshes.Clear();
    }
}
