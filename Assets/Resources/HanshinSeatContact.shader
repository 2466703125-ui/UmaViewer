Shader "Course/HanshinSeatContact" {
SubShader { Tags {"Queue"="Geometry+8" "RenderType"="Opaque"} Pass {
    Cull Off ZWrite Off ZTest LEqual Offset -1,-1 Blend DstColor Zero
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #include "UnityCG.cginc"
    struct Out{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
    Out vert(appdata_base i){Out o;o.p=UnityObjectToClipPos(i.vertex);o.uv=i.texcoord.xy;return o;}
    float4 frag(Out i):SV_Target{
      float2 d=(i.uv-.5)*2;
      float k=1-.31*exp2(-3.5*dot(d,d))*(1-smoothstep(.80,1.0,length(d)));
      return float4(k,k,k,1);
    }
    ENDCG
}}}
