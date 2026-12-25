Shader "Course/HanshinGround" {
Properties {_Map("Detail",2D)="gray"{} _Normal("Micro relief",2D)="bump"{} _Soil("Dirt",Float)=0 _Wet("Weather",Float)=0}
SubShader {Tags {"Queue"="Geometry+9" "RenderType"="Opaque"}
Pass { Cull Off ZWrite Off ZTest LEqual Offset -1,-1 Blend DstColor Zero
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _Map,_Normal; float _Soil,_Wet;
struct output {float4 pos:SV_POSITION; float3 wp:TEXCOORD0;};
output vert(appdata_base v){output o;o.pos=UnityObjectToClipPos(v.vertex);o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;return o;}
float4 frag(output i):SV_Target {
 float2 p=i.wp.xz, uv=float2(dot(p,float2(.951,-.309)),dot(p,float2(.309,.951)));
 float dist=distance(_WorldSpaceCameraPos,i.wp);float close=1-smoothstep(20,105,dist),mid=1-smoothstep(100,300,dist);
 float2 a=uv*lerp(1.1,.84,_Soil),b=float2(-uv.y,uv.x)*.47+.17;
 float g=dot(tex2D(_Map,a).rgb,float3(.27,.55,.18)),g2=dot(tex2D(_Map,b).rgb,float3(.27,.55,.18));
 float relief=dot(UnpackNormal(tex2D(_Normal,a)).xy,float2(.51,-.42));
 float detail=clamp((g-g2)*1.42+relief*.27,-.44,.36)*close;
 float mottling=.040*sin(uv.x*.69+sin(uv.y*.14))+.027*cos(uv.y*.88+sin(uv.x*.08));
 float k=1.0+(detail+mottling*mid)*(1-.34*step(2.5,_Wet));
 return float4(k,k,k,1);
} ENDCG } } }
