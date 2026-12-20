// The ray march and EdgeOfScreenFade adapt ScreenSpaceReflection.hlsl from
// jiaozi158/UnitySSReflectionURP (MIT, copyright 2023 jiaozi158).
// See Assets/ThirdParty/Sapporo/ScreenSpaceReflection.LICENSE.txt.
// The course renders forward. Project through its camera basis and trace its
// opaque depth, with no G-buffer, previous-frame history or reflection camera.
float4 _Plaza,_East,_Terrace;
float _ReflectionSteps;

float EdgeOfScreenFade(float2 screenUV)
{
    float2 coordCS=screenUV*2-1;
    float2 t=saturate((1-abs(coordCS))/.15);
    t=t*t*(3-2*t);
    return t.x*t.y;
}

float4 reflectedObject(float3 from,float3 ray,float z,out float travel)
{
    travel=0;
    float3 direction=float3(dot(ray,_Right)/dot(_Right,_Right),
                            dot(ray,_Up)/dot(_Up,_Up),dot(ray,_Forward));
    float2 origin=float2(dot(from,_Right)/dot(_Right,_Right),dot(from,_Up)/dot(_Up,_Up));
    float stepSize=max(.096,z*.018);
    float distanceAlong=0;
    bool refining=false;
    [loop] for(int i=0;i<(int)_ReflectionSteps;i++)
    {
        distanceAlong+=stepSize;
        float hitDepth=z+distanceAlong*direction.z;
        if(hitDepth<.1 || distanceAlong>55) break;
        float2 uv=.5+.5*(origin+direction.xy*distanceAlong)/hitDepth;
        if(any(uv<=0) || any(uv>=1)) break;
        float sceneDepth=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0)));
        float depthDiff=sceneDepth-hitDepth;
        // Accelerate in open space, then halve the signed step to locate a
        // crossing. Reject silhouettes with a large unresolved depth jump.
        float thickness=.055+.009*hitDepth;
        if(depthDiff<=0 && depthDiff>=-thickness)
        {
            float height=ray.y*distanceAlong;
            float fade=EdgeOfScreenFade(uv)*smoothstep(.04,.20,height)*
                       (1-smoothstep(27,55,distanceAlong));
            travel=distanceAlong;
            return float4(colorAt(uv),fade);
        }
        refining=refining || depthDiff<=0;
        if(refining) stepSize=abs(stepSize)*(depthDiff<0?-.5:.5);
        else stepSize*=1.49;
    }
    return 0;
}

bool onPad(float2 p,float4 pad)
{
    return all(abs(p-pad.xy)<pad.zw);
}

float3 puddleColor(float3 base,float3 w,float3 viewRay,float3 normal,float z,float footprint,out float gateGlow)
{
    gateGlow=0;
    // Only the level stone receives this pass. Keep the analytical sky and
    // facade in the base pass for low settings, off-screen hits and far views.
    if(_ReflectionSteps<1 || z>40 || w.y<.006 || w.y>.04 || normal.y<.94 ||
       viewRay.y>-.033 || footprint>.22) return base;
    if(!onPad(w.xz,_Plaza) && !onPad(w.xz,_East) && !onPad(w.xz,_Terrace)) return base;
    float pool=remainingPool(smoothstep(.44,.78,stoneBasin(w.xz,footprint))*skyOpening(w));
    if(pool<.015) return base;
    float3 ripple=rainRing(w.xz,footprint);
    float2 axis=courseWindDirection();
    float2 side=float2(-axis.y,axis.x);
    float2 q=w.xz-.31*courseDrift();
    float2 drift=axis*sin(dot(q,axis)*14)+.41*side*sin(dot(q,axis+.72*side)*24);
    float2 slope=ripple.xy*.085+.0038*drift*_SapporoWind.z*(1-smoothstep(.024,.12,footprint));
    float3 ray=reflect(viewRay,normalize(float3(slope.x,1,slope.y)));
    if(ray.y<=0) return base;
    float travel;
    float4 hit=reflectedObject(w-_WorldSpaceCameraPos.xyz,ray,z,travel);
    float fresnel=pow(saturate(1+viewRay.y),5);
    float blend=hit.a*pool*(.29+.59*fresnel)*courseWetness()*
                (1-smoothstep(.083,.22,footprint))*(1-smoothstep(24,40,z));
    float3 image=hit.rgb*float3(.87,.93,.98);
    // SapporoLamps draws luminous fixtures *after* the opaque colour copy.
    // Intersect their actual row under the ticket canopy. A nearer hit on a
    // trunk, seat or planter occludes the lights even at glancing angles.
    if(blend>.001 && ray.z>.12 && _SapporoTime.w>.001 && onPad(w.xz,_Plaza))
    {
        float t=(149.08-w.z)/ray.z;
        float2 gate=w.xy+ray.xy*t;
        float fixture=85.77+4.629*clamp(round((gate.x-85.77)/4.629),0,4);
        float2 d=gate-float2(fixture,2.285);
        float blur=.055+.015*t;
        float2 soft=d/float2(.56+blur*.8,.1+blur);
        float2 core=d/float2(.49,.045+blur*.24);
        gateGlow=(.27*exp2(-dot(soft,soft))+.73*exp2(-dot(core,core)))*
                 smoothstep(t-1.3,t-.12,travel)*blend*_SapporoTime.w;
    }
    return sqrt(lerp(base*base,image*image,blend));
}
