using System.Collections.Generic;
using System;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalker
{
    // Fit the soles once per selected model. Shoes in race dress, tracksuit
    // and school uniform have different lengths and heel heights.
    bool solesReady;
    KawasakiTailContact kawasakiTail;
    void FitKawasakiSteps(SapporoWalkSurface surface,Quaternion frame,V feet,float scale)
    {
        if(!solesReady)
        {
            solesReady=true;
            var mesh=new Mesh();
            var points=new List<V>();
            try
            {
                var samples=new List<V>();
                foreach(var r in Model.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if(!r.enabled || !r.sharedMesh)continue;
                    if(!kawasakiTail && r.name.StartsWith("M_Tail",StringComparison.Ordinal))
                    {
                        r.BakeMesh(mesh,false);
                        mesh.GetVertices(samples);
                        kawasakiTail=KawasakiTailContact.Bind(r,samples,scale);
                    }
                    if(!r.name.StartsWith("M_Body",StringComparison.Ordinal))continue;
                    r.BakeMesh(mesh,false);
                    mesh.GetVertices(samples);
                    var toWorld=r.transform.localToWorldMatrix;
                    foreach(var v in samples)
                    {
                        V p=toWorld.MultiplyPoint3x4(v);
                        if(p.y<feet.y+.20f*scale)points.Add(p);
                    }
                }
                leftSide.MeasureShoe(points,rightSide,scale);
                rightSide.MeasureShoe(points,leftSide,scale);
            }
            finally { UnityEngine.Object.Destroy(mesh); }
        }
        leftSide.FitTread(surface,frame,feet.y,scale);
        rightSide.FitTread(surface,frame,feet.y,scale);
        if(kawasakiTail)kawasakiTail.Fit(surface,feet.y,frame);
    }

    sealed partial class LimbSide
    {
        // Seven cross-sections, each with its lowest point and both edges.
        // Store offsets in bone space, never bake a mesh while running.
        struct SolePoint
        {
            public bool fore;
            public V local;
        }
        SolePoint[] solePoints;

        internal void MeasureShoe(List<V> points,LimbSide other,float scale)
        {
            if(!toe||!ankle||!other.ankle)return;
            V axis=V.ProjectOnPlane(toe.position-ankle.position,V.up).normalized;
            V sideAxis=V.Cross(V.up,axis);
            var scores=new float[21];
            var samples=new V[21];
            for(int i=0;i<scores.Length;i++)scores[i]=float.NegativeInfinity;
            foreach(var p in points)
            {
                V delta=p-ankle.position;
                if(delta.sqrMagnitude>(p-other.ankle.position).sqrMagnitude)continue;
                var rel=delta/scale;
                float d=V.Dot(rel,axis),x=V.Dot(rel,sideAxis);
                if(Mathf.Abs(x)>.095f||d<-.14f||d>.30f||rel.y>.048f)continue;
                int slice=Mathf.Clamp(Mathf.FloorToInt((d+.10f)/.052f),0,6);
                for(int i=0;i<3;i++)
                {
                    int k=slice*3+i;
                    float score=-rel.y+(i-1)*x;
                    if(slice==0)score-=d*2;
                    if(slice==6)score+=d*2;
                    if(score>scores[k]){scores[k]=score;samples[k]=p;}
                }
            }
            var result=new List<SolePoint>(21);
            for(int i=0;i<samples.Length;i++)
            {
                if(float.IsNegativeInfinity(scores[i]))continue;
                V p=samples[i];
                bool front=V.Dot(p-toe.position,axis)>-.012f*scale;
                var anchor=front?toe:ankle;
                result.Add(new SolePoint{fore=front,local=anchor.InverseTransformPoint(p)});
            }
            solePoints=result.ToArray();
        }

        internal void FitTread(SapporoWalkSurface surface,Quaternion frame,float baseY,float scale)
        {
            if(!thigh||!knee||!ankle||!toe||solePoints==null)return;
            var a=ankle.localToWorldMatrix;
            var b=toe.localToWorldMatrix;
            float lift=0;
            foreach(var vertex in solePoints)
            {
                V p=(vertex.fore?b:a).MultiplyPoint3x4(vertex.local);
                lift=Mathf.Max(lift,surface.KawasakiSoleClearance(p,baseY));
            }
            if(lift<.001f)return;
            lift=Mathf.Min(.44f*scale,lift);
            // Preserve the clip's own knee plane and shoe orientation. Reuse
            // the walker's two-link support solver without moving the root.
            var sole=ankle.rotation;
            var upper=(knee.position-thigh.position).normalized;
            var lower=(ankle.position-knee.position).normalized;
            var target=ankle.position+V.up*lift;
            var bend=V.ProjectOnPlane(knee.position-thigh.position,target-thigh.position);
            Support(target,frame,ref upper,ref lower,1,bend);
            Aim(thigh,knee,upper,1);
            Aim(knee,ankle,lower,1);
            ankle.rotation=sole;
        }
    }
}

internal sealed partial class SapporoWalkSurface
{
    internal float KawasakiSoleClearance(V p,float baseY)
    {
        // Restrict contact to nearby floors. Upper floors over the tunnel
        // and shelf-like wall details must never raise a foot.
        // At a downhill jog a trailing heel can still be four 168 mm
        // risers up. Start ABOVE that tread plus the cast radius or PhysX
        // ignores an initial overlap and returns a lower tread instead.
        const float reach=.84f;
        if(disposed||p.y>baseY+reach)return 0;
        var origin=new V(p.x,baseY+reach,p.z);
        // The first stand's 13.2% skew can put one corner on the upper
        // step before the next 52 mm shoe section reaches the nosing.
        // Keep full support through that spacing and feather the rim.
        const float spacing=.052f,radius=.084f;
        if(!world.SphereCast(origin,radius,V.down,out var hit,reach,Floors,QueryTriggerInteraction.Ignore)
            ||hit.point.y<=baseY+.01f)return 0;
        float edge=V.ProjectOnPlane(hit.point-p,V.up).magnitude;
        return Mathf.Max(0,hit.point.y-p.y+.008f)*Mathf.InverseLerp(radius,spacing,edge);
    }
}
