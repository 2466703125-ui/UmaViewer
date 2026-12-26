#ifndef TOKYO_TRACK_FIELD_INCLUDED
#define TOKYO_TRACK_FIELD_INCLUDED
#include "UnityCG.cginc"
#include "SapporoStudy/Cycle.hlsl"
#include "SapporoStudy/Wind.hlsl"

// One texel per square metre. The affine is measured from the native play
// space. Both the terrain and the root of each leaf use this decoder.
sampler2D _TokyoLane;
float4 _TokyoLaneUV;
float4 _TokyoFinish; // local values only: wet tint, frost, low sun, night
struct TokyoLane {
    float2 along;
    float offset, coverage, jump, wear, nap;
};
TokyoLane TokyoRead(float2 xz)
{
    TokyoLane row;
    float4 rgba=tex2Dlod(_TokyoLane,float4(xz*_TokyoLaneUV.xy+_TokyoLaneUV.zw,0,0));
    float2 flow=(rgba.ba*255.-128.)/127.;
    float len=length(flow);
    row.along=flow/max(.001,len);
    row.coverage=saturate(len);
    row.offset=dot(rgba.rg,float2(65280.,255.))*(1./1024.)-8.;
    row.jump=smoothstep(52.,55.,row.offset);
    row.wear=row.coverage*smoothstep(-.05,1.28,row.offset)*(1.-smoothstep(3.2,8.6,row.offset));
    row.nap=sin(row.offset*.872664626); // 3.6 m alternating passes, visual estimate
    return row;
}
#endif
