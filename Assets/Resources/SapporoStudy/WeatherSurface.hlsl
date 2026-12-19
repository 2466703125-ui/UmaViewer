#ifndef SAPPORO_WEATHER_SURFACE_INCLUDED
#define SAPPORO_WEATHER_SURFACE_INCLUDED

// Global, not a material property. The clock is shared with precipitation.
float4 _SapporoWeather; // overcast, rain, snow, seconds
float3 courseWeather()
{
    return _SapporoNatural>.5 ? saturate(_SapporoWeather.xyz) : 0;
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
    return wave*float3(d/max(.001,r),1);
}

// Reflection of the overcast sky. Only depressions on level ground hold water.
float3 rainFilm(float3 c,float3 n,float3 view,float wet,float pool,float2 p)
{
    float footprint=length(fwidth(p));
    float3 wave=0;
    [branch] if(pool>.01 && footprint<.016) wave=rainRing(p,footprint);
    float3 surface=normalize(lerp(n,float3(0,1,0),.79*pool)+float3(wave.x,0,wave.y)*.16);
    float y=reflect(-view,surface).y;
    float3 sky=lerp(float3(.18,.216,.203),float3(.591,.648,.697),smoothstep(-.19,.17,y));
    float grazing=pow(1-saturate(dot(view,surface)),4);
    float film=lerp(.037+.154*grazing,.23+.46*grazing,pool);
    float3 rain=lerp(c*(.79-.081*pool),sky,film)+.156*wave.z*pool;
    return lerp(c,rain,saturate(wet)*_SapporoWeather.y);
}
#endif
