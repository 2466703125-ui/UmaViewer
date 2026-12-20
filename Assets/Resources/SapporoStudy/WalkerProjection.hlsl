float4 _WalkerOrigin;
float2 walkerUV(float3 w)
{
    float3 sun=courseSun(),p=w-_WalkerOrigin.xyz;
    return .5+(p.xz+(1-p.y)*sun.xz/max(.36,sun.y))*(1.0/7);
}
