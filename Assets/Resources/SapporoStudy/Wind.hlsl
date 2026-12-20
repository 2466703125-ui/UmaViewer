#ifndef SAPPORO_WIND_INCLUDED
#define SAPPORO_WIND_INCLUDED
#include "../../ThirdParty/Sapporo/SimplexNoise2D.hlsl"

float4 _SapporoWeather; // overcast, active rain, snow, local seconds
float4 _SapporoWind;    // XZ downwind direction, mean strength, retained water
float4 _SapporoAdvection;

float2 courseWindDirection()
{
    return _SapporoWind.z>0 ? _SapporoWind.xy : float2(1,0);
}
float2 courseDrift()
{
    // Integrating the wind keeps a change of heading from moving the entire
    // cloud deck and precipitation volume back to a new starting point.
    return _SapporoAdvection.w>.5 ? _SapporoAdvection.xy :
        _SapporoWind.xy*(_SapporoWind.z*_SapporoWeather.w);
}
float2 gustCoordinates(float2 p)
{
    // A single moving field sampled at each root, branch or flagpole.
    return (p-courseDrift()*5.4)*float2(.056,.074);
}
float courseGust(float2 p)
{
    return SimplexNoise(gustCoordinates(p));
}
float courseWetness()
{
    return saturate(max(_SapporoWeather.y,_SapporoWind.w*(1-.88*_SapporoWeather.z)));
}
float3 leafSway(float3 p,float tip)
{
    float2 axis=courseWindDirection();
    float pulse=courseGust(p.xz);
    float height=smoothstep(.14,6.8,p.y);
    float weight=_SapporoWind.z*(1-.32*_SapporoWeather.z-.12*courseWetness());
    float sway=sin(dot(p.xz,axis)*.91-.48*p.y-_SapporoWeather.w*2.85);
    float flutter=sin(dot(p,float3(4.63,3.91,6.32))-_SapporoWeather.w*5.72)*saturate(tip);
    float2 shift=axis*(height*(.044+.156*pulse+.039*sway)+.012*flutter);
    shift+=float2(-axis.y,axis.x)*(.036*height*sway+.011*flutter);
    return weight*float3(shift.x,.022*flutter-.019*height*pulse,shift.y);
}
// Shallow patches recede first. Share this outline between the material
// reflection and the screen-space pass to avoid a fringe around drying pools.
float remainingPool(float pool)
{
    return saturate(pool-(1-courseWetness())*(.86-.49*pool));
}
#endif
