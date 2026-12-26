Shader "Course/HanshinClimate" {
Properties {
 _RayLight("Visibility",2D)="white"{} _Indirect("Indirect",2D)="black"{}
 _ApronLight("Apron light",2D)="black"{}
 _Sky("Daylight dome",2D)="white"{} _CloudNoise("Cloud volume",3D)="white"{}
 _WeatherSky("Use forecast",Float)=0 _PaneFinish("Pane finish",Float)=0
}
SubShader {Tags {"Queue"="Transparent-1"} Pass {
 Cull Off ZWrite Off ZTest Always
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "HanshinCanopy.hlsl"
 #include "SapporoStudy/Wind.hlsl"
 #include "SapporoStudy/ForecastSky.hlsl"
 sampler2D _CameraOpaqueTexture,_RayLight,_Indirect,_Sky;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float3 _Forward,_Right,_Up;
 float4 _Climate,_Day,_SunDir,_StandCenter,_RayGrid,_RayLight_TexelSize;
 float _Trace,_ExposureLighting,_Reflections,_WeatherSky,_PaneFinish;
 struct Data{float4 pos:SV_POSITION;float4 screen:TEXCOORD0;float3 dir:TEXCOORD1;};
 Data vert(float4 p:POSITION){
 Data o;o.pos=float4(p.xy,0,1);o.screen=ComputeScreenPos(o.pos);
 float2 ndc=p.xy+float2(UNITY_MATRIX_P._m02,UNITY_MATRIX_P._m12);
 o.dir=_Forward+ndc.x*_Right+ndc.y*_ProjectionParams.x*_Up;return o;}
 float3 sampleColor(float2 uv){return tex2Dlod(_CameraOpaqueTexture,float4(uv,0,0)).rgb;}
 float depth(float2 uv){return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(uv,0,0)));}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 b=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(b),hash(b+float2(1,0)),f.x),lerp(hash(b+float2(0,1)),hash(b+1),f.x),f.y);}
 #include "HanshinFront.hlsl"
 float3 skyGrade(float3 c,float3 ray) {
 float cloud=_Climate.x,h=smoothstep(-.04,.65,ray.y),night=_Day.z;
 float l=dot(c,float3(.299,.587,.114));
 float3 overcast=lerp(float3(.62,.69,.74),float3(.43,.48,.56),h);
 c=lerp(c,overcast*(.70+.36*l),cloud*.85);
 float nearKey=pow(saturate(dot(ray,normalize(_SunDir.xyz))),10);
 c*=1-_Day.y*float3(.16,.35,.54)-_Day.x*float3(.04,.16,.28);
 c+=float3(.28,.12,.02)*nearKey*(_Day.x+_Day.y)*(1-cloud);
 float3 moon=lerp(float3(.085,.13,.19),float3(.018,.035,.075),h);
 c=lerp(c,moon+c*.11,night);
 float disc=smoothstep(.9996,.99992,dot(ray,normalize(_SunDir.xyz)))*(1-cloud*.86);
 c+=disc*lerp(float3(.85,.71,.46),float3(.45,.57,.74),night);
 return c; }
 float3 skyColor(float3 base,float3 ray){
 float3 result=skyGrade(base,ray);
 [branch] if(_WeatherSky>=.5&&ray.y>-.02){
    float2 uv=float2(atan2(ray.x,ray.z)*.15915494+.5,asin(clamp(ray.y,.001,1))*.63661977);
    float3 sky=forecastSky(ray,tex2Dlod(_Sky,float4(uv,0,0)).rgb,_WorldSpaceCameraPos);
    result=lerp(result,sky,smoothstep(-.02,.03,ray.y));
 }
 return result;
 }
 float3 lighting(float2 uv,float range,out float3 diffuse){
 diffuse=0;if(_Trace<.5||range>1350)return 1;
 float2 pixel=(uv*_RayGrid.xy-_RayGrid.w)/_RayGrid.z,cell=floor(pixel+.5);
 float wsum=0;float3 a=0,b=0;
 [unroll]for(int j=-1;j<=1;j++)[unroll]for(int i=-1;i<=1;i++){
 float2 k=cell+float2(i,j),p=(k+.5)*_RayLight_TexelSize.xy;
 float4 q=tex2Dlod(_RayLight,float4(p,0,0));
 float3 light=tex2Dlod(_Indirect,float4(p,0,0)).rgb;
 float diff=abs(q.a-range)/max(.035,range*.016);
 float w=exp2(-diff*diff-.85*dot(k-pixel,k-pixel));a+=w*q.rgb;b+=w*light;wsum+=w;}
 float fade=saturate(wsum*4)*(1-smoothstep(940,1350,range));diffuse=b*fade/max(.001,wsum);return lerp(1,a/max(.001,wsum),fade);}
 float3 reflection(float3 pos,float3 dir,float3 fallback,float2 uv,float eyeDepth){
 float3 axis=reflect(dir,float3(0,1,0));float3 answer=fallback;
 if(_Reflections<1 || axis.y<.025 || eyeDepth>85)return answer;
 [loop]for(int k=1;k<=16;k++){if(k>_Reflections)break;float3 p=pos+axis*(.18+(.14*k*k));float4 clip=mul(UNITY_MATRIX_VP,float4(p,1));if(clip.w<=.01)break;
 float4 sc=ComputeScreenPos(clip);float2 z=sc.xy/sc.w;
 if(any(z<.02)||any(z>.98))break;float scene=depth(z);float want=-mul(UNITY_MATRIX_V,float4(p,1)).z;
 if(want-scene>.10 && want-scene<max(.50,.17*k)){
 answer=lerp(fallback,sampleColor(z),smoothstep(0,.08,min(min(z.x,z.y),min(1-z.x,1-z.y))));break;}
 }return answer;}
 float4 frag(Data i):SV_Target{
 float2 uv=i.screen.xy;float raw=SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv);float3 c=sampleColor(uv),dir=normalize(i.dir);
 #if defined(UNITY_REVERSED_Z)
 const float clearDepth=0;
 #else
 const float clearDepth=1;
 #endif
 if(raw==clearDepth)return float4(skyColor(c,dir),1);
 float z=LinearEyeDepth(raw),range=z*length(i.dir);if(range>lerp(2400,11750,_FieldActive))return float4(skyColor(c,dir),1);
 float3 w=_WorldSpaceCameraPos+i.dir*z;
 float3 dx=ddx(w),dy=ddy(w),normal=normalize(cross(dx,dy)+float3(0,.000001,0));normal*=dot(normal,dir)>0?-1:1;
 // Small-radius contact shading in the spectator area only. Reconstruct
 // neighbour positions from the existing camera depth and ray derivatives.
 // Use paired offsets to avoid bright outlines on sloped floors and eaves.
 float3 rayDx=ddx(i.dir),rayDy=ddy(i.dir);
 float2 uvDx=ddx(uv),uvDy=ddy(uv);
 float hall=dot(w.xz,float2(.30465,.95246));
 [branch] if(_FieldActive>.5 && _Reflections>=6 && hall>205 && range<48){
    float footprint=clamp(.26/max(.00001,length(rayDy)*z),2.5,23.0);
    float occ=0;
    const float2 taps[4]={float2(.28,.067),float2(-.083,.39),float2(.65,.62),float2(.76,-.64)};
    [unroll] for(int k=0;k<8;k++){
       float2 delta=taps[k/2]*footprint*((k%2)==0?1:-1);
       float2 sampleUV=uv+delta.x*uvDx+delta.y*uvDy;
       float other=depth(sampleUV);
       float3 d=i.dir*(other-z)+(rayDx*delta.x+rayDy*delta.y)*other;
       float r2=dot(d,d);
       float tilt=dot(d,normal)*rsqrt(max(.000001,r2));
       occ+=saturate(tilt-.092)*saturate(1-r2*2.66);
    }
    c*=1-min(.36,.116*occ)*(1-smoothstep(27,48,range));
 }
 float flat=smoothstep(.60,.94,normal.y),down=smoothstep(.1,.8,normal.y),ground=flat*(1-smoothstep(2,4,w.y));
 float salt=noise(w.xz*.76),grain=noise(w.xz*5.2);
 float cover=fieldRoof(w);
 [branch] if(_FieldActive>.5 && w.y<5.6 && hall>154 && hall<242)
    c=apronFinish(c,w,hall,flat,max(length(dx),length(dy)),salt,grain);
 // Limit the artificial light to public interiors. Compute colour from the
 // local luminaires before global grading clamps it into a moonlit range.
 float3 fixtureColor=c;
 float lightingMask=smoothstep(.92,.989,min(c.r,min(c.g,c.b)));

 float rain=_Climate.y*(1-cover),snow=_Climate.z*(1-cover);
 float green=smoothstep(.01,.13,c.g-c.r)*smoothstep(.035,.18,c.g-c.b);
 float earth=1-green;
 float basin=max(ground,flat*_FieldActive*step(205,hall)*step(w.y,8.4))*earth*smoothstep(.44,.72,salt);
 c*=1-rain*(.07+.25*flat+.10*basin);
 float grazing=pow(saturate(1-abs(dir.y)),3);
 [branch] if(rain*basin*grazing>.004){
 float ripple=sin(38*length(frac(w.xz*1.6)-.5)-_Time.y*10)*.04;
 float3 refl=reflection(w+float3(0,.018,0),dir,skyGrade(float3(.55,.66,.77),reflect(dir,float3(0,1,0))),uv,z);
 float film=rain*basin*grazing*.65;
 c=lerp(c,refl,film)+rain*basin*grazing*ripple*(1-smoothstep(18,45,range));
 }
 float snowMask=snow*flat*(.52+.34*salt+.10*grain);
 snowMask*=lerp(.66,1,green)+.08*ground;
 c=lerp(c,float3(.80,.84,.88)+grain*.06,saturate(snowMask));
 float lum=dot(c,float3(.2126,.7152,.0722));c=lerp(lum.xxx,c,1-.29*_Climate.x);
 float3 dst=1-_Day.x*float3(.00,.13,.25)-_Day.y*float3(.04,.30,.52)-_Day.z*float3(.78,.72,.59);
 float key=max(0,dot(normal,_SunDir.xyz));
 float direct=(.22+.24*key)*(1-_Climate.x*.75)*(1-_Day.z*.70);
 // Low direct light keeps existing stock baked shadow detail; DXR adds current solar blockers.
 float3 bounce;float3 vis=lighting(uv,range,bounce);
 float transport=lerp(1,.60+.40*vis.x,(1-_Climate.x*.68)*_Trace);
 float ambient=.86+.14*vis.y;
 c*=dst*lerp(1,.88+direct,.47)*transport*ambient;
 if(_WeatherSky>.5 && ground>.25 && range<1600) c*=1-.13*cloudShadow(w,range)*ground;
 c+=bounce*.13*(1-_Climate.x*.65)*dst*max(0,1-_Day.z*.66);
 [branch] if(_FieldActive>.5 && _Day.w>.001 && hall>205 && range<170){
    float u=dot(w.xz,float2(.95246,-.30465));
    if(hall<238 && w.y<4.4 && u>10 && u<326){
        float strength=_Day.w*(1-smoothstep(110,169,range));
        c+=strength*apronPool(float2(u,hall),w.y,flat);
        c=lerp(c,fixtureColor*float3(1,.94,.76),strength*lightingMask*.82);
    }
    float tunnel=smoothstep(533,538,w.x)*(1-smoothstep(647,652,w.x))*step(abs(w.z-378),5.23)*step(w.y,-1.61);
    float link=step(abs(w.z-378),5.23)*step(274,w.x)*step(w.x,509)*step(5.4,w.y);
    float gate=step(abs(u-161),6.14)*step(339,hall)*step(hall,434)*step(5.4,w.y);
    float lobby=step(231,hall)*step(hall,283)*step(12,u)*step(u,327);
    float localExposure=max(max(lobby,link),max(tunnel,gate))*cover;
    float pool=.50+.50*cos((tunnel>.5?(w.x-537)*1.570796:(link>.5?(w.x-278):hall-342)*1.047198));
    float lit=_Day.w*localExposure*(1-smoothstep(91,170,range));
    float3 bounceColor=fixtureColor*float3(.91,.84,.70)*(.31+.21*pool+.19*tunnel);
    c+=lit*bounceColor;
    c=lerp(c,fixtureColor*float3(1,.973,.85),lit*lightingMask*.89);
 }
 float3 standDelta=w-_StandCenter.xyz;
 float lateral=abs(dot(standDelta.xz,float2(.95246,-.30465)));
 float facade=abs(dot(standDelta.xz,float2(.30465,.95246)));
 float window=smoothstep(.17,.04,abs(frac(w.y/5.55)-.59))*(1-smoothstep(15,28,facade))*(1-smoothstep(160,190,lateral))*(1-flat)*smoothstep(3,10,w.y);
 float nearStand=(1-smoothstep(3,49,facade))*(1-smoothstep(180,220,lateral))*ground;
 c+=(float3(.42,.30,.09)*window*lerp(.72,.19,_PaneFinish)+float3(.12,.082,.03)*nearStand)*(_Day.z+.45*_Day.y);
 float fog=1-exp2(-range*(.00012+.00062*_Climate.x+.00059*_Climate.y+.00042*_Climate.z));
 if(_FieldActive>.5){
    float farFade=smoothstep(2800,8050,range);
    c=lerp(c,skyColor(c,normalize(float3(dir.x,max(.018,dir.y),dir.z))),farFade);
 }
 c=lerp(c,skyGrade(float3(.52,.65,.77),normalize(float3(dir.x,.11,dir.z))),fog*.64);
 return float4(saturate(c),1);
 }
 ENDCG
 } }
}
