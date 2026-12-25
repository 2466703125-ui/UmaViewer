Shader "Course/HanshinGlazing" {
Properties{
 _Atlas("Original pane texture",2D)="white"{}
 _Sky("Daylight dome",2D)="white"{}
 _CloudNoise("Cloud field",3D)="white"{}
}
SubShader{Tags{"Queue"="Geometry+7" "RenderType"="Opaque"} Pass{
 Cull Off ZWrite Off ZTest LEqual Offset -1,-1 Blend SrcAlpha OneMinusSrcAlpha
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "SapporoStudy/Wind.hlsl"
 #include "SapporoStudy/ForecastSky.hlsl"
 sampler2D _Atlas,_Sky;
 float3 dropSeed(float2 cell){
  float3 p=frac(cell.xyx*float3(.1031,.103,.0973));p+=dot(p,p.yxz+33.33);return frac((p.xxy+p.yzz)*p.zyx);
 }
 #include "SapporoStudy/BuildingFinish.hlsl"
 struct In{float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float2 room:TEXCOORD1;};
 struct Out{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float2 room:TEXCOORD3;};
 Out vert(In i){Out o;o.p=UnityObjectToClipPos(i.p);o.w=mul(unity_ObjectToWorld,i.p).xyz;o.n=UnityObjectToWorldNormal(i.n);o.uv=i.uv;o.room=i.room;return o;}
 float3 dome(float3 ray,float3 w){
  float2 uv=float2(atan2(ray.x,ray.z)*.15915494+.5,asin(max(.001,ray.y))*.63661977);
  return forecastSky(ray,tex2Dlod(_Sky,float4(uv,0,0)).rgb,w);
 }
 float4 frag(Out i):SV_Target{
  float3 source=tex2D(_Atlas,i.uv).rgb;
  float3 v=normalize(_WorldSpaceCameraPos-i.w),n=normalize(i.n);
  n*=dot(v,n)<0?-1:1;
  float incidence=saturate(dot(v,n));
  float3 axis=normalize(cross(float3(0,1,0),n));
  float2 p=float2(dot(i.w,axis),i.w.y);
  float3 wet=glassDrops(p)*courseWetness();
  float3 rn=normalize(n+axis*wet.x*.19+float3(0,wet.y*.29,0));
  float3 ray=reflect(-v,rn);
  float3 sky=dome(ray,i.w);
  // Reflect a ground horizon if the geometric reflected ray points down.
  float3 grass=lerp(float3(.19,.27,.25),float3(.41,.47,.50),_SapporoWeather.x);
  sky=lerp(grass,sky,smoothstep(-.18,.10,ray.y));
  float fres=.31+.57*pow(1-incidence,2.1);
  float2 slope=-float2(dot(v,axis),v.y)/max(.18,incidence);
  float above=clamp(i.w.y-i.room.x,0,i.room.y);
  float3 room=roomBehindGlass(p,slope,above,max(.3,i.room.y),float2(0,3.1),float3(.24,.31,.33));
  float3 warm=dropSeed(float2(floor(p.x/3.1),round(i.room.x)));
  float lamp=smoothstep(.22,.60,warm.x)*(_SapporoTime.z+.28*_SapporoTime.y);
  room=lerp(room,room*float3(1.38,1.15,.77)+float3(.42,.28,.09),lamp*.82);
  // Retain original mullions and seat silhouettes underneath. No transparent
  // fake facade spanning neighbouring original masonry or roof geometry.
  float pane=smoothstep(.018,.09,source.b-source.r+.015);
  float variation=.91+.14*warm.y;
  float3 transmitted=source*.80+room*.42;
  float3 color=lerp(transmitted,sky*float3(.72,.84,.89)*variation,fres*.70);
  color+=wet.z*float3(.075,.093,.108);
  float indoorLight=lamp*(.31-.19*fres);
  color+=float3(.68,.46,.18)*indoorLight;
  float alpha=pane*(.79+.16*fres);
  return float4(saturate(color),alpha);
 }
 ENDCG
}}}
