// Shared by the main view and the grandstand glazing. Use a drift in the
// horizontal cloud plane to avoid an azimuth seam or a moving solar disc.
#include "Cycle.hlsl"
#include "../../ThirdParty/Sapporo/SkyRendering.hlsl"
sampler3D _CloudNoise;
float skyMass(float3 p)
{
    return tex3Dlod(_CloudNoise,float4(p/64,0)).r;
}
// Intersect both view and sunlight rays with the same moving layer. The
// broad two octaves cast soft shadows. Small wisps are visible only in air.
float3 cloudPosition(float3 origin,float3 ray)
{
    float height=max(32,458-origin.y);
    float2 hit=origin.xz+ray.xz*(height/max(.092,ray.y));
    return float3((hit-9.7*courseDrift())*float2(.0061,.0086),3.1);
}
float3 upperLayer(float3 p)
{
    return p*2.11+float3(-.007*courseDrift(),1.2+.002*_SapporoWeather.w);
}
float broadCloud(float3 p,float3 q)
{
    return .51*skyMass(p)+.26*skyMass(q);
}
float cloudShadow(float3 world,float range)
{
    if(_SapporoTime.z>.99 || range>1600 || world.y>458) return 0;
    float3 p=cloudPosition(world,courseSun());
    float mass=broadCloud(p,upperLayer(p))/.77;
    float cover=_SapporoWeather.x;
    float density=smoothstep(.448-.12*cover,.711-.107*cover,mass);
    return density*(1-.76*cover)*(1-_SapporoTime.z)*(1-smoothstep(980,1600,range));
}
// Stereographic projection keeps the sky continuous through north and the zenith.
float nightStars(float3 dir)
{
    float2 uv=dir.xz*(284/(1+max(0,dir.y)));
    float3 p=frac(floor(uv).xyx*float3(.1031,.1030,.0973));
    p+=dot(p,p.yzx+33.33);
    float3 r=frac((p.xxy+p.yzz)*p.zyx);
    float2 d=frac(uv)-(.22+.56*r.xy);
    return smoothstep(.967,1,r.z)*exp2(-dot(d,d)*82)*smoothstep(.035,.27,dir.y);
}

float3 solarSky(float3 dir,float3 clouds,float3 noon,float blue,float cover,float gap)
{
    float3 times=_SapporoTime.xyz;
    if(times.x+times.y+times.z<.0001) return noon;
    float h=saturate(dir.y);
    float3 key=courseSun();
    float d=length(dir-key);
    float warm=times.x+times.y;
    float2 phase=CoursePhase(clamp(dot(dir,key),-1,1),.775);
    float halo=phase.y/(.697+phase.y);
    float horizon=exp2(-h*4.3);
    float zenith=smoothstep(0,.80,sqrt(h));
    float evening=times.y/max(.001,warm);
    float3 high=lerp(float3(.13,.44,.70),float3(.115,.235,.445),evening);
    float3 low=lerp(float3(1,.825,.656),float3(.995,.486,.238),evening);
    float3 air=lerp(low,high,zenith)+float3(.08,.146,.266)*phase.x;
    float density=saturate((1-blue)*.91+.13*(1-gap));
    // Keep the bright edges and interior shading of the photographed clouds.
    float billow=smoothstep(.43,.975,clouds.r);
    float3 lit=lerp(float3(.57,.487,.562),float3(1,.818,.669),billow);
    lit=lerp(lit,lerp(float3(.299,.278,.406),float3(.982,.534,.296),billow),evening);
    lit+=float3(.28,.173,.075)*halo;
    float3 twilight=lerp(air,lit,density*.74);
    twilight+=float3(1,.59,.25)*(halo*.352+horizon*.071)+float3(.047,.033,.061)*horizon;
    twilight=lerp(twilight,air+.088,zenith*.26*(1-halo));
    twilight=lerp(twilight,noon*lerp(float3(.866,.815,.815),float3(.727,.612,.633),evening)+
        float3(.29,.09,.021)*halo,cover*.91);
    float3 night=lerp(float3(.143,.211,.345),float3(.013,.037,.100),sqrt(saturate(h*1.8)));
    night+=float3(.206,.101,.051)*horizon*horizon*.51;
    night+=float3(.053,.062,.098)*(billow-.54)*density;
    night+=float3(.116,.216,.337)*(halo*.67+exp2(-13*d));
    night=lerp(night,noon*float3(.205,.262,.375),cover*.91);
    if(times.z>.001) night+=nightStars(dir)*(.78-.69*density)*(1-cover);
    float3 result=noon*saturate(1-warm-times.z)+twilight*warm+night*times.z;
    float radius=lerp(.011,.014,times.z);
    float disc=1-smoothstep(radius-.001,radius+.001,d);
    float corona=exp2(-27*d)+.30*exp2(-9*d);
    float visibility=saturate((1-cover*1.22)*(warm+times.z))*(1-.31*density);
    result+=lerp(float3(1,.63,.26),float3(.23,.34,.46),times.z)*corona*.34*visibility;
    if(disc>0)
    {
        float2 moon=CourseMoonUV(dir,key,radius);
        float pits=skyMass(float3(moon*4.8,7))*.64+skyMass(float3(moon*11.7,3))*.36;
        float relief=.92+.59*(pits-.5)-.156*dot(moon,moon);
        result=lerp(result,lerp(float3(1,1,.894),float3(.905,.932,1)*relief,times.z),disc*visibility);
    }
    return saturate(result);
}
float3 forecastSky(float3 dir,float3 day,float3 origin)
{
    float3 weather=_SapporoWeather.xyz;
    float h=saturate(dir.y);
    float3 p=cloudPosition(origin,dir);
    float3 q=upperLayer(p);
    float cloud=broadCloud(p,q)+.135*skyMass(q*2.32)+
        .063*skyMass(4.45*q)+.032*skyMass(10.3*q);
    float facing=saturate(dot(dir,courseSun()));
    float gap=(1-smoothstep(.33,.67,cloud))*.68+.32*day.r;
    float horizon=1-smoothstep(.015,.43,h);
    float3 base=lerp(float3(.38,.45,.55),float3(.89,.925,.969),gap);
    base+=.12*pow(facing,6)*gap;
    float3 rain=lerp(float3(.205,.259,.337),float3(.638,.697,.758),gap);
    float3 sky=lerp(base,rain,weather.y);
    sky=lerp(sky,float3(.591,.664,.743)+.28*gap,weather.z);
    float3 rim=float3(.796,.845,.885)-weather.y*float3(.228,.209,.175)+weather.z*.071;
    sky=lerp(sky,rim,horizon*.78);
    float blue=smoothstep(.012,.208,day.b-day.r);
    float3 clear=day*lerp(float3(.999,.996,.991),float3(.603,.847,1.074),blue);
    // Keep the photographed horizon still and light the windward cumulus rim.
    float billow=smoothstep(.457,.693,cloud)*(1-.76*horizon);
    float3 vapour=lerp(float3(.98,.973,.935),float3(.709,.768,.852),smoothstep(.55,.77,cloud));
    clear=lerp(clear,vapour,billow*(.19+.39*blue));
    blue*=1-.49*billow;
    float cover=smoothstep(.0,1,weather.x);
    return solarSky(dir,day,lerp(clear,sky,cover),blue,cover,gap);
}
