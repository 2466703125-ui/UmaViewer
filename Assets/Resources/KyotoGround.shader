Shader "Course/KyotoGround" {
 Properties {
  _MainTex("Yodo albedo",2D)="white"{}
  _Grass("Grass",2D)="gray"{}
  _Herb("Blades",2D)="bump"{}
  _Sand("Aggregate",2D)="gray"{}
  _Rake("Bedding",2D)="bump"{}
  _Rough("Sand roughness",2D)="white"{}
 }
 SubShader { Tags { "Queue"="Geometry" "RenderType"="Opaque" }
  Pass {
   ZWrite On Cull Off
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "SapporoStudy/Cycle.hlsl"
   sampler2D _MainTex,_Grass,_Sand,_Herb,_Rake,_Rough;
   float4 _SapporoWeather;
   #include "KyotoLight.hlsl"
   struct VS {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
   struct PS {float4 p:SV_POSITION;float3 w:TEXCOORD0;float2 uv:TEXCOORD1;float3 n:TEXCOORD2;};
   PS vert(VS i){
    PS o;o.p=UnityObjectToClipPos(i.p);o.w=mul(unity_ObjectToWorld,i.p).xyz;
    o.n=UnityObjectToWorldNormal(i.n);o.uv=i.uv;return o;
   }
   float hash(float2 p){
    float3 k=frac(p.xyx*.1031);k+=dot(k,k.yzx+33.33);
    return frac((k.x+k.y)*k.z);
   }
   float noise2d(float2 p){
    float2 k=floor(p),f=frac(p);f=f*f*(3-2*f);
    return lerp(lerp(hash(k),hash(k+float2(1,0)),f.x),
                lerp(hash(k+float2(0,1)),hash(k+1),f.x),f.y)-.5;
   }
   float pavingJoint(float2 q,float2 pixel,float2 radius){
    float2 edge=abs(frac(q+.5)-.5);
    float2 g=(1-smoothstep(radius,radius+pixel,edge))*min(1,radius*2/pixel);
    return max(g.x,g.y);
   }
   float4 frag(PS i):SV_Target{
    // Some unlit sections were exported without a normal stream. Derive
    // their actual slope without mutating vertices shared by F8 and physics.
    float3 face=cross(ddy(i.w),ddx(i.w));
    float3 n=face*rsqrt(max(1.e-20,dot(face,face)));
    if(n.y<-.79)n=-n;
    float3 sun=courseSun(),v=normalize(_WorldSpaceCameraPos-i.w);
    float2 t=i.uv,p=i.w.xz;
    float2 q=float2(dot(p,float2(.98836151,-.15212339)),dot(p,float2(.15212339,.98836151)));
    float2 footprint=max(.0003,fwidth(q));
    float pixel=max(footprint.x,footprint.y);
    float detail=1-smoothstep(.058,.36,pixel);
    float3 tex=tex2D(_MainTex,t).rgb;
    float3 c=tex*(.82+.21*saturate(dot(n,sun))+.14*max(n.y,0));
    bool floorFace=abs(n.y)>.79 && i.w.y<4.55;
    // Only retile known, unlettered rectangles of the 10008 atlas.
    // The winner carpet, emblems, boards and buildings keep their art.
    bool grass=t.x>.2818&&t.x<.364&&t.y>.418&&t.y<.501;
    bool track=t.x>.059&&t.x<.262&&t.y>.193&&t.y<.239;
    bool brick=(t.x>.747&&t.y>.414&&t.y<.570)||(t.x>.618&&t.x<.702&&t.y>.868);
    bool pavers=t.x>.686&&t.y>.317&&t.y<.413;
    float rain=_SapporoWeather.y;
    [branch] if(floorFace&&(grass||track||brick||pavers)){
     float2 a=float2(q.x*.81+q.y*.586,q.y*.81-q.x*.586);
     float2 b=float2(-q.x*.396+q.y*.918,q.x*.918+q.y*.396);
     float variation=noise2d(q*.112)*.14+noise2d(a*.62)*.077;
     float3 wt=float3(.255,.592,.153);
     float3 s=tex2D(_Sand,a*.85).rgb;
     float rough=tex2D(_Rough,a*.85).r;
     float2 rake=tex2D(_Rake,a*.85).rg*2-1;
     float gravel=dot(s-tex2D(_Sand,b*.6).rgb,wt)+.2*dot(rake,sun.xz);
     float glint=pow(1-saturate(v.y),4)*rain*(1-rough);
     [branch] if(grass||track){
      float2 g=b*1.13;
      float veg=dot(tex2D(_Grass,g).rgb-tex2D(_Grass,a*.727).rgb,wt);
      float2 h=tex2D(_Herb,g).rg*2-1;
      float grain=dot(h,sun.xz)*.3+veg*1.42;
      float4 micro=tex2D(_YodoFiber,b/.96);
      float blade=micro.r-.50;
      float3 lawn=float3(.325,.462,.18)*(1+variation+detail*clamp(grain,-.40,.42)+.52*blade);
      lawn+=noise2d(b*.27)*float3(.043,.027,-.031);
      float3 path=float3(.713,.610,.465)*(1+.51*variation+detail*clamp(1.12*gravel+.45*(micro.b-.5),-.32,.34));
      path+=glint*.086;
      float green=grass?1:smoothstep(.003,.105,tex.g-tex.r+.026*noise2d(a*1.8));
      c=yodoGroundLight(i.w,lerp(path,lawn,green));
     }else{
      float2 size=brick?float2(.25,.125):float2(.45,.30);
      float2 u=q/size;float2 fp=footprint/size;
      if(brick)u.x+=.5*fmod(abs(floor(u.y)),2.);
      float joint=pavingJoint(u,fp,float2(.003,.003)/size);
      float wear=hash(floor(u))-.5;
      float speckle=tex2D(_YodoFiber,q*1.32).a-.5;
      float fadeJoints=1-smoothstep(.18,.91,max(fp.x,fp.y));
      float3 stone=brick?float3(.662,.568,.476):float3(.696,.666,.599);
      c=stone*(1+variation*.42+detail*(gravel*.49+.076*speckle)+fadeJoints*(wear*.133-joint*.245));
      c+=fadeJoints*wear*float3(.031,.002,-.037)+glint*.16;
     }
    }
    float haze=.175*smoothstep(180,2400,distance(i.w,_WorldSpaceCameraPos));
    return float4(lerp(c,float3(.58,.66,.70),haze),1);
   }
   ENDCG
  }
 }
}
