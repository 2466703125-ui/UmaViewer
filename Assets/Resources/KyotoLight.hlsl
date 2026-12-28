#ifndef YODO_DIFFUSE_TRANSFER
#define YODO_DIFFUSE_TRANSFER
// North/south halves hold the upward hemisphere and the surrounding floor.
// The bake is linear. Decode reflection before modulating gamma-space colour.
sampler2D _YodoBounce, _YodoFiber;
float2 yodoTransferUV(float2 xz){
    return (xz+float2(576,224))/1152.;
}
float3 yodoTransfer(float2 uv,float3 paint,float gain){
    float4 tap=tex2Dlod(_YodoBounce,float4(uv,0,0));
    float3 bounce=tap.rgb*tap.rgb;
    float3 sky=float3(.98,.996,1.018);
    float dusk=_SapporoTime.x+.83*_SapporoTime.y;
    float3 sun=lerp(float3(1.06,1.,.89),float3(1.28,.83,.54),dusk);
    float cloud=_SapporoWeather.x;
    float3 light=1.-tap.a*(.66+.18*cloud)*float3(1.,.97,.89)
                +bounce*lerp(sun,sky,cloud)*(.88-.33*cloud);
    return paint*sqrt(max(.17,lerp(1.,light,gain*(1.-.65*_SapporoTime.z))));
}
float3 yodoGroundLight(float3 w,float3 paint){
    float2 uv=yodoTransferUV(w.xz);
    if(uv.x<=.001||uv.x>=.999||uv.y<=.001||uv.y>=.499)return paint;
    return yodoTransfer(uv,paint,1.);
}
float3 yodoFoliageLight(float3 w,float3 n,float3 paint){
    float2 uv=yodoTransferUV(w.xz+n.xz*.48);
    if(uv.x<=.001||uv.x>=.999||uv.y<=.001||uv.y>=.499)return paint;
    float4 floorData=tex2Dlod(_YodoBounce,float4(uv+float2(0,.5),0,0));
    float above=max(0.,w.y-(floorData.a*8.-2.));
    float up=smoothstep(.06,.91,n.y);
    float3 soil=floorData.rgb*floorData.rgb;
    float root=exp2(-2.8*above);
    float3 result=yodoTransfer(uv,paint,lerp(.45,1.,up));
    result*=1.-.41*root;
    result*=sqrt(1.+soil*(1.-up)*(.56-.22*_SapporoWeather.x)*(1.-.6*_SapporoTime.z));
    return result;
}
#endif
