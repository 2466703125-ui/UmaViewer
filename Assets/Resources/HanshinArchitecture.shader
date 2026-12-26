Shader "Course/HanshinArchitecture" {
 SubShader { Tags {"Queue"="Geometry+5" "RenderType"="Opaque"} Pass {
  Cull Off ZWrite On ZTest LEqual
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
 #include "HanshinCanopy.hlsl"
  #include "SapporoStudy/Cycle.hlsl"
  #include "SapporoStudy/Wind.hlsl"
  sampler2D _StandOcclusion;
  struct In{float4 p:POSITION;float3 n:NORMAL;float4 col:COLOR;};
  struct Out{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 col:COLOR;};
  Out vert(In i){Out o;o.p=UnityObjectToClipPos(i.p);o.w=mul(unity_ObjectToWorld,i.p).xyz;o.n=UnityObjectToWorldNormal(i.n);o.col=i.col;return o;}
  float hash(float2 p){float3 f=frac(p.xyx*.1031);f+=dot(f,f.yzx+33.33);return frac((f.x+f.y)*f.z);}
  float fieldNoise(float2 p){
   float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
   return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
  }
  float groutLine(float2 q,float width){
   float2 d=min(frac(q),1-frac(q)),blur=max(.001,fwidth(q));
   return 1-saturate(min(smoothstep(width,width+blur.x,d.x),smoothstep(width,width+blur.y,d.y)));
  }
  #include "HanshinInterior.hlsl"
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
    float r=fieldNoise(uv*3.1);c*=.89+.19*r+.12*fieldNoise(uv*19)*(1-smoothstep(.025,.12,pixel));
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
    c*=.92+.12*fieldNoise(uv*4)+.14*(hash(floor(uv*53))-.5)*(1-smoothstep(.02,.12,pixel));
   }else if(kind==7){
    float2 q=uv*float2(.83,1.48);float seam=groutLine(q,.012)*(1-smoothstep(.12,.80,pixel));
    c*=1-.10*seam+.035*(hash(floor(q))-.5);
   }else if(kind==8){
    float2 q=uv*float2(4.0,6.0);q.x+=floor(q.y)*.5;
    float grout=groutLine(q,.04)*(1-smoothstep(.13,.55,pixel));
    float tint=hash(floor(q));c*=1-.18*grout+.13*(tint-.5);
   }else if(kind==9){c*=.93+.07*hash(floor(uv*17));c+=float3(.15,.14,.10)*_SapporoTime.z;diffuse=1;}
   else if(kind==10){
    float2 p=uv*float2(1.8,28);
    float grain=sin(p.y+sin(p.x*3.1)*.63+hash(floor(p*.21))*.47);
    c*=.94+.07*grain*(1-smoothstep(.02,.11,pixel));
   }else if(kind==11){
    float fiber=hash(floor(uv*37));
    c*=.99+.035*fiber*(1-smoothstep(.01,.07,pixel));
    float rib=groutLine(uv*.42,.0065)*(1-smoothstep(.06,.41,pixel));
    float light=.5+.5*dot(n,sun);
    c*=float3(.986,.994,1.02)*(.975+.041*fieldNoise(uv*.31)-.10*rib);
    diffuse=.70+.168*light-.066*_SapporoWeather.x;
   }else if(kind==12){
    float2 bumps=frac(uv*16)-.5;
    c*=.90+.17*smoothstep(.29,.095,length(bumps))*(1-smoothstep(.018,.061,pixel));
   }else if(kind>=21 && kind<=23){
    float proximity=1-smoothstep(.007,.048,pixel);
    float2 p=float2(uv.x,uv.y+uv.x*(uv.x>175?.06:-.019));
    float2 tile=p*(kind==21?float2(1.02,1.25):float2(2.02,3.03));
    if(kind==22)tile.x+=.5*floor(tile.y);
    float2 edgeDist=.5-abs(frac(tile)-.5);
    float joint=min(edgeDist.x,edgeDist.y);
    float shadow=1-smoothstep(.004,.009+2.2*pixel,joint);
    float lip=smoothstep(.007,.013,joint)*(1-smoothstep(.014,.033,joint));
    float aggregate=hash(floor(p*134))-.5;
    float paverTint=fieldNoise(p*3.7)-.5;
    if(kind==23){
       float slot=abs(frac(p.y*26)-.5);
       float edge=smoothstep(.20,.28,slot)*(1-smoothstep(.28,.39,slot));
       float slots=1-smoothstep(.14,.245,slot);
       c*=.81+proximity*(-.54*slots+.38*edge+.14*aggregate);
       c+=.086*pow(saturate(dot(n,normalize(v+sun))),21);
    }else{
       float shell=hash(floor(tile))-.5;
       float grain=(kind==21?.36:.22)*aggregate;
       float rain=courseWetness();
       c*=1+.089*shell+.085*paverTint+grain*proximity;
       c*=1+(.127*lip-.29*shadow)*(1-smoothstep(.016,.092,pixel));
       float skim=pow(1-abs(dot(n,v)),4);
       c+=float3(.075,.081,.091)*skim*(.51+rain)*(1-.67*shadow);
    }
   }else if(kind==13){
    float2 plan=i.w.xz;
    float m=fieldNoise(plan*.011),l=fieldNoise(plan*.065);
    float wood=smoothstep(18,86,i.w.y+32*(m-.5));
    c=lerp(float3(.433,.475,.355),float3(.211,.312,.236),wood);
    c*=.79+.24*m+.15*l+.106*fieldNoise(plan*.32)*(1-smoothstep(.5,5,pixel));
    diffuse=.52+.57*saturate(dot(sun,n));
   }else if(kind==14){
    c*=.91+.09*hash(floor(i.w.xz*.58));
   }else if(kind==15){
    float2 t=abs(n.x)>abs(n.z)?float2(0,1):float2(1,0);
    float2 p=float2(dot(i.w.xz,t)*.375,i.w.y/3.12);
    float layer=hash(floor(p));
    p.x+=floor(p.y)*.04;
    float fuzz=clamp(fwidth(p.x)+fwidth(p.y),.012,.34);
    float2 edge=abs(frac(p)-.5)*float2(.88+.40*layer,1.22);
    float pane=1-smoothstep(.226-fuzz*.5,.226+fuzz*.5,max(edge.x,edge.y));
    float glow=step(.73,hash(floor(p)))*_SapporoTime.z;
    c=lerp(c,lerp(float3(.22,.295,.32),float3(1.45,1.16,.72),glow),pane*(.41+.44*layer));
    c*=.92+.08*smoothstep(.0,.22,frac(p.y));
    diffuse*=.92+.08*abs(n.y);
   }else if(kind==16){
    c*=.94+.08*hash(floor(i.w.xz*9))*(1-smoothstep(.03,.25,pixel));
   }else if(kind==17){
    c+=.05*sin(i.w.x*.76+_Time.y+i.w.z*1.4);
    c=lerp(c,float3(.55,.68,.77),.6*pow(1-abs(dot(n,v)),3));
   }
   if(kind==18||kind==19){
    float2 twig=i.w.xz+float2(.443,.887)*i.w.y;
    float2 bud=i.w.xy+float2(.75,-.51)*i.w.z;
    float edges=.57*fieldNoise(twig*5.7)+.43*fieldNoise(bud*7.9);
    float leaf=fieldNoise((bud+edges*.117)*17.3);
    float tips=saturate(1-abs(dot(v,n)));
    float proximity=1-smoothstep(24,72,distance(_WorldSpaceCameraPos,i.w));
    if(kind==18)clip(.44*leaf+.56*edges-(.26+.28*tips)*proximity);
    float dist=distance(_WorldSpaceCameraPos,i.w);
    float canopy=fieldShade(i.w+n*.13,_SapporoTime);
    float fleck=(leaf-.5)*(1-smoothstep(8,45,dist));
    c*=.88+.28*fieldNoise(twig*1.43)+.91*(edges-.5)+fleck*.69;
    float wrap=saturate((dot(n,sun)+.5)*.67);
    float through=pow(saturate(dot(-v,sun)),3);
    diffuse=(.55+.66*wrap+.12*through)*(1-canopy*.19);
    if(kind==19)diffuse+=.26;
    c+=float3(.027,.035,.023)*through;
   }
   float2 district=fieldUV(i.w.xz);
   if((kind<13||kind>=21) && _FieldActive>.5 && all(district>0) && all(district<1)){
    float canopy=fieldRoof(i.w);
    float shade=fieldShade(i.w+n*.055,_SapporoTime);
    float2 plan=float2(dot(i.w.xz,float2(.95246,-.30465)),dot(i.w.xz,float2(.30465,.95246)));
    float tunnel=step(534.9,i.w.x)*step(i.w.x,650.1)*step(abs(i.w.z-378),5.21)*step(i.w.y,-1.54);
    float pool=pow(saturate(.5+.5*cos((i.w.x-537)*1.570796)),2)*tunnel;
    if(kind==9)diffuse=1.16+_SapporoTime.z*1.42;
    else if(kind!=11){
     float wet=(1-canopy)*_SapporoWeather.y;
     float3 halfway=normalize(v+sun);
     float metal=step(abs(kind-3),.25);
     float rough=lerp(.76,.29,max(metal,wet));
     float ndh=saturate(dot(n,halfway));
     float a2=rough*rough*rough*rough;
     float denom=ndh*ndh*(a2-1)+1;
     c+=min(.28,a2*.012/(denom*denom+.00012))*(.27+.73*max(metal,wet))*(1-shade);
     diffuse*=1-.30*shade*(1-_SapporoWeather.x*.74)*(1-_SapporoTime.z)-.095*canopy;
     diffuse+=canopy*_SapporoTime.z*.148;
     diffuse=lerp(diffuse,.82+.19*pool+.015*_SapporoTime.z,tunnel);
     if(kind==3)diffuse+=.071*(1-_SapporoWeather.x);
     if(kind==1||kind==7||kind==0){
      float grit=(hash(floor(uv*41))-.5)*(1-smoothstep(.016,.09,pixel));
      float stain=fieldNoise(uv*float2(2.55,.28))-.5;
      c*=1-.11*saturate(.41-stain)*saturate(1-abs(n.y));
      c*=1-.055*fieldNoise(uv*.33);
      c*=1+.065*grit+.042*stain;
      c*=1-.16*(1-abs(n.y))*exp(-4*abs(i.w.y));
      if(n.y>.8 && kind==1){
       float edge=saturate(1-abs(abs(i.w.z-378)-5)*.65)*tunnel;
       float3 lamp=pow(saturate(dot(reflect(-v,n),normalize(float3(.05,1,-.31)))),12)*float3(.059,.054,.043);
       c=c*(1-edge*.18)+lamp*canopy;
      }
     }
    }
   }
   float haze=smoothstep(180,2400,distance(_WorldSpaceCameraPos,i.w))*.175;
   float3 surface=c*diffuse;
   float2 hall=standPlane(i.w);
   if(_FieldActive>.5 && hall.y>179 && hall.y<231 && hall.x>0 && hall.x<332 && i.w.y<8.4){
      float exposure=1-smoothstep(40,130,distance(i.w,_WorldSpaceCameraPos));
      if(kind==2||kind==3){
         float rim=pow(1-saturate(abs(dot(n,v))),3.25);
         float3 sky=lerp(float3(.082,.073,.049),float3(.130,.162,.19),smoothstep(-.23,.38,reflect(-v,n).y));
         surface+=sky*rim*(kind==2?.42:1.)*(.7+.3*exposure);
         surface*=.988+.027*fieldNoise(uv*18)*exposure;
      }else if(kind==7||kind==0){
         float seams=groutLine(uv*float2(.82,1.48),.0045);
         float dust=fieldNoise(uv*float2(7.1,.71))-.5;
         float aggregate=hash(floor(uv*154))-.5;
         float mottling=fieldNoise(uv*1.55)-.5;
         surface*=1+exposure*(dust*.067+mottling*.071+(.16*aggregate-.099*seams)*(1-smoothstep(.007,.054,pixel)));
      }
   }
   if(_FieldActive>.5 && (kind<11||kind==20) && hall.x>17 && hall.x<322 &&
      hall.y>229.75 && hall.y<258.4 && i.w.y>-.1 && i.w.y<32.8){
      float dist=distance(_WorldSpaceCameraPos,i.w);
      float nearHall=1.-smoothstep(78.,151.,dist);
      if(nearHall>0)surface=lerp(surface,hallFinish(surface,i.col.rgb,i.w,n,v,kind,hall,pixel),nearHall);
   } else if(_FieldActive>.5 && kind==1 && hall.x>10 && hall.x<330 && hall.y>=258.4 &&
             hall.y<279.5 && n.y>.8 && (abs(i.w.y)<.078||abs(i.w.y-5.55)<.078)){
      surface*=1.-tex2Dlod(_StandOcclusion,float4(hallUV(hall,step(3.,i.w.y)),0,0)).r;
   }
   // Reserve peak values for emissive light and signs in the LDR camera
   // buffer. White tiles and plaster must not trigger the lighting pass.
   if(_FieldActive>.5&&kind!=9)surface=min(surface,lerp(2.6,.83,_SapporoTime.z));
   return float4(lerp(surface,float3(.58,.66,.70),haze),1);
  }
  ENDCG
 }}
}
