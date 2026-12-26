Shader "Course/HanshinViewingGlass" {
 SubShader {
  Tags {"Queue"="Transparent-30" "RenderType"="Transparent"}
  Pass {
   ZWrite Off ZTest LEqual Cull Back Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _SapporoTime, _SapporoWeather;
   struct Out {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;};
   Out vert(appdata_base v){
    Out o;o.pos=UnityObjectToClipPos(v.vertex);
    o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.normal=UnityObjectToWorldNormal(v.normal);return o;
   }
   float4 frag(Out i):SV_Target{
    float3 eye=normalize(_WorldSpaceCameraPos-i.world);
    float f=pow(1-saturate(dot(eye,normalize(i.normal))),4);
    float2 q=float2(dot(i.world.xz,float2(.95246,-.30465)),i.world.y);
    float smudge=sin(q.x*4+sin(q.y*6))*.5+.5;
    float strip=1-smoothstep(.015,.055,abs(frac((q.y+eye.y*3.8)/5.53)-.41));
    float3 tint=lerp(float3(.42,.59,.63),float3(.76,.70,.54),_SapporoTime.z);
    return float4(tint+strip*.13,.12+f*.49+strip*.083+smudge*.018+_SapporoWeather.y*.048);
   }
   ENDCG
  }
 }
}
