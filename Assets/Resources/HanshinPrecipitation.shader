Shader "Course/HanshinPrecipitation" {
SubShader {Tags {"Queue"="Transparent+42" "RenderType"="Transparent"} Pass {
 Cull Off ZWrite Off ZTest LEqual Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "HanshinCanopy.hlsl"
 float4 _Climate,_Day,_StandCenter;
 struct Data{float4 pos:SV_POSITION;float2 corner:TEXCOORD0;float3 kind:TEXCOORD1;};
 Data vert(float4 p:POSITION,float2 uv:TEXCOORD0,float4 color:COLOR){
 Data o;float k=step(color.z,_Climate.z/max(.001,_Climate.y+_Climate.z));
 float seconds=_Time.y,fall=lerp(15+4*color.x,.85+1.05*color.x,k);
 float3 eye=_WorldSpaceCameraPos, delta=(frac(p.xyz+(float3(seconds*2.9,-fall*seconds,seconds*.8)-eye)/32)-.5)*32;
 delta.xz+=k*float2(sin(seconds*1.2+color.y*24),cos(seconds*.8+color.x*27))*.54;
 float3 w=eye+delta,d=w-_StandCenter.xyz;
 float distance=length(delta),fade=smoothstep(1,2.9,distance)*(1-smoothstep(12,16,distance));
 // Oriented bounds from the actual Hanshin stand, not Sapporo's coordinates.
 if(_FieldActive>.5)fade*=1-fieldRoof(w);
 else if(w.y<28 && abs(dot(d.xz,float2(.95246,-.30465)))<166 && abs(dot(d.xz,float2(.30465,.95246)))<11)fade=0;
 float3 pos=mul(UNITY_MATRIX_V,float4(w,1)).xyz;
 float2 a=mul((float3x3)UNITY_MATRIX_V,float3(2.9,-fall,.8)).xy;a*=rsqrt(max(.00001,dot(a,a)));
 float2 streak=a*uv.y*(.095+.06*color.y)+float2(-a.y,a.x)*uv.x*max(.003,distance*.0007);
 pos.xy+=lerp(streak,uv*(.014+.026*color.y),k);o.pos=mul(UNITY_MATRIX_P,float4(pos,1));o.corner=uv;
 o.kind=float3(k,fade*saturate(_Climate.y+_Climate.z),color.x);return o;}
 float4 frag(Data i):SV_Target {
 float a=lerp(.35*(1-abs(i.corner.x))*(1-i.corner.y*i.corner.y),.92*(1-smoothstep(.15,1,dot(i.corner,i.corner))),i.kind.x);
 return float4(lerp(float3(.73,.84,.93),float3(.97,.99,1),i.kind.x)*(1-.39*_Day.z),a*i.kind.y*(.7+.3*i.kind.z));}
 ENDCG
 } }
}