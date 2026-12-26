Shader "Course/HanshinGround" {
Properties {_Map("Detail",2D)="gray"{} _Normal("Micro relief",2D)="bump"{} _Soil("Dirt",Float)=0 _Wet("Weather",Float)=0}
SubShader {Tags {"Queue"="Geometry+9" "RenderType"="Opaque"}
Pass { Cull Off ZWrite Off ZTest LEqual Offset -1,-1 Blend DstColor Zero
CGPROGRAM
#pragma target 3.5
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "SapporoStudy/Wind.hlsl"
sampler2D _Map,_Normal; float _Soil,_Wet;
float grainHash(float2 p){p=frac(p*float2(.1031,.1137));p+=dot(p,p.yx+33.33);return frac((p.x+p.y)*p.x);}
float grainCell(float2 uv,float scale,float footprint){
 float2 q=uv*scale;float2 id=floor(q),f=frac(q)-.5;
 float h=grainHash(id),a=grainHash(id+float2(17,43));
 float edge=1-smoothstep(.18,.44,length(f+float2(h-.5,a-.5)*.23));
 return ((h-.5)*.14+(a-.5)*.45*edge)*(1-smoothstep(.28,.90,footprint*scale));
}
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
 // Adjacent mower passes comb the turf in opposite directions.
 float2 course=float2(dot(p,float2(.95246,-.30465)),dot(p,float2(.30465,.95246)));
 float across=course.y+.057*sin(course.x*.081+course.y*.27);
 float stripe=sin(across*.83776);
 float nap=lerp(stripe,clamp(stripe*8,-1,1),1-smoothstep(.10,.78,footprint));
 float direction=dot(normalize(_WorldSpaceCameraPos-i.wp).xz,float2(.95246,-.30465));
 float mow=(.081+.039*direction)*nap*(1-_Soil)*(1-smoothstep(.72,4.9,footprint));
 float comb=.034*sin(uv.y*35+sin(uv.x*.81))*(1-smoothstep(.018,.10,footprint))*_Soil;
 // Small fibrous lawn highlights remain visible after the individual
 // grass blade geometry retreats at distance. Pattern uses several
 // rotated, anti-aliased narrow strokes, with no physical protrusion.
 float2 grassUv=float2(.88*uv.x+.48*uv.y,-.48*uv.x+.88*uv.y);
 float turfFibres=grainCell(grassUv*float2(1.0,.27),112,footprint)+.42*grainCell(uv*float2(.34,1.0),150,footprint);
 float lawn=turfFibres*.40*(1-_Soil)*close;
 float k=1.0+(lawn+detail+(mottling+(large-.5)*.19+mow)*mid+comb*close)*(1-.34*saturate(_SapporoWeather.z));
  // JRA Hanshin uses a maintained 90 mm cushion; representative grains
 // are at most 2 mm. Model the optically visible micro-relief, not fake
 // pebbles or a displacement of the original race surface. Pixel-aware
 // fade makes the grains vanish smoothly at race camera distances.
 float grain2=grainCell(uv,500,footprint);
 float aggregates=grainCell(uv*float2(.93,1.07),92,footprint);
 float2 rq=float2(uv.x*3,uv.y*16+sin(uv.x*.23)*.27);
 float ridge=sin(rq.y*6.283185)*(.52+.48*sin(rq.x*.94));
 float rakeFade=(1-smoothstep(.014,.072,footprint))*close;
 float clumps=grainCell(uv*float2(1,.67),21,footprint);
 float micro=(grain2*.82+aggregates*.46+clumps*.31+ridge*rakeFade*.047)*_Soil*close;
 float moisture=courseWetness();
 float3 tint=lerp(float3(.955,.965,1.045),1,_Soil);
 tint+=float3(.09,.025,-.05)*(aggregates+clumps)*_Soil*close;
 float sandDark=1-moisture*.048*_Soil;
 return float4(max(.35,k+micro)*tint*sandDark,1);
} ENDCG } } }
