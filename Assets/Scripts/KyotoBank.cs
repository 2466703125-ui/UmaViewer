using UnityEngine;
using V=UnityEngine.Vector3;

// The ninth obstacle has a load-bearing top unlike a brush fence.
// Query the actual exported triangles, including the fall of the turf.
internal sealed partial class SapporoWalkSurface {
    MeshCollider yodoTable;
    bool OnYodoTable(V p,out V top){
        var bounds=yodoTable.bounds;
        top=default;
        p.y=bounds.max.y+.06f;
        if(!yodoTable.Raycast(new Ray(p,V.down),out var hit,bounds.size.y+.12f))return false;
        top=hit.point;return true;
    }
    bool AimYodoTable(V start,V dir,ref SapporoWalker.JumpState jump){
        if(!jump.AimTop || !jump.BeforeApex || jump.Pass.Seconds>0 || jump.Speed<.1f ||
           start.y>yodoTable.bounds.max.y-.25f || yodoTable.bounds.SqrDistance(start)>181f)return false;
        // Sample at the descending intersection of the physical jump arc
        // and the elevated surface. PlanLanding sweeps the entire capsule.
        float reach=jump.Speed*(-jump.After);
        for(float d=reach*.82f; d>=.32f; d-=.15f){
            var p=start+dir*d;
            if(!OnYodoTable(p,out var end)||end.y<=start.y+.20f||
               !OnYodoTable(p-dir*(Radius+.025f),out _))continue;
            if(PlanLanding(start,end,ref jump))return true;
        }
        return false;
    }
}
