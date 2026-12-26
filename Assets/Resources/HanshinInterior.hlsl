#ifndef HANSHIN_INTERIOR_INCLUDED
#define HANSHIN_INTERIOR_INCLUDED
// U, N in metres. The texel centres in both atlases are matched to the
// offline integration in HanshinCanopy. Clamp within one storey before lookup.
sampler2D _InteriorLight;
float2 hallUV(float2 p,float storey){
    float2 s=clamp((p-float2(10,229))/float2(320,51.2),.003,.997);
    return float2(s.x,(s.y+storey)/6.);
}
float2 standPlane(float3 d){
    return float2(dot(d.xz,float2(.95246,-.30465)),dot(d.xz,float2(.30465,.95246)));
}
float thinReveal(float2 q,float radius,float pixel){
    float2 seam=abs(frac(q+.5)-.5);
    return (1.-smoothstep(radius,radius+pixel*.91,min(seam.x,seam.y)))*(1.-smoothstep(.048,.195,pixel));
}
float3 hallFinish(float3 original,float3 albedo,float3 p,float3 n,float3 eye,float kind,float2 plan,float detail){
    float level=step(5.485,p.y)+step(9.18-.952*saturate((30.-abs(plan.x-237.05))*.1),p.y)
               +step(14.71,p.y)+step(20.24,p.y)+step(25.77,p.y);
    float base=level<1.?0.:level<2.?5.55:level<3.?9.26-.952*saturate((30.-abs(plan.x-237.05))*.1):14.79+(level-3.)*5.53;
    float H=p.y-base;
    float2 uv=hallUV(plan,level);
    float4 lights=tex2Dlod(_InteriorLight,float4(uv,0,0));
    float2 localN=standPlane(n);
    float horizontal=step(.75,abs(n.y));
    float2 st=horizontal>.5?plan:float2(abs(localN.x)>abs(localN.y)?plan.y:plan.x,p.y);
    float pixel=max(.0003,detail);
    float nearDetail=1-smoothstep(.006,.048,pixel);
    float fine=(hash(floor(st*235.))-.5)*nearDetail;
    float2 refl=standPlane(reflect(-eye,n));
    float facing=saturate(abs(dot(n,eye)));
    float edge=pow(1-facing,3);
    float ceiling=level<1?4.15:level<2?2.91:3.91;
    float liftBand=min(abs(plan.x-71.06),abs(plan.x-307.32));
    float lobby=(1-smoothstep(4.97,5.39,liftBand))*smoothstep(243.62,244.21,plan.y)*(1-smoothstep(248.3,249.,plan.y));
    ceiling=lerp(ceiling,level==1?2.85:3.25,lobby);
    float3 c=albedo;
    float floorMask=step(.85,n.y)*(1.-smoothstep(.035,.155,abs(H)));
    float3 highlight=0;
    float wear=fieldNoise(st*.68)-.5;
    if(kind==1){
        // Staggered warm granite in the public aisle, low sheen woven
        // tiles outside the main traffic strip on the reserved levels.
        float carpet=step(2.5,level)*smoothstep(2.81,3.06,abs(plan.y-240.77))*(1.-lobby)*floorMask;
        float2 tile=st/float2(1.16,.58);
        tile.x+=.5*fmod(floor(tile.y),2.);
        float lip=thinReveal(tile,.0035,pixel*1.7);
        float slab=hash(floor(tile));
        float2 flow=st*float2(1.5,4.7)+float2(slab*5.,slab);
        float vein=fieldNoise(flow+wear*1.22);
        float quartz=fieldNoise(st*62.+slab*11.);
        float grit=(quartz-.5)*.129*(1.-smoothstep(.014,.072,pixel))+.086*fine;
        c*=float3(1.065,1.051,1.024)*(1.+.096*wear+.062*(slab-.5)+.061*(vein-.5)+grit-.235*lip);
        float2 tu=st*2;
        float2 fibre=hash(floor(tu))>.5?st:st.yx;
        float weave=fieldNoise(fibre*float2(83.,4.7))-.5;
        float3 pile=lerp(float3(.243,.335,.398),float3(.279,.371,.322),smoothstep(152,185,plan.x));
        c=lerp(c,pile*(.92+.111*hash(floor(tu))+.138*weave*(1-smoothstep(.01,.055,pixel))+.108*fine+.109*edge),carpet);
        if(floorMask>.1){
            float2 delta=refl*ceiling/max(.21,abs(eye.y));
            float4 lamp=tex2Dlod(_InteriorLight,float4(hallUV(plan+delta,level),0,0));
            float blur=tex2Dlod(_InteriorLight,float4(hallUV(plan+delta*.89,level),0,0)).a;
            float reflection=(lamp.a*.71+blur*.29)*(.208+.26*edge)
                 *(1.-smoothstep(6.,15.,length(delta)))*(.98+wear*.35-.27*lip);
            highlight=float3(1,.947,.839)*(reflection+.057*edge)*(1.-.91*carpet);
        }
    }else if(kind==10){
        // Rift-sawn veneer. Wavy growth rings vary by panel, with the grain
        // along the stile and a satin rather than mirror finish.
        float2 wood=horizontal>.5?st.yx:st;
        float panel=hash(floor(wood.x*1.648));
        float warp=fieldNoise(wood*float2(3.8,1.22)+panel*6.);
        float streak=fieldNoise(float2(wood.x*77.+warp*5.1,wood.y*2.7));
        float ring=sin(wood.x*155.+warp*5.8);
        c*=.83+.149*panel+.153*warp+(.18*(streak-.5)+.048*ring+.055*fine)*(1.-smoothstep(.012,.055,pixel));
        highlight=.07*edge*float3(1,.821,.642);
    }else if(kind==3||kind==20){
        // Brushed doors reflect the warm ceiling and dark skirting with
        // a wide anisotropic lobe. The highlight follows the camera.
        float2 lineAxis=horizontal>.5?float2(st.y,st.x):st;
        float brush=(fieldNoise(lineAxis*float2(1.2,265.))-.5)*(1.-smoothstep(.0016,.009,pixel));
        float stripe=refl.x+.12*wear;
        float bands=.52+.23*cos(stripe*6.82)+.101*cos(stripe*19.+.18);
        float sky=smoothstep(-.36,.29,-eye.y);
        float sheen=pow(saturate(1-abs(stripe+.41)*.963),6.);
        float3 env=lerp(float3(.21,.258,.282),float3(.875,.823,.729),sky);
        float3 metal=c*(.45+.39*bands+.102*brush+.058*fine)+env*(.24+.22*edge);
        c=lerp(c,metal,kind==20?.94:.55);
        highlight=float3(1.,.956,.89)*(.271*sheen+.087*edge);
    }else if(kind==2){
        c*=.94+.084*fieldNoise(st*52.)*(1-smoothstep(.01,.04,pixel))+.087*fine+.103*edge;
    }else if(kind==0||kind==7){
        float2 course=st/(horizontal>.5?float2(1.2,.6):float2(1.18,.92));
        float joint=kind==7?thinReveal(course,.0025,pixel*1.37):0;
        c*=.985+.048*wear+.051*fine-.133*joint;
        if(horizontal<.5)c*=1-.131*exp(-4.1*max(.0,H));
    }else if(kind==5){
        c=lerp(c,float3(.32,.47,.56),.15+.35*edge);
        highlight=.051*lights.a;
    }
    float night=_SapporoTime.z;
    float warm=_SapporoTime.y+.56*_SapporoTime.x;
    float window=saturate(exp(-.157*abs(plan.y-230.35))+.54*exp(-.235*abs(plan.y-258.)));
    float3 daylight=lerp(float3(.239,.281,.328),float3(.395,.269,.162),warm)*window*(1-night*.94)*(1-.38*_SapporoWeather.x);
    float3 electric=lerp(float3(1,.954,.872),float3(1.046,.924,.783),.31*night+.37*lobby);
    float direct=lights.r*(.444+.134*saturate(n.y));
    float indirect=.212*lights.g;
    float3 irradiance=(.461-night*.037)+daylight+electric*(1.035*direct+indirect+.162*night);
    irradiance*=1-lights.b*(.23*floorMask+.091);
    // Return warm spill to the upper wall, neutral skirting and door sill.
    float cove=exp(-1.53*abs(ceiling-H))*saturate(.48+lights.r)*saturate(1-abs(n.y));
    irradiance+=cove*float3(.132,.102,.071);
    float occlusion=tex2Dlod(_StandOcclusion,float4(uv,0,0)).r;
    float3 result=(c*irradiance+highlight*(.757+.43*lights.r))*(1.-occlusion*.95*floorMask);
    if(kind==9)result=min(float3(1.28,1.26,1.22),albedo*(1.14+.28*night));
    return lerp(original,result,smoothstep(229.75,231.9,plan.y)*(1-smoothstep(256.8,258.4,plan.y)));
}
#endif
