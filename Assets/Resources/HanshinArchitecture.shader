Shader "Course/HanshinArchitecture" {
 SubShader { Tags {"Queue"="Geometry+5" "RenderType"="Opaque"} Pass {
  Cull Off ZWrite On ZTest LEqual
  CGPROGRAM
  #pragma target 3.5
  #pragma multi_compile_local _ CHUKYO_SURFACES
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
 #include "HanshinCanopy.hlsl"
  #include "SapporoStudy/Cycle.hlsl"
  #include "SapporoStudy/Wind.hlsl"
  sampler2D _StandOcclusion, _KawasakiSand, _KawasakiLawn;
  float _KawasakiSite;
float2 seedPair(float2 p){
    float3 v=frac(p.xyx*float3(.1031,.1137,.1099));
    v+=dot(v,v.yzx+33.33);
    return frac((v.xx+v.yz)*v.zy);
}
float hoof(float2 p,float2 forward,float pixel,float pressure){
    // Scattered local impressions left by earlier traffic. An open heel,
    // compacted toe, and rolled lip, all in the LOCAL forward frame.
    // Both the impression and its antialiasing support fit inside the cell.
    float2 q=p*1.21;
    float2 r=seedPair(floor(q)+float2(7,61));
    float2 h=seedPair(floor(q)+float2(17,13));
    float2 d=(frac(q)-.5-(r-.5)*.62)/1.21;
    float2 side=float2(-forward.y,forward.x);
    float2 xy=float2(dot(d,side),dot(d,forward));
    xy+=float2(-xy.y,xy.x)*(h.x-.5)*.47;
    xy*=lerp(.88,1.17,r.y);
    float a=length(xy*float2(1.12,1));
    float aa=clamp(pixel*.63,.001,.012);
    float heel=smoothstep(-.052-aa,-.026+aa,xy.y+.28*abs(xy.x));
    float ring=1-smoothstep(.004,.012+aa,abs(a-.059));
    float lip=1-smoothstep(.002,.008+aa,abs(a-.075));
    float depression=1-smoothstep(.04,.060+aa,a);
    float strength=saturate((pressure*.46+.20-h.y)*5);
    return (.127*lip-.24*ring-.086*depression)*heel*strength*(1-smoothstep(.007,.029,pixel));
}


  struct In{float4 p:POSITION;float3 n:NORMAL;float4 col:COLOR;};
  struct Out{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 col:COLOR;};
  Out vert(In i){Out o;
   if(_FieldActive>2.5 && abs(i.col.a*255-29)<.25){
       float phase=_Time.y*3.85+dot(i.p.xz,float2(1.721,.489))+i.p.y*2.15;
       i.p.xyz+=float3(sin(phase)*.038,cos(phase*1.7)*.079,cos(phase)*.022);
   }
   o.p=UnityObjectToClipPos(i.p);o.w=mul(unity_ObjectToWorld,i.p).xyz;o.n=UnityObjectToWorldNormal(i.n);o.col=i.col;return o;}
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
  #include "TokyoConcourse.hlsl"
  #ifdef CHUKYO_SURFACES
  #include "ChukyoSurfaceFinish.hlsl"
  #endif
  #include "HorsePassage.hlsl"
  #include "InfieldFinish.hlsl"
  #include "KyotoFinish.hlsl"
  #include "KawasakiGrass.hlsl"
  float4 frag(Out i):SV_Target{
   float3 n=normalize(i.n),c=i.col.rgb;float kind=round(i.col.a*255.0);
   float3 v=normalize(_WorldSpaceCameraPos-i.w);float3 sun=courseSun();
   if(kind>=50&&kind<=62){
      float3 lining=infieldFinish(i.w,n,v,c,kind);
      #ifdef CHUKYO_SURFACES
      lining=chukyoFinish(lining,i.w,n,v,kind,tokyoPlan(i.w).xy);
      #endif
      return float4(lining,1);
   }
   if(kind>=40 && kind<=47)return float4(horseFinish(i.w,n,v,c,kind),1);
   float diffuse=.78+.22*saturate(dot(n,sun));diffuse*=.90+.10*abs(n.y);
   float2 uv=_FieldActive>1.5?float2(dot(i.w.xz,float2(.999391,.034899)),dot(i.w.xz,float2(-.034899,.999391))):float2(dot(i.w.xz,float2(.95246,-.30465)),dot(i.w.xz,float2(.30465,.95246)));
   if(_FieldActive>2.5)uv=kyotoPlan(i.w.xz);
   if(abs(n.y)<.35) uv=float2(uv.x+uv.y*.19,i.w.y);
   float pixel=max(length(ddx(uv)),length(ddy(uv)));
   if(_KawasakiSite>.5 && kind==63){
    // Sand follows each local bend. The home spur stays parallel to the
    // rail right through the merge. Keep the aggregate below Nyquist.
    float2 q=float2(-120-i.w.x,112.15-i.w.z);
    float2 centre=float2(clamp(q.x,-274.5,76.5),105);
    float2 radial=q-centre;
    float off=length(radial)-80;
    off=lerp(25-q.y,off,smoothstep(23,30,q.y));
    float grain=fieldNoise(q*93.)-.5;
    float coarse=fieldNoise(q*24.)-.5;
    float nearGrain=1-smoothstep(.003,.027,pixel);
    float longitudinal=sin(off*74.+.61*coarse)*(1-smoothstep(.013,.07,pixel));
    float track=fieldNoise(float2(off*1.8,fieldNoise(q*.073)*1.7));
    float tracks=fieldNoise(float2(off*6.,(q.x+q.y)*5.));
    float2 tangent=normalize(float2(-radial.y,radial.x));
    tangent=normalize(lerp(float2(1,0),tangent,smoothstep(23,30,q.y)));
    float imprint=hoof(q,tangent,pixel,.74);
    float soil=dot(tex2D(_KawasakiSand,q*.29).rgb,float3(.27,.56,.17));
    float closeSoil=dot(tex2D(_KawasakiSand,q*1.18+.14).rgb,float3(.27,.56,.17));
    c*=.79+soil*.36+closeSoil*.13+imprint;
    c*=.879+.111*fieldNoise(q*.33)+.117*track+.04*longitudinal
       +nearGrain*(grain*.40+coarse*.32)-.132*smoothstep(.68,.87,tracks)*(1-smoothstep(.025,.11,pixel));
    c+=.037*pow(1.-saturate(v.y),3.);
   }else if(_KawasakiSite>.5 && kind==64){
    c=KawasakiMownGrass(c,i.w.xz,v,pixel);
   }else if(_KawasakiSite>.5 && kind==65){
    c*=.88+.17*fieldNoise(uv*.64)+.10*fieldNoise(uv*9.)+.18*(fieldNoise(uv*48.)-.5)*(1-smoothstep(.02,.1,pixel));
   }else if(kind==1){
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
   }else if(kind==25){
    // Bark, independent of sawn timber. Two projections keep the ridges
    // continuous around the trunk. Resolve fine furrows only at arm's reach.
    float3 p=i.w;
    float2 a=float2(p.x+.38*p.z,p.y);
    float2 b=float2(p.z-.38*p.x,p.y);
    float mottled=fieldNoise(a*float2(6.7,2.4))+fieldNoise(b*float2(8.1,3.1))-1;
    float nearBark=1-smoothstep(7.,37.,distance(p,_WorldSpaceCameraPos));
    c*=.96+.27*mottled;
    [branch] if(nearBark>.001){
      a.x+=.041*mottled;
      b.x-=.031*mottled;
      float ridge=fieldNoise(a*float2(42.1,3.5))*.53+fieldNoise(b*float2(35.7,4.9))*.47;
      float fiber=fieldNoise(a*float2(132.,13.7))*.45+fieldNoise(b*float2(104.,15.))*.55;
      float crack=1-smoothstep(.011,.097,abs(.48-ridge)+.094*(fiber-.45));
      float flakes=smoothstep(.57,.77,fiber+.15*mottled);
      float lichen=smoothstep(.36,.62,mottled+.36*(fiber-.5));
      c=lerp(c,c.g*float3(1.11,1.18,.88),lichen*.68*nearBark);
      c*=1+nearBark*(.23*(ridge-.5)-.48*crack+.18*flakes+.19*(fiber-.5));
    }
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
   }else if(kind==24){
    float2 tile=float2(dot(i.w.xz,float2(.95246,-.30465)),i.w.y)*float2(4.4,10.8);
    tile.x+=.5*floor(tile.y);
    float close=1-smoothstep(.023,.197,pixel);
    float grain=fieldNoise(i.w.xz*1.31+i.w.y*float2(.026,.055));
    float joint=groutLine(tile,.045)*close;
    float drips=fieldNoise(uv*float2(4.25,.176))-.5;
    c*=.887+.185*grain+.094*drips+.168*close*(hash(floor(tile))-.5);
    c=lerp(c,c*.68+.055,joint);
    c*=.78+.22*smoothstep(0,.58,i.w.y);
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
   }else if(kind==17 && _FieldActive<2.5){
    c+=.05*sin(i.w.x*.76+_Time.y+i.w.z*1.4);
    c=lerp(c,float3(.55,.68,.77),.6*pow(1-abs(dot(n,v)),3));
   }
   if(kind==26 && _KawasakiSite>.5 && abs(n.y)>.75){
    // Horizontal synthetic turf and the award carpet need short, even fibres.
    float2 matUV=i.w.xz;
    float pile=fieldNoise(matUV*7.8);
    float weave=fieldNoise(matUV*float2(96.,79.));
    float fine=1.-smoothstep(.004,.018,pixel);
    c*=.924+.146*pile+.25*(weave-.5)*fine;
    c+=.015*pow(1.-saturate(abs(v.y)),3.);
   }else if(kind==26){
    float2 q=float2(i.w.x+i.w.z*.49,i.w.y+.25*i.w.z);
    float r=fieldNoise(q*float2(13.,5.2));
    float weave=fieldNoise(q*float2(118.,28.));
    c*=.68+.56*r+(.33*weave-.15)*(1.-smoothstep(.012,.035,pixel));
   }else if(kind==28){
    // Crosscut bundles between the taller canes, visible in a side jump.
    float2 p=i.w.xz*16.3;
    float2 cell=floor(p);
    float radial=length(frac(p)-.5);
    float grain=smoothstep(.22,.33,radial)*(1-smoothstep(.38,.49,radial));
    c*=.68+.32*hash(cell)+.83*grain*(1-smoothstep(.01,.05,pixel));
   }else if(kind==27||(_FieldActive>2.5&&kind==17)){
    float2 q=i.w.xz-float2(92.510901,85.285719);
    float2 bed=float2(dot(q,float2(-.957116,.289691)),dot(q,float2(-.289691,-.957116)));
    float edge=min(min(bed.x-.50,3.5-bed.x),8.79-abs(bed.y));
    if(_FieldActive>2.5){
     q=i.w.xz-float2(-128.10415,75.15937);
     bed=float2(dot(q,float2(.98894066,-.14831173)),dot(q,float2(.14831173,.98894066)));
     edge=kind==27?min(min(bed.x-.50,3.20-bed.x),8.42-abs(bed.y)):1.0;
    }
    float t=_Time.y;
    float2 ripples=float2(fieldNoise(bed*float2(3.3,12.1)+float2(t,.36*t)),
                          fieldNoise(bed*float2(17.2,2.6)+float2(-.64*t,t)));
    float rain=_SapporoWeather.y;
    float2 grad=(ripples-.5)*(.088+.09*rain);
    float2 spot=bed*6.3, l=frac(spot)-.5;
    float drop=frac(t*1.56+hash(floor(spot)));
    float ring=length(l)-drop*.48;
    grad+=rain*.125*l*sin(78*ring)*saturate(1-abs(ring)*9)*(1-drop)*(1-smoothstep(.01,.03,pixel));
    float3 facing=normalize(float3(grad.x,1,grad.y));
    float fres=pow(1-saturate(dot(v,facing)),4.3);
    float shine=pow(saturate(dot(reflect(-v,facing),sun)),132);
    float murk=fieldNoise(bed*13.6);
    float3 horizon=lerp(float3(.13,.19,.125),float3(.437,.607,.735),smoothstep(-.11,.24,reflect(-v,facing).y));
    c=lerp(c*(.67+.31*murk),horizon,.16+.76*fres)+.55*shine*(1-rain);
    c*=.53+.47*smoothstep(.013,.29,edge);
    c+=.083*(1-smoothstep(.01,.034,abs(edge-.044)));
   }
   if(kind==18||kind==19){
    float dist=distance(_WorldSpaceCameraPos,i.w);
    float nearField=1-smoothstep(30,100,dist);
    float3 q=i.w;
    float2 twig=q.xz+float2(.443,.887)*q.y;
    float2 bud=q.xy+float2(.75,-.51)*q.z;
    float canopy=fieldShade(q+n*.13,_SapporoTime);
    bool blossom=i.col.r>i.col.g*1.07;
    // Mix three independent projections so underside branches do not
    // show parallel streaks. Near clusters resolve into buds and air.
    float scale=lerp(2.8,17.,nearField);
    float coarse=.5*fieldNoise(twig*3.6)+.5*fieldNoise(bud*4.7);
    float fleck=fieldNoise((q.yz+q.x*float2(-.592,.252))*scale*2.76);
    float sprig=.38*fieldNoise(twig*scale)+.32*fieldNoise(bud*scale*1.48)+.3*fleck;
    float edge=1-saturate(abs(dot(v,n)));
    if(kind==18){
        float density=.66*sprig+.34*coarse;
        float cut=blossom?.567:.429;
        clip(density-(cut+edge*.169)*lerp(.39,1,nearField));
        float mixTone=saturate((.40*coarse+.60*fleck)*1.53-.23);
        c*=lerp(.59,1.09,mixTone);
        if(blossom)c=lerp(c,float3(.57,.332,.369),.22);
        float sunlight=saturate(.42+.36*n.y+.25*dot(n,sun));
        diffuse=(.67+.325*sunlight+.054*mixTone)*(1-.216*canopy);
    }else{
        diffuse=(.79+.24*abs(dot(n,sun))+.085*fleck)*(1-.155*canopy);
    }
    c+=float3(.03,.022,.016)*pow(saturate(dot(-v,sun)),4);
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
   if(_FieldActive>1.5&&kind==30&&abs(n.y)<.4){
      float2 a=float2(dot(i.w.xz,float2(n.z,-n.x))*.4,i.w.y/3.16);
      float2 box=abs(frac(a)-.5);
      float blur=clamp(pixel*.15,.018,.23);
      float2 opening=1-smoothstep(float2(.285,.246)-blur,float2(.285,.246)+blur,box);
      float scatter=hash(floor(a));
      float3 tint=lerp(float3(.2,.25,.27),float3(.31,.395,.44),scatter);
      tint+=step(.66,scatter)*_SapporoTime.z*float3(.88,.70,.42);
      c=lerp(c,tint,opening.x*opening.y);
      c*=.93+.07*saturate(12.*box.y);
   }
   if(_FieldActive>1.5&&kind==31){
      float m=fieldNoise(i.w.xz*.026);
      float q=fieldNoise(i.w.xz*.18);
      c*=.81+.26*m+.116*q;
      if(_FieldActive>2.5){
          float upland=smoothstep(2.0,36.,i.w.y);
          float2 row=abs(frac(kyotoPlan(i.w.xz)*float2(.019,.029))-.5);
          float strip=step(.455,max(row.x,row.y));
          float verge=fieldNoise(floor(kyotoPlan(i.w.xz)*float2(.019,.029)));
          c*=lerp(lerp(float3(.83,.94,.69),float3(.95,.94,.81),verge),float3(.8,.93,.66),upland);
          c*=1+(strip*.105-.06)*(1-upland);
       }else c=lerp(c,c*float3(.657,.876,.525),smoothstep(.41,.67,m));
   }
   float haze=smoothstep(180,2400,distance(_WorldSpaceCameraPos,i.w))*.175;
   float3 surface=c*diffuse;
   float2 hall=standPlane(i.w);
   if(_KawasakiSite>.5){
      if(kind==9)surface+=float3(.43,.40,.34)*_SapporoTime.z;
   }else if(_FieldActive>2.5){
      surface=kyotoFinish(surface,i.col.rgb,i.w,n,v,kind,pixel);
    }else if(_FieldActive>1.5){
      surface=galleryFinish(surface,i.col.rgb,i.w,n,v,kind,pixel);
      #ifdef CHUKYO_SURFACES
      surface=chukyoFinish(surface,i.w,n,v,kind,tokyoPlan(i.w).xy);
      #endif
    }
    else if(_FieldActive>.5 && hall.y>179 && hall.y<231 && hall.x>0 && hall.x<332 && i.w.y<8.4){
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
   if(_FieldActive>.5 && _FieldActive<1.5 && (kind<11||kind==20) && hall.x>17 && hall.x<322 &&
      hall.y>229.75 && hall.y<258.4 && i.w.y>-.1 && i.w.y<32.8){
      float dist=distance(_WorldSpaceCameraPos,i.w);
      float nearHall=1.-smoothstep(78.,151.,dist);
      if(nearHall>0)surface=lerp(surface,hallFinish(surface,i.col.rgb,i.w,n,v,kind,hall,pixel),nearHall);
   } else if(_FieldActive>.5 && _FieldActive<1.5 && kind==1 && hall.x>10 && hall.x<330 && hall.y>=258.4 &&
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
