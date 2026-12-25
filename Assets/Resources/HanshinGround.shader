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
 float dist=distance(_WorldSpaceCameraPos,i.wp);float close=1-smoothstep(22,125,dist),mid=1-smoothstep(105,320,dist);
 float footprint=max(length(ddx(uv)),length(ddy(uv)));float fine=1-smoothstep(.20,.85,footprint);
 float2 a=uv*lerp(1.1,.84,_Soil),b=float2(-uv.y,uv.x)*.47+.17;
 float g=dot(tex2D(_Map,a).rgb,float3(.27,.55,.18)),g2=dot(tex2D(_Map,b).rgb,float3(.27,.55,.18));
 float relief=dot(UnpackNormal(tex2D(_Normal,a)).xy,float2(.51,-.42));
 float large=dot(tex2D(_Map,uv*.123+float2(.17,.43)).rgb,float3(.27,.55,.18));
 float detail=clamp((g-g2)*1.70+relief*.36,-.47,.39)*close*fine;
 float mottling=.068*sin(uv.x*.69+sin(uv.y*.14))+.045*cos(uv.y*.88+sin(uv.x*.08));
 float stripe=sin(uv.y*.72+.10*sin(uv.x*.08));
 float mow=.060*stripe*(1-_Soil)*(1-smoothstep(1.8,6.5,footprint));
 float comb=.034*sin(uv.y*35+sin(uv.x*.81))*(1-smoothstep(.018,.10,footprint))*_Soil;
 float k=1.0+(detail+(mottling+(large-.5)*.19+mow)*mid+comb*close)*(1-.34*step(2.5,_Wet));
 return float4(k,k,k,1);
} ENDCG } } }
