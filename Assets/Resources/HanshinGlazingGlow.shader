Shader "Course/HanshinGlazingGlow" {
Properties{_Atlas("Native pane texture",2D)="white"{}}
SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"} Pass{
 Cull Off ZWrite Off ZTest LEqual Offset -1,-1 Blend One One
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "SapporoStudy/Cycle.hlsl"
 #include "SapporoStudy/Wind.hlsl"
 sampler2D _Atlas;
 struct In{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float2 room:TEXCOORD1;};
 struct Out{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float2 room:TEXCOORD3;};
 Out vert(In i){Out o;o.p=UnityObjectToClipPos(i.p);o.w=mul(unity_ObjectToWorld,i.p).xyz;o.n=UnityObjectToWorldNormal(i.n);o.uv=i.uv;o.room=i.room;return o;}
 float3 seed(float2 cell){float3 p=frac(cell.xyx*float3(.1031,.103,.0973));p+=dot(p,p.yxz+33.33);return frac((p.xxy+p.yzz)*p.zyx);}
 float4 frag(Out i):SV_Target{
  float night=_SapporoTime.z+.36*_SapporoTime.y;
  if(night<.005)discard;
  float3 source=tex2D(_Atlas,i.uv).rgb;
  float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w);
  float x=dot(i.w.xz,float2(.95246,-.30465))/3.1;
  float3 r=seed(float2(floor(x),round(i.room.x)));
  float lit=smoothstep(.26,.58,r.x);
  float panes=(i.uv.x-.5009)/.01612;
  float paneLight=.75+.25*seed(float2(floor(panes),round(i.room.x))).b;
  float pane=smoothstep(.016,.09,source.b-source.r+.013);
  float u=frac(x),y=saturate((i.w.y-i.room.x)/max(.2,i.room.y));
  float edge=min(u,1-u);float frame=smoothstep(.015,.065+fwidth(x),edge);
  float toplight=lerp(.48,1,smoothstep(.1,.92,y));
  float shade=lerp(.70,1,smoothstep(.09,.78,r.y));
  float facing=lerp(.54,1,saturate(abs(dot(v,n))));
  float energy=.57*paneLight*night*lit*pane*frame*toplight*shade*facing*(1-.18*_SapporoWeather.x);
  energy*=lerp(1,.60,smoothstep(250,900,distance(_WorldSpaceCameraPos,i.w)));
  return float4(float3(.82,.61,.34)*energy,0);
 }
 ENDCG
}}}
