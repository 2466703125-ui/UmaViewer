#ifndef SAPPORO_CYCLE
#define SAPPORO_CYCLE
// Artistic weights for dawn, sunset, night and electric lighting. Noon is 0.
float4 _SapporoTime;
float4 _SapporoSun;
float3 courseSun()
{
    return _SapporoSun.w>.5 ? _SapporoSun.xyz : normalize(float3(-.62,1,-.44));
}
#endif
