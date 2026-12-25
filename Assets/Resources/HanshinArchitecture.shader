Shader "Course/HanshinArchitecture" {
 SubShader { Tags {"Queue"="Geometry+5" "RenderType"="Opaque"} Pass {
  Cull Off ZWrite On ZTest LEqual
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  #include "SapporoStudy/Cycle.hlsl"
  #include "SapporoStudy/Wind.hlsl"
  struct In{float4 p:POSITION;float3 n:NORMAL;float4 col:COLOR;};
  struct Out{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 col:COLOR;};
  Out vert(In i){Out o;o.p=UnityObjectToClipPos(i.p);o.w=mul(unity_ObjectToWorld,i.p).xyz;o.n=UnityObjectToWorldNormal(i.n);o.col=i.col;return o;}
  float hash(float2 p){float3 f=frac(p.xyx*.1031);f+=dot(f,f.yzx+33.33);return frac((f.x+f.y)*f.z);}
  float groutLine(float2 q,float width){
   float2 d=min(frac(q),1-frac(q)),blur=max(.001,fwidth(q));
   return 1-saturate(min(smoothstep(width,width+blur.x,d.x),smoothstep(width,width+blur.y,d.y)));
  }
  float4 frag(Out i):SV_Target{
   float3 n=normalize(i.n),c=i.col.rgb;float kind=round(i.col.a*255.0);
   float3 v=normalize(_WorldSpaceCameraPos-i.w);float3 sun=courseSun();
   float diffuse=.78+.22*saturate(dot(n,sun));diffuse*=.90+.10*abs(n.y);
   float2 uv=float2(dot(i.w.xz,float2(.95246,-.30465)),dot(i.w.xz,float2(.30465,.95246)));
   if(abs(n.y)<.35) uv=float2(uv.x+uv.y*.19,i.w.y);
   float pixel=max(length(ddx(uv)),length(ddy(uv)));
   if(kind==1){
    float2 q=uv*2.85;float grout=groutLine(q,.028)*(1-smoothstep(.13,.55,pixel));
    float variance=(hash(floor(q))-.5)*.095;
    c*=1-.19*grout+variance+(hash(floor(uv*23))-.5)*.07*(1-smoothstep(.022,.125,pixel));
   }else if(kind==2){
    float3 h=normalize(v+sun);float spec=pow(saturate(dot(n,h)),20)*(.095+.065*courseWetness())*(1-_SapporoWeather.x*.46);
    c+=spec; c*=.94+.06*saturate(abs(dot(v,n)));
   }else if(kind==3){
    c+=pow(saturate(dot(n,normalize(v+sun))),28)*.16;
   }else if(kind==4){
    float r=hash(floor(uv*5.8));c*=.92+.15*r+.08*hash(floor(uv*18))*(1-smoothstep(.025,.12,pixel));
   }else if(kind==5){
    float facing=pow(1-saturate(abs(dot(v,n))),2);
    float3 reflected=reflect(-v,n);
    float cloud=.5+.5*sin(reflected.x*8.0+reflected.y*7.0+cos(reflected.z*4.0)+uv.x*.032);
    float3 sky=lerp(float3(.36,.57,.78),float3(.73,.80,.82),smoothstep(.30,.78,cloud));
    sky=lerp(sky,float3(.50,.57,.63),_SapporoWeather.x);
    sky=lerp(sky,float3(.83,.75,.55),_SapporoTime.x*.33+_SapporoTime.y*.45);
    float interior=(.93+.10*hash(floor(float2(uv.x*.48,uv.y*.22))));
    c=lerp(c*interior,sky,.27+.38*facing);
    float glow=_SapporoTime.z*smoothstep(.32,.72,hash(floor(float2(uv.x*.46,uv.y*.21))));
    c=lerp(c,float3(.54,.45,.27),glow*.45);
   }else if(kind==6){
    c*=.93+.10*hash(floor(uv*5))+.06*hash(floor(uv*30))*(1-smoothstep(.02,.12,pixel));
   }else if(kind==7){
    float2 q=uv*float2(.83,1.48);float seam=groutLine(q,.012)*(1-smoothstep(.12,.80,pixel));
    c*=1-.10*seam+.035*(hash(floor(q))-.5);
   }else if(kind==8){
    float2 q=uv*float2(4.0,6.0);q.x+=floor(q.y)*.5;
    float grout=groutLine(q,.04)*(1-smoothstep(.13,.55,pixel));
    float tint=hash(floor(q));c*=1-.18*grout+.13*(tint-.5);
   }else if(kind==9){c*=.93+.07*hash(floor(uv*17));c+=float3(.15,.14,.10)*_SapporoTime.z;diffuse=1;}
   float haze=smoothstep(180,1000,distance(_WorldSpaceCameraPos,i.w))*.15;
   return float4(lerp(c*diffuse,float3(.58,.66,.70),haze),1);
  }
  ENDCG
 }}
}
