Shader "Course/HanshinNature" {
Properties { _PlantAtlas("Native hedge atlas",2D)="white"{} }
SubShader { Tags {"Queue"="Geometry+6" "RenderType"="Opaque"} Pass {
 Cull Off ZWrite On ZTest LEqual
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "SapporoStudy/Cycle.hlsl"
 #include "SapporoStudy/Wind.hlsl"
 #include "SapporoStudy/WalkerProjection.hlsl"
 sampler2D _WalkerMask;float _HanshinGrassShadow;
 sampler2D _PlantAtlas;
 struct In {float4 p:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 mode:TEXCOORD0;float3 offset:TEXCOORD1;float2 atlas:TEXCOORD2;};
 struct Out {float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;float2 mode:TEXCOORD2;float2 atlas:TEXCOORD3;};
 Out vert(In i){
  Out o;float kind=i.mode.y;float3 anchor=i.p.xyz-i.offset;
  float3 world=mul(unity_ObjectToWorld,float4(anchor,1)).xyz;
  float d=distance(_WorldSpaceCameraPos,world);
  float fade=kind<.5?(kind>.1?1-smoothstep(4.2,7.8,d):1-smoothstep(11,24,d)):kind<1.5?(kind>1.1?1-smoothstep(4.3,7.8,d):1-smoothstep(14,23,d)):1;
  // Fade actual geometry to its anchored surface instead of switching a
  // large rect abruptly. Never move the root out of the native terrain.
  i.p.xyz=anchor+i.offset*fade;
  if(kind<2.5){
   float2 axis=courseWindDirection();
   float gust=sin(dot(world.xz,float2(.54,.37))-_SapporoWeather.w*2.64);
   float ripple=sin(dot(world.xz,float2(1.91,1.45))-_SapporoWeather.w*4.37);
   float amount=kind<.5?.029:kind<1.5?.012:.031;
   float2 shift=axis*(.25+.54*gust+.21*ripple)+float2(-axis.y,axis.x)*ripple*.21;
   float w=_SapporoWind.z*amount*i.mode.x*fade*(1-.55*_SapporoWeather.z);
   i.p.xyz+=mul((float3x3)unity_WorldToObject,float3(shift.x,0,shift.y)*w);
  }
  o.w=mul(unity_ObjectToWorld,i.p).xyz;o.p=UnityObjectToClipPos(i.p);
  o.n=UnityObjectToWorldNormal(i.n);o.c=i.c;o.mode=i.mode;o.atlas=i.atlas;return o;
 }
 float hash(float3 p){p=frac(p*.1031);p+=dot(p,p.zxy+33.33);return frac((p.x+p.y)*p.z);}
 float4 frag(Out i):SV_Target {
  float kind=i.mode.y;float3 n=normalize(i.n),sun=courseSun(),v=normalize(_WorldSpaceCameraPos-i.w);
  float wet=courseWetness();float exposure=kind<.5?.91+.09*abs(dot(n,sun)):.82+.18*abs(dot(n,sun));
  float3 c=i.c.rgb*exposure;
  if(kind>2.10&&kind<2.45){
    // Smaller foliage-scale shading on smooth crown skins instead of
    // obvious boulder-like flat polygons. Real folded leaves provide depth.
    float3 p=i.w*13.0;float footprint=max(length(ddx(p)),length(ddy(p)));
    float fine=(hash(floor(p))-.5)*(1-smoothstep(.35,2.3,footprint));
    float mottling=.045*sin(i.w.x*5.0+sin(i.w.y*4.7))*cos(i.w.z*5.9);
    c*=.94+.22*fine+mottling;
  }

  if(kind>=.5&&kind<1.5){
    // The foliage island already provides the hue and the surface's broad
    // dark-light gradient. Actual native UV preserves that appearance,
    // while the geometry contributes a curved lamina and mild veining.
    float3 source=tex2D(_PlantAtlas,i.atlas).rgb;
    float3 tint=lerp(source,i.c.rgb,.30);
    // Green foliage sees diffuse light on both sides, not black backs of
    // little cards, and the leaf rib retains subtle bright specularity.
    c=tint*(.95+.13*abs(dot(n,sun)));
    float ridge=pow(saturate(abs(dot(n,normalize(v+sun)))),18);
    c+=ridge*float3(.014,.021,.008);
  }
  if(kind<2.5){
   c*=lerp(1,.74,wet);
   float s=pow(saturate(abs(dot(n,normalize(sun+v)))),25);
   c+=s*wet*float3(.050,.064,.037);
   // Thin, patchy snow on upward leaf faces; climate composite still
   // supplies the existing full-screen weather and time balance.
   float snow=_SapporoWeather.z*saturate((n.y+.13)*1.2)*smoothstep(.18,.82,hash(floor(i.w*23)));
   if(kind<.5)snow=_SapporoWeather.z*(.30+.46*i.mode.x);
   c=lerp(c,float3(.78,.85,.84),snow*.8);
  }else{
   float grain=.5+.5*sin(i.w.y*1.8+sin(i.w.x*85+i.w.z*32));
   c*=.83+.19*grain;
  }
  // Near blades receive the same world-space animated silhouette as the
 // native turf below; grass occupies its own depth and is not a flat decal.
 if(_HanshinGrassShadow>.5&&_WalkerOrigin.w>.5&&kind<.5){
    float3 local=i.w-_WalkerOrigin.xyz;
    [branch]if(abs(local.y)<.38&&dot(local.xz,local.xz)<49){
        float2 p=walkerUV(i.w),t=float2(.0034,.0017);
        float silhouette=.25*(tex2Dlod(_WalkerMask,float4(p+t,0,0)).r+tex2Dlod(_WalkerMask,float4(p-t,0,0)).r+tex2Dlod(_WalkerMask,float4(p+t.yx*float2(-1,1),0,0)).r+tex2Dlod(_WalkerMask,float4(p-t.yx*float2(-1,1),0,0)).r);
        float contact=.38*exp2(-9*dot(local,local))*(1-smoothstep(1,1.35,_WalkerOrigin.w));
        float caster=silhouette*(.56-.38*_SapporoWeather.x)*(1-.7*_SapporoTime.z);
        c*=1-(1-smoothstep(.17,.38,abs(local.y)))*max(contact,caster);
    }
 }
 float haze=smoothstep(35,210,distance(_WorldSpaceCameraPos,i.w))*.22;
  return float4(lerp(c,float3(.50,.60,.63),haze),1);
 }
 ENDCG
}}}
