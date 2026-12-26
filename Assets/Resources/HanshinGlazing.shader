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
  // Work in the native 10-lite UV bay. A tiny, coherent normal error per
  // pane breaks a single reflected horizon without crawling over the glass.
  float paneIndex=(i.uv.x-.5009)/.01612;
  float x=dot(i.w.xz,float2(.95246,-.30465));
  float level=round(i.room.x);
  float3 paneId=dropSeed(float2(floor(paneIndex),level));
  float3 group=dropSeed(float2(floor(x/4.65),level));
  float above=clamp(i.w.y-i.room.x,0,i.room.y);
  float y=above/max(.3,i.room.y);
  float warp=(frac(paneIndex)-.5)*.016;
  float3 rn=normalize(n+axis*(wet.x*.19+.026*(paneId.g-.5)+warp)
    +float3(0,wet.y*.29+.024*(paneId.x-.5)+.015*(y-.5),0));
  float3 ray=reflect(-v,rn);
  float3 sky=dome(ray,i.w);
  float3 ground=lerp(float3(.115,.18,.153),float3(.265,.30,.302),_SapporoWeather.x);
  float horizon=.036+.009*sin(ray.x*58+ray.z*18)+.021*sin(ray.z*17);
  sky=lerp(ground,sky,smoothstep(horizon-.075,horizon+.018,ray.y));
  float fres=.27+.59*pow(1-incidence,2.45);
  float2 slope=-float2(dot(v,axis),v.y)/max(.18,incidence);
  float3 room=roomBehindGlass(p,slope,above,max(.3,i.room.y),float2(0,3.1),float3(.21,.24,.23));
  float3 warm=dropSeed(float2(floor(x/3.1),level));
  float lamp=smoothstep(.26,.58,warm.x)*(_SapporoTime.z+.28*_SapporoTime.y);
  float2 interior=float2(x+1.16*slope.x,above+1.16*slope.y);
  float blinds=smoothstep(.56,.86,group.g)*smoothstep(.82-.49*group.b,.84-.49*group.b,y);
  float slat=sin(interior.y*78.)*(1-smoothstep(.019,.061,fwidth(interior.y)));
  room=lerp(room,float3(.51,.479,.408)*(.88+.12*slat),blinds*.73);
  float lampLine=(1-smoothstep(.017,.062+fwidth(interior.y),abs(interior.y-i.room.y+.395)))*
    smoothstep(.05,.18,abs(frac(interior.x/3.1)-.5));
  float3 transmitted=source*float3(.29,.242,.212)+room*(.53+.21*warm.g);
  transmitted+=float3(.98,.845,.604)*(.43*lampLine+.19*lamp);
  float head=1-.33*smoothstep(.68,1,y);
  float3 color=lerp(transmitted,sky*float3(.775,.875,.895),fres);
  color*=head*(.90+.135*paneId.b+.081*group.x);
  float edge=abs(frac(paneIndex+.5)-.5);
  color*=1-.24*(1-smoothstep(.018,.044+fwidth(paneIndex)*.24,edge))*(1-smoothstep(.27,.7,fwidth(paneIndex)));
  color+=wet.z*float3(.075,.093,.108);
  return float4(saturate(color),.955);
 }
 ENDCG
}}}
