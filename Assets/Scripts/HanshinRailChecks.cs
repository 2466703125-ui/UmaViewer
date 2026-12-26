using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface
{
    internal string RailStartOccupant(V proposed)
    {
        if(!Floor(proposed,out var ground))return "no support";
        var occupied=new Collider[8];
        int count=world.OverlapCapsule(ground+Lower,ground+Upper,Radius,occupied,Walls,QueryTriggerInteraction.Ignore);
        return count>0?occupied[0].name:"clear";
    }

    internal string RailFirstSolid(V p,V d)
    {
        if(world.CapsuleCast(p+Lower,p+Upper,Radius,d,out var hit,1.65f,Walls,QueryTriggerInteraction.Ignore))
            return $"{hit.collider.name} point={hit.point:F4} normal={hit.normal:F4}";
        return "no hit";
    }
}

public sealed partial class CourseScene
{
    // Test-only. Two surveyed locations in each of fence01_H ... fence08_H.
    // Post stations project the contact edge of the measured fence0* mesh
    // onto the horizontal beam axis (converted back to along-beam metres).
    // Use the shank contact height, not a 3D projection of the foot at
    // grade. On a slope those points are several millimetres apart.
    // The A-brace is behind the rail, on the +Cross(up, tangent) side.
    void RailSamples(Action<string,V,V,float> eye,
        List<(string name,V p,V d,float lo,float hi)> blocks)
    {
        var survey=new (int index,float station,bool east,bool brace,float x,float z)[]{
            (19,1.96682f,true,true,-140.2252f,76.5783f),
            (48,2.004596f,true,true,-164.9119f,204.3288f),
            (196,2.008313f,true,true,-414.9942f,13.1845f),
            (314,1.922184f,false,false,-271.4896f,63.5395f),
            (376,2.003019f,false,true,-374.3368f,-154.3942f),
            (484,1.922326f,false,false,-257.1138f,-53.7019f),
            (524,1.926402f,false,true,-89.2858f,-146.3133f),
            (561,2.023676f,false,true,-35.0414f,-200.6115f),
            (752,2.039979f,true,false,150.0568f,-68.6797f),
            (830,1.949556f,false,true,147.7742f,-144.0972f),
            (933,1.977533f,false,true,401.0876f,-72.1091f),
            (1062,1.99048f,false,false,383.7068f,-3.1528f),
            (1099,1.975991f,true,true,339.4535f,49.8604f),
            (1105,1.977397f,true,true,374.7245f,17.7829f),
            (1168,1.981025f,true,true,172.9344f,104.3554f),
            (1267,1.985905f,false,false,233.7626f,83.1631f)
        };
        int before=blocks.Count,grounded=0;
        const float run=1.65f;
        using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject))
        foreach(var s in survey)
        {
            var span=hanshin.WalkRailTops[s.index];
            V a=hanshin.transform.TransformPoint(span.a);
            V b=hanshin.transform.TransformPoint(span.b);
            // Equal V coordinates on a beam have no intrinsic ordering.
            // Reorient both the station origin and the normal to the
            // survey direction before trying either side of the post.
            if((b.x>a.x)!=s.east)(a,b)=(b,a);
            V centre=(a+b)*.5f;
            if(Mathf.Abs(centre.x-s.x)>.035f || Mathf.Abs(centre.z-s.z)>.035f)
                throw new InvalidOperationException($"Rail survey source changed at {s.index}, found {centre:F3}");
            V tangent=(b-a).normalized;
            V normal=V.Cross(V.up,tangent).normalized;

            if(s.index==752||s.index==830)
            {
                // The rejected post (752) and joint (830) approaches both
                // intersect native base03 foliage. Preserve the rejected
                // starting points as separate occupancy checks.
                var hedge=s.index==752 ? new V(152.658f,-.007f,-68.805f)
                                      : new V(151.594f,0,-142.318f);
                bool occupied=!ph.Snap(hedge,out _);
                Debug.Log($"[HanshinRailQA] {s.index:D4} base03 hedge at {hedge:F3} occupied={occupied} collider={ph.RailStartOccupant(hedge)}");
                if(!occupied)Debug.LogError("[HanshinRailQA] Original hedge no longer blocks the control point");
            }
            void Press(string part,V target,int side,float low,float high)
            {
                string id=$"rail-{s.index:D4}-{part}-"+(side>0?"back":"front");
                V start=target+normal*(side*run)-V.up*.848f;
                if(ph.Snap(start,out V at)&&Mathf.Abs(at.y-start.y)<.22f)
                {
                    start=at;
                    grounded++;
                }
                else Debug.LogError($"[HanshinRailQA] Missing approach {id} at {start:F3}");
                // Always submit the named case, including invalid landings.
                blocks.Add((id,start,-side*normal,low,high));
                if(part=="post"&&side>0)
                {
                    V p=start;
                    float first=-1;
                    for(int step=0;step<56;step++)
                    {
                        p=ph.Move(p,-normal*.036f,out bool hit);
                        if(hit&&first<0)first=V.Dot(p-start,-normal);
                    }
                    float across=V.Dot(p-start,tangent);
                    Debug.Log($"[HanshinRailQA] {id} first={first:F4} final={V.Dot(p-start,-normal):F4} lateral={across:F4} firstSolid={ph.RailFirstSolid(start,-normal)}");
                    if(first<low||first>high)
                        Debug.LogError($"[HanshinRailQA] {id} initial contact outside [{low:F3},{high:F3}]");
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                // Independent limits. A 43.75 mm half-beam, 280 mm capsule
                // radius and 18 mm skin give 1.308 m nominal head-on travel.
                Press("beam",centre,side,1.22f,1.40f);
                // 830's a-side joint is flanked by the clipped hedge;
                // retain the original two-sided b joint from the pilot.
                V joint=s.index==830 ? b-tangent*.052f : a+tangent*.052f;
                Press("joint",joint,side,1.215f,1.40f);
                // A diagonal (640 mm footprint) stops the lower sphere sooner
                // than an upright (170-190 mm) or a rail approached face-on.
                V post=a+tangent*s.station;
                if(side<0)Press("post",post,side,1.22f,1.40f);
                else if(s.brace)Press("post",post,side,.785f,1.045f);
                else Press("post",post,side,1.055f,1.275f);
            }
            if(s.index==1168)
                eye("rail-01",a-normal*1.06f-tangent*.78f+V.up*.17f,a-V.up*.055f+tangent*.05f,39f);
            if(s.index==1099)
                eye("rail-02",a-normal*1.22f-tangent*1.48f+V.up*.39f,a+tangent*1.25f,50f);
            if(s.index==524)
                eye("rail-03",a+normal*2.25f+tangent*.28f+V.up*.31f,a+tangent*1.05f-V.up*.27f,48f);
            if(s.index==196)
                eye("rail-04",a+normal*1.46f-tangent*3.65f+V.up*.71f,a+tangent*1.95f-V.up*.23f,40f);
        }
        Debug.Log($"[HanshinRailQA] sections=8 sites={survey.Length} cases={blocks.Count-before} onGround={grounded} cameras=4");
    }
}
