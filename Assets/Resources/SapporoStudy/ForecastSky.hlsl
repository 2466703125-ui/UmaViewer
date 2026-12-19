// Shared by the main view and the grandstand glazing. Use a drift in the
// horizontal cloud plane to avoid an azimuth seam or a moving solar disc.
sampler3D _CloudNoise;
float skyMass(float3 p)
{
    return tex3Dlod(_CloudNoise,float4(p/64,0)).r;
}
float3 forecastSky(float3 dir,float3 day)
{
    float3 weather=_SapporoWeather.xyz;
    float h=saturate(dir.y);
    float2 plane=dir.xz/(.115+h);
    float t=_SapporoWeather.w;
    float3 p=float3(plane*float2(1.45,2.2)-float2(.012,.003)*t,3.1);
    float3 q=p*2.11+float3(.007*t,-.005*t,1.2);
    float cloud=.51*skyMass(p)+.26*skyMass(q)+.135*skyMass(q*2.32)+
        .063*skyMass(4.45*q)+.032*skyMass(10.3*q);
    float facing=saturate(dot(dir,normalize(float3(-.62,1,-.44))));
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
    clear=lerp(clear,float3(.98,.973,.935),smoothstep(.52,.79,cloud)*(.036+.183*blue));
    return lerp(clear,sky,smoothstep(.0,1,weather.x));
}
