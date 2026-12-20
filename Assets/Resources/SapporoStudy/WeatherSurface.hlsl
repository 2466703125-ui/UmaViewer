#ifndef SAPPORO_WEATHER_SURFACE_INCLUDED
#define SAPPORO_WEATHER_SURFACE_INCLUDED
#include "Cycle.hlsl"
#include "Wind.hlsl"

float courseSeconds() { return _SapporoNatural>.5 ? _SapporoWeather.w : _Time.y; }
// Surfaces respond to retained water. Falling drops and ring waves use
// the live rain channel directly so a puddle can go still before it dries.
float3 courseWeather()
{
    return _SapporoNatural>.5 ? saturate(float3(_SapporoWeather.x,courseWetness(),_SapporoWeather.z)) : 0;
}

// The local atlases retain their noon projection. As the light turns,
// discard distant blockers first and retain contact at the base of objects.
float retireNoonShadow(float3 sun)
{
    float agreement=dot(sun,normalize(float3(-.62,1,-.44)));
    return _SapporoSun.w*(1-smoothstep(.47,.98,agreement));
}

// Low-frequency sky for rough surfaces, without extra panorama lookups.
// The actual panes use the full forecast sky.
float3 surfaceSky(float3 ray,float cloud)
{
    float rim=1-saturate(abs(ray.y)*2.6);
    float3 sky=lerp(float3(.445,.659,.899),float3(.765,.843,.907),rim);
    sky=lerp(sky,float3(.555,.615,.685)+.093*rim,cloud);
    float warm=dot(_SapporoTime.xy,float2(.67,1))*(1-.72*cloud);
    float facing=saturate(dot(ray,courseSun()));
    sky=lerp(sky,float3(.96,.647,.364),saturate(warm*(.18+.68*facing*facing)));
    return lerp(sky,float3(.175,.257,.371)+.099*rim,_SapporoTime.z);
}

// Approximate rain shadows under the grandstand cantilever and the terrace.
// A soft edge lets wind carry some precipitation below the lip.
float skyOpening(float3 w)
{
    float2 club=abs(w.xz-float2(29.38,166.9))-float2(78.19,22.6);
    float canopy=smoothstep(-.65,2.7,max(club.x,club.y));
    float2 deck=abs(w.xz-float2(-34.45,35))-float2(12.3,3.62);
    float terrace=smoothstep(-.52,.54,max(deck.x,deck.y));
    return lerp(canopy,1,smoothstep(25.8,28.1,w.y))*lerp(terrace,1,smoothstep(2.67,2.97,w.y));
}

// In display space like the source materials. Keep local surface detail
// visible through thin cover and a blue cast on shaded snow.
float3 snowLayer(float3 c,float cover,float variation,float light)
{
    float3 snow=lerp(float3(.583,.645,.719),float3(.841,.874,.899),saturate(light));
    snow*=1+.058*variation+.063*(c.g-.46);
    return lerp(c,snow,saturate(cover)*_SapporoWeather.z);
}

float3 dropSeed(float2 cell)
{
    float3 p=frac(cell.xyx*float3(.1031,.103,.0973));
    p+=dot(p,p.yxz+33.33);
    return frac((p.xxy+p.yzz)*p.zyx);
}

// Use one world-space height field for the stone shader and the reflected
// image in the lighting pass. Screen UVs would make puddles follow the camera.
float noise2(float2 q)
{
    float3 r=frac(q.xyx*float3(.1031,.1030,.0973));
    r+=dot(r,r.yzx+33.33);
    return frac((r.x+r.y)*r.z);
}
float softNoise(float2 p)
{
    float2 k=floor(p),f=frac(p);
    f=f*f*(3-2*f);
    return lerp(lerp(noise2(k),noise2(k+float2(1,0)),f.x),
                lerp(noise2(k+float2(0,1)),noise2(k+1),f.x),f.y);
}
float stoneBasin(float2 p,float footprint)
{
    float shelf=softNoise(p*float2(.42,.52));
    float lip=(softNoise(p*2.63)-.5)*(1-smoothstep(.09,.29,footprint));
    return shelf+.35*lip+.14*(softNoise(p*9.8)-.5)*(1-smoothstep(.018,.075,footprint));
}

// Each expanding ring fades before it reaches the edge of its cell.
float3 rainRing(float2 p,float footprint)
{
    float2 q=p*2.82;
    float3 seed=dropSeed(floor(q));
    float2 d=frac(q)-.5-.35*(seed.xy-.5);
    float r=length(d);
    float age=frac(_SapporoWeather.w*(.81+.29*seed.x)+seed.z);
    float edge=r-.28*age;
    float wave=(1-smoothstep(.003,.067,abs(edge)))*sin(edge*68);
    wave*=smoothstep(.02,.15,age)*(1-smoothstep(.3,.98,age))*(1-smoothstep(.003,.016,footprint));
    return wave*float3(d/max(.001,r),1)*_SapporoWeather.y;
}

// A blurred planar approximation for puddles close to the stand. Use the
// facade and bay dimensions from FinishArchitecture, including the lower
// eastern entrance. No extra camera or screen-space history is required.
float3 standReflection(float3 sky,float2 p,float3 ray,float footprint)
{
    bool front=p.y<157.6;
    float t=((front?157.6:194.36)-p.y)/ray.z;
    if(t<=0 || t>91) return sky;
    float2 hit=ray.xy*t+float2(p.x,0);
    bool entry=front && hit.x>85.23 && hit.y<4 && p.y<149.98;
    if(entry) hit=ray.xy*((149.98-p.y)/ray.z)+float2(p.x,0);
    float blur=.12+t*(.014+min(.07,footprint));
    float limit=min(28.63-hit.y,78.19-abs(hit.x-29.38));
    float panel=smoothstep(-blur,blur,limit)*(1-smoothstep(62,91,t));
    float row=front?6.67:7.02;
    float frame=abs(frac((hit.y-row)/6.02+.5)-.5)*6.02;
    float bay=abs(frac((hit.x+48.81)/2.234)-.5)*2.234;
    float glass=1-smoothstep(1.35-blur,1.65+blur,frame);
    glass*=smoothstep(.045,.15+blur,bay)*smoothstep(3.8,5.12,hit.y);
    if(entry) glass=1-smoothstep(2.1-blur,2.3+blur,hit.y);
    float3 wall=lerp(float3(.342,.355,.364),float3(.147,.249,.306),glass);
    wall+=float3(.63,.407,.213)*glass*_SapporoTime.w;
    return lerp(sky,wall,panel);
}

// Only depressions on level ground hold water.
float3 rainFilm(float3 c,float3 n,float3 view,float wet,float pool,float2 p)
{
    float footprint=length(fwidth(p));
    pool=remainingPool(pool);
    float3 wave=0;
    [branch] if(pool>.01 && footprint<.016 && _SapporoWeather.y>.001) wave=rainRing(p,footprint);
    float3 surface=normalize(lerp(n,float3(0,1,0),.86*pool)+float3(wave.x,0,wave.y)*.085);
    float3 ray=reflect(-view,surface);
    float3 sky=lerp(float3(.18,.216,.203),surfaceSky(ray,_SapporoWeather.x),smoothstep(-.19,.17,ray.y));
    [branch] if(pool>.01 && abs(p.y-172)<74 && abs(ray.z)>.035)
        sky=lerp(sky,standReflection(sky,p,ray,footprint),pool);
    float grazing=pow(1-saturate(dot(view,surface)),5);
    float film=lerp(.027+.26*grazing,.16+.69*grazing,pool);
    float3 damp=c*(.775-.119*pool);
    float meniscus=pool*(1-pool)*4;
    float3 rain=sqrt(lerp(damp*damp,sky*sky,film))+.119*wave.z*pool;
    rain*=1-.105*meniscus*(1-smoothstep(.03,.13,footprint));
    float water=courseWetness();
    float retained=water*lerp(.63+.37*water,1,pool);
    return lerp(c,rain,saturate(wet)*retained);
}
#endif
