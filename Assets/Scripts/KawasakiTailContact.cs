using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

// Local to the active Kawasaki walker. The spring simulation owns the
// chain. Only turn its lower end away from a higher tread while in contact.
// UmaContainerCharacter runs its spring LateUpdate at 10000.
[DefaultExecutionOrder(10100)]
internal sealed class KawasakiTailContact : MonoBehaviour
{
    Transform joint,tip;
    V localTip;
    Quaternion original,applied;
    bool bent;
    float side=1,lift;
    V lastContact;
    V across;
    SapporoWalkSurface surface;
    float baseY;

    internal static KawasakiTailContact Bind(SkinnedMeshRenderer skin,List<V> vertices,float scale)
    {
        if(vertices.Count==0)return null;
        var matrix=skin.transform.localToWorldMatrix;
        V end=matrix.MultiplyPoint3x4(vertices[0]);
        foreach(var v in vertices)
        {
            var p=matrix.MultiplyPoint3x4(v);
            if(p.y<end.y)end=p;
        }
        // Tail lengths and joint counts vary. Measure the end once in
        // the closest deforming bone's space, without assuming a rig ID.
        Transform tip=null;
        float best=float.MaxValue;
        foreach(var bone in skin.bones)
        {
            if(!bone || bone.name.IndexOf("Tail",StringComparison.OrdinalIgnoreCase)<0)continue;
            float dist=(bone.position-end).sqrMagnitude;
            if(dist<best){best=dist;tip=bone;}
        }
        if(!tip)return null;
        Transform pivot=tip;
        while(pivot && (pivot.position-end).magnitude<.23f*scale)pivot=pivot.parent;
        if(!pivot || pivot.name.IndexOf("Tail",StringComparison.OrdinalIgnoreCase)<0 ||
           (pivot.position-end).magnitude>.46f*scale)return null;
        var c=skin.gameObject.AddComponent<KawasakiTailContact>();
        c.joint=pivot;
        c.tip=tip;
        c.localTip=tip.InverseTransformPoint(end);
        Debug.Log($"[KawasakiWalk] tail joint={pivot.name} end={tip.name} span={V.Distance(pivot.position,end):F3}");
        return c;
    }

    internal void ResetPose()
    {
        // Never feed last frame's correction back into a spring, or
        // undo a newer rotation already written by the character.
        if(bent && joint && Quaternion.Angle(joint.localRotation,applied)<.05f)
            joint.localRotation=original;
        bent=false;
        surface=null;
    }

    internal void Fit(SapporoWalkSurface ground,float height,Quaternion frame)
    {
        across=V.ProjectOnPlane(frame*V.right,V.up).normalized;
        surface=ground;
        baseY=height;
        Resolve(true);
    }

    void LateUpdate()
    {
        if(surface==null)return;
        var ground=surface;
        ResetPose();
        surface=ground;
        Resolve(false);
    }

    void OnDisable()=>ResetPose();

    void Resolve(bool advance)
    {
        if(!tip||!joint)return;
        V p=tip.TransformPoint(localTip);
        if((lastContact-p).sqrMagnitude>1)lift=0;
        lastContact=p;
        // Release over several poses. Keep a consistent side while
        // touching the tread so the tip does not flip across the legs.
        bool touching=lift>0;
        float needed=surface.KawasakiTailClearance(p,baseY);
        lift=Mathf.Max(needed,advance?lift-Mathf.Min(.05f,1.45f*Time.deltaTime):lift);
        if(lift<=0)return;
        V segment=p-joint.position;
        if(segment.y>-.04f)return;
        // Deflect to the side the tail is already swinging toward.
        // Keep its length and fore/aft position, avoiding the next riser.
        float x=V.Dot(segment,across);
        if(!touching)side=x<0?-1:1;
        float y=Mathf.Min(-.018f,segment.y+lift);
        float nextX=side*Mathf.Sqrt(Mathf.Max(0,x*x+segment.y*segment.y-y*y));
        V target=segment+V.up*(y-segment.y)+across*(nextX-x);
        original=joint.localRotation;
        joint.rotation=Quaternion.FromToRotation(segment,target)*joint.rotation;
        applied=joint.localRotation;
        bent=true;
    }
}

internal sealed partial class SapporoWalkSurface
{
    internal float KawasakiTailClearance(V p,float baseY)
    {
        if(disposed||p.y>baseY+.62f)return 0;
        var start=new V(p.x,baseY+.74f,p.z);
        if(!world.SphereCast(start,.035f,V.down,out var hit,.74f,Floors,QueryTriggerInteraction.Ignore)
            ||hit.point.y<baseY+.055f)return 0;
        return Mathf.Max(0,hit.point.y+.018f-p.y);
    }
}
