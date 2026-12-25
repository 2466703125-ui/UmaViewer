Shader "Course/HanshinContactShadow" {
Properties {
 [HideInInspector] _ReceiverDepth("Depth test",Float)=4
 [HideInInspector] _ReceiverOffset("Depth bias",Float)=-1
}
SubShader{Tags{"Queue"="Transparent" "RenderType"="Transparent"} Pass{
 // The stock ground and this receiver use different vertex programs. Exact
 // depth equality flips for the whole triangle with camera motion/MSAA.
 // One conservative raster depth unit rejects foreground feet and rails.
 Cull Off ZWrite Off ZTest [_ReceiverDepth] Offset [_ReceiverOffset],[_ReceiverOffset] Blend DstColor Zero
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "SapporoStudy/Cycle.hlsl"
 #include "SapporoStudy/Wind.hlsl"
 #include "SapporoStudy/WalkerProjection.hlsl"
 sampler2D _WalkerMask;
 struct Out {float4 p:SV_POSITION;float3 w:TEXCOORD0;};
 Out vert(appdata_base i){Out o;o.p=UnityObjectToClipPos(i.vertex);o.w=mul(unity_ObjectToWorld,i.vertex).xyz;return o;}
 float4 frag(Out i):SV_Target{
  // Actual original receiver faces, not arbitrary screen pixels. The depth
  // comparison rejects shoes, limbs, rails and everything in front of terrain.
  if(_WalkerOrigin.w<.5)discard;
  float3 local=i.w-_WalkerOrigin.xyz;
  if(abs(local.y)>.38||dot(local.xz,local.xz)>49)discard;
  float3 n=normalize(cross(ddx(i.w),ddy(i.w)));
  float receiver=(1-smoothstep(.09,.38,abs(local.y)))*smoothstep(.45,.9,abs(n.y));
  float2 p=walkerUV(i.w),t=float2(.0034,.0017);
  float silhouette=.25*(tex2Dlod(_WalkerMask,float4(p+t,0,0)).r+tex2Dlod(_WalkerMask,float4(p-t,0,0)).r+tex2Dlod(_WalkerMask,float4(p+t.yx*float2(-1,1),0,0)).r+tex2Dlod(_WalkerMask,float4(p-t.yx*float2(-1,1),0,0)).r);
  float contact=.38*exp2(-9*dot(local,local))*(1-smoothstep(1,1.35,_WalkerOrigin.w));
  float caster=silhouette*(.56-.38*_SapporoWeather.x)*(1-.7*_SapporoTime.z);
  float k=1-receiver*max(contact,caster);
  return float4(k,k,k,1);
 }
 ENDCG
}}}
