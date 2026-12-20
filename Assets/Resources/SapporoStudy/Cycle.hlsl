#ifndef SAPPORO_CYCLE
#define SAPPORO_CYCLE
// Artistic weights for dawn, sunset, night and electric lighting. Noon is 0.
float4 _SapporoTime;
float4 _SapporoSun;
float3 skyEnergy(float3 time)
{
    return 1-time.z*float3(.968,.939,.879)-time.y*float3(.169,.527,.738)-time.x*float3(.10,.23,.38);
}
float3 courseSun()
{
    return _SapporoSun.w>.5 ? _SapporoSun.xyz : normalize(float3(-.62,1,-.44));
}
#endif
