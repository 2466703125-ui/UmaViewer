using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoStudy
{
    const int OutsideCars=57, Cars=110, Birds=8;
    const float Asphalt=-.09f;
    // The vertex colour alpha byte indexes a pose in each of two static batches.
    // Keep Cars + Birds within the 128 entries in Traffic.shader.
    readonly Vector4[] trafficPose=new Vector4[Cars+Birds],trafficState=new Vector4[Cars+Birds];
    static readonly int TrafficPoseId=Shader.PropertyToID("_TrafficPose");
    static readonly int TrafficStateId=Shader.PropertyToID("_TrafficState");
    GameObject traffic;
    Material vehicles,headlights;
    float lastTrafficTime=float.NaN;
    internal int TrafficCount=>traffic && traffic.activeInHierarchy ? Cars : 0;
    internal V TrafficPoint=>TrafficCount>0 ? traffic.transform.TransformPoint(
        new V(trafficPose[0].x,Asphalt+.79f,trafficPose[0].y)) : V.zero;

    // City.shader's ring is 11 x 6 blocks, centred at (-76,-39). Run two
    // concentric left-hand lanes. Mirroring X reverses the inner lane.
    // A time coordinate in cruise metres slows continuously on each approach.
    void Drive(int id,float seconds)
    {
        const float turn=8.25f,width=968-2*turn,depth=558-2*turn;
        const float ramp=38,slow=.43f,extra=ramp*(1-slow)*.5f;
        bool outside=id<OutsideCars;
        int index=outside?id:id-OutsideCars;
        float radius=turn+(outside?2.55f:-2.55f);
        float arc=radius*(PI*.5f)/slow;
        float horizontal=width+2*extra+arc,vertical=depth+2*extra+arc;
        float half=horizontal+vertical;
        float cruise=outside?10.35f:9.65f;
        float t=seconds-11.6f;
        // Bounded offsets allow pairs and gaps without passing or collisions.
        float phase=.56f*t+id*3.71f;
        float start=width*.5f+extra+index*(2*half/(outside?OutsideCars:Cars-OutsideCars))
                    +11*Sin(index*2.17f)+(outside?0:-9);
        float run=start+cruise*t+2.65f*Sin(phase)+1.8f*Sin(t*.24f+id);
        float d=Repeat(run,2*half);
        float reverse=d>=half?-1:1;
        if(reverse<0) d-=half;
        bool side=d>=horizontal;
        if(side) d-=horizontal;
        float length=side?depth:width;
        float end=length+2*extra;
        Vector2 along=side?Vector2.down:Vector2.right;
        Vector2 outward=side?Vector2.right:Vector2.up;
        Vector2 centre=new Vector2(width*.5f,side?-depth*.5f:depth*.5f);
        Vector2 p,dir;
        float brake=0,travel;
        if(d<end)
        {
            float edge=Min(d,end-d);
            float path=edge<ramp?edge*(slow+(1-slow)*.5f*edge/ramp):edge-extra;
            travel=d<end*.5f?path:length-path;
            p=centre+outward*radius-along*(length-travel);
            dir=along;
            brake=SmoothStep(0,1,InverseLerp(end-ramp,end-ramp+4,d))*
                (1-SmoothStep(0,1,InverseLerp(end-7,end,d)));
        }
        else
        {
            float angle=(d-end)*slow/radius;
            float c=Cos(angle),s=Sin(angle);
            p=centre+radius*(outward*c+along*s);
            dir=along*c-outward*s;
            travel=length+radius*angle;
        }
        if(side) travel+=width+arc*slow;
        if(reverse<0) travel+=width+depth+2*arc*slow;
        p*=reverse;
        dir*=reverse;
        if(!outside) {p.x=-p.x;dir.x=-dir.x;}
        trafficPose[id]=new Vector4(p.x-76,p.y-39,dir.x,dir.y);
        // Brake on corner entry and during the strongest part of a deceleration.
        float decel=Sin(phase)+.125f*Sin(.24f*t+id);
        brake=Max(brake,SmoothStep(0,.87f,InverseLerp(.78f,1.04f,decel)));
        trafficState[id]=new Vector4(brake,Repeat(travel/.31f,2*PI),Asphalt,0);
    }

    void Fly(int id,float seconds)
    {
        int i=id-Cars;
        float t=seconds*.083f-i*.038f;
        float offset=(i%2==0?1:-1)*i*2.2f;
        float x=Sin(t),z=Cos(t);
        Vector2 tangent=new Vector2(114*z,-78*x).normalized;
        trafficPose[id]=new Vector4(-39+x*(114+offset),43+z*(78+offset),tangent.x,tangent.y);
        float flap=Sin(seconds*(13.8f+i*.26f)+i)*Clamp01(1.15f+Sin(seconds*1.17f+i));
        trafficState[id]=new Vector4(0,0,48+i*.46f+3*Sin(t*4+i),flap);
    }

    internal void UpdateTraffic(float seconds,bool active)
    {
        if(!active || !district)
        {
            if(traffic && traffic.activeSelf) traffic.SetActive(false);
            return;
        }
        if(!traffic) BuildTraffic();
        if(!traffic.activeSelf) traffic.SetActive(true);
        if(lastTrafficTime==seconds) return;
        lastTrafficTime=seconds;
        for(int i=0;i<Cars;i++) Drive(i,seconds);
        for(int i=Cars;i<Cars+Birds;i++) Fly(i,seconds);
        void Upload(Material m)
        {
            m.SetVectorArray(TrafficPoseId,trafficPose);
            m.SetVectorArray(TrafficStateId,trafficState);
        }
        Upload(vehicles);
        Upload(headlights);
    }

    void BuildTraffic()
    {
        var shader=SummerShader("Traffic");
        traffic=new GameObject("Sapporo • ring road and birds");
        traffic.transform.SetParent(district.transform,false);
        vehicles=new Material(shader);
        headlights=new Material(shader) {renderQueue=3031};
        headlights.SetFloat("_WriteDepth",0);
        owned.Add(vehicles);
        owned.Add(headlights);
        void Batch(string label,Material mat)
        {
            var renderer=Flush(traffic,label,mat);
            renderer.localBounds=new Bounds(new V(-76,29,-39),new V(1004,68,596));
            renderer.allowOcclusionWhenDynamic=false;
            renderer.motionVectorGenerationMode=MotionVectorGenerationMode.Camera;
        }
        // Follow CityParking's finishes and proportions, adding a tapered
        // greenhouse, shoulder crease, wheel hubs, glazing and lamp lenses.
        var paint=new[]{0xd8d7ce,0x777e86,0xb2b6b8,0x3c536a,0x9d4e42,0x343c42,0xe1e1da,0x225269,0x94856e};
        var random=new System.Random(1903);
        var lengths=new float[Cars];
        void Tag(int first,int id,int kind,float axle=0)
        {
            for(int i=first;i<points.Count;i++)
            {
                var c=colors[i]; c.a=(byte)id; colors[i]=c;
                coords[i]=new Vector2(kind,axle);
            }
        }
        void Quad(V a,V b,V c,V d,int tint)
        {
            int n=points.Count;
            var color=RGB(tint);
            Push(a,V.up,color); Push(b,V.up,color); Push(c,V.up,color); Push(d,V.up,color);
            Tri(n,n+1,n+2); Tri(n,n+2,n+3);
        }
        for(int id=0;id<Cars;id++)
        {
            bool van=random.Next(4)==0;
            int color=paint[random.Next(paint.Length)];
            float h=van?1.76f:1.43f;
            float l=lengths[id]=(van?2.21f:1.89f)+.24f*(float)random.NextDouble();
            float rear=van?-.88f*l:-.7f*l,front=.57f*l;
            int first=points.Count;
            Slab(0,.33f,0,1.63f,.19f,2*l-.27f,0x25292b);
            Slab(0,.55f,0,1.74f,.405f,2*l, color);
            Slab(0,.808f,-.026f,1.69f,.13f,2*l-.116f,color);
            Slab(0,.48f,l+.006f,.98f,.164f,.023f,0x24292f);
            for(int s=-1;s<=1;s+=2)
            {
                Slab(0,.492f,s*(l+.024f),.338f,.157f,.026f,0xe7e6d7);
                Slab(s*.616f,.673f,l+.012f,.364f,.141f,.045f,0xe7eff2);
                Slab(s*.648f,.667f,-l-.011f,.32f,.158f,.041f,0x93191c);
                Slab(s*.857f,.782f,0,.021f,.043f,2*l-.24f,0x5d6264);
                Slab(s*.897f,1.017f,front-.38f,.181f,.112f,.205f,color);
                Slab(s*.765f,(h+.83f)*.5f,-.156f,.119f,h-.79f,.104f,0x21292f);
                Slab(s*.864f,.718f,.21f,.027f,.032f,.178f,0xbdbab5);
            }
            float a=rear+(van?.09f:.4f),b=front-.56f;
            Slab(0,h-.055f,(a+b)*.5f,1.46f,.112f,b-a,color);
            Tag(first,id,0);
            first=points.Count;
            for(int s=-1;s<=1;s+=2)
            {
                float z=s>0?front:rear,top=s>0?b:a;
                Quad(new V(-.802f,.86f,z),new V(.802f,.86f,z),new V(.727f,h-.104f,top),
                    new V(-.727f,h-.104f,top),0x253d4b);
                Quad(new V(s*.802f,.86f,rear),new V(s*.802f,.86f,front),new V(s*.727f,h-.104f,b),
                    new V(s*.727f,h-.104f,a),0x203849);
            }
            Tag(first,id,1);
            for(int s=-1;s<=1;s+=2)
            for(int axle=-1;axle<=1;axle+=2)
            {
                float z=axle*l*.617f;
                V wheel=new V(0,.31f,z);
                first=points.Count;
                Tube(wheel+s*.733f*V.right,wheel+s*.905f*V.right,.31f,.31f,12,0x191c21);
                Tag(first,id,0);
                first=points.Count;
                Tube(wheel+s*.906f*V.right,wheel+s*.92f*V.right,.183f,.183f,10,0xadb3b4);
                Tag(first,id,2,z);
            }
        }
        for(int id=Cars;id<Cars+Birds;id++)
        {
            int first=points.Count;
            Tube(new V(0,0,-.27f),new V(0,0,.27f),.036f,.071f,5,0x414349);
            for(int s=-1;s<=1;s+=2)
            {
                V shoulder=new V(.41f*s,.12f,.02f);
                Quad(new V(0,0,-.16f),new V(0,0,.165f),shoulder+V.forward*.11f,shoulder-V.forward*.11f,0x747574);
                Quad(shoulder-V.forward*.11f,shoulder+V.forward*.11f,
                    new V(.83f*s,.065f,-.135f),new V(.77f*s,.065f,-.16f),0x373a42);
            }
            Tag(first,id,3);
        }
        Batch("Street traffic and valley birds",vehicles);

        // Premultiplied shadows and additive lights share one depth-tested
        // draw after the atmosphere and before rain. No per-car Light objects.
        void Patch(int id,V p,float x,float z,int kind,int tint)
        {
            int n=points.Count;
            var color=RGB(tint); color.a=(byte)id;
            for(int j=0;j<4;j++)
            {
                int u=j==0 || j==3?-1:1,v=j<2?-1:1;
                Push(p+new V(u*x,0,v*z),new V(u,v,0),color,kind);
            }
            Tri(n,n+1,n+2); Tri(n,n+2,n+3);
        }
        for(int i=0;i<Cars;i++)
        {
            float l=lengths[i];
            Patch(i,V.up*.024f,1.26f,l+.35f,4,0);
            Patch(i,new V(0,.034f,l+3.8f),2.45f,4.64f,7,0xffe4a9);
            for(int s=-1;s<=1;s+=2)
            {
                Patch(i,new V(s*.648f,.667f,-l-.043f),0,0,5,0xff2211);
                Patch(i,new V(s*.616f,.673f,l+.044f),0,0,6,0xffedcd);
            }
        }
        Batch("Street tyre shadows and running lights",headlights);
    }
}
