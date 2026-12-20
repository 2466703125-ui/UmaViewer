using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

// Static queries in a private physics scene. Nothing here changes the course
// prefab, the active scene, global physics settings or the viewer's pick rays.
internal sealed class SapporoWalkSurface : IDisposable
{
    const int FloorLayer=0, WallLayer=1;
    const int Floors=1<<FloorLayer, Walls=1<<WallLayer;
    const float Radius=.32f, Skin=.018f, MaxStep=.24f;
    static readonly V Lower=V.up*(Radius+.085f), Upper=V.up*(1.76f-Radius);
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
                    bool floor=id=="base_lm00" || id=="base_lm01" || id=="turf_lm00" ||
                        id=="turf_lm01" || id=="dirt_lm00" || id=="dirt_lm01";
                    if(floor) ground++;
                    else if(id=="base01" || id=="base02" || id=="base03" || id=="base04") buildings++;
                    else if(id.StartsWith("fence0",StringComparison.Ordinal)) rails++;
                    else continue;
                    var mesh=filter.sharedMesh;
                    if(!mesh) throw new InvalidOperationException("Missing Sapporo walk mesh "+id);
                    var node=Node(id,filter.transform,floor?FloorLayer:WallLayer);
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

    public bool Snap(V proposed,out V feet)
    {
        feet=proposed;
        // The surveyed range is -3.0 to +0.4 m. A roof or canopy cannot
        // become a landing surface because it lives on the obstacle layer.
        if(disposed || !world.Raycast(new V(proposed.x,2,proposed.z),V.down,out var hit,6,
            Floors,QueryTriggerInteraction.Ignore) || hit.normal.y<.8f) return false;
        feet=hit.point;
        return world.OverlapCapsule(feet+Lower,feet+Upper,Radius,overlap,Walls,QueryTriggerInteraction.Ignore)==0;
    }

    V Slide(V feet,V remaining)
    {
        // The second cast catches the adjacent wall after rounding a corner.
        for(int pass=0;pass<2;pass++)
        {
            float length=remaining.magnitude;
            if(length<.00001f) break;
            V direction=remaining/length;
            if(!world.CapsuleCast(feet+Lower,feet+Upper,Radius,direction,out var hit,
                length+Skin,Walls,QueryTriggerInteraction.Ignore)) return feet+remaining;
            float travel=Mathf.Clamp(hit.distance-Skin,0,length);
            feet+=direction*travel;
            V normal=hit.normal;
            normal.y=0;
            if(normal.sqrMagnitude<.0001f) break;
            remaining=V.ProjectOnPlane(direction*(length-travel),normal);
        }
        return feet;
    }

    bool Land(V previous,V candidate,out V next)
    {
        return Snap(candidate,out next) && Mathf.Abs(next.y-previous.y)<=MaxStep;
    }

    public V Move(V feet,V horizontalStep)
    {
        if(disposed) return feet;
        horizontalStep.y=0;
        // Short substeps keep the capsule on the local grade, even if a frame
        // stalls. A missing triangle at the outside boundary stops that step.
        int count=Mathf.CeilToInt(horizontalStep.magnitude/.25f);
        if(count==0) return feet;
        V step=horizontalStep/count;
        for(int i=0;i<count;i++)
        {
            V candidate=Slide(feet,step);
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
