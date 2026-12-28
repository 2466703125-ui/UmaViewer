Shader "Course/HanshinClimate" {
Properties {
 _KawasakiRunner("Kawasaki runner coverage",2D)="black"{}
 _RayLight("Visibility",2D)="white"{} _Indirect("Indirect",2D)="black"{}
 _GroveLight("Trackside shadows",2D)="black"{}
 _YodoRunner("Yodo opaque runner coverage",2D)="black"{}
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
 float _KawasakiSite,_RunnerShelter;
 sampler2D _KawasakiRunner;
 sampler2D _CameraOpaqueTexture,_RayLight,_Indirect,_Sky;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float3 _Forward,_Right,_Up;
 sampler2D _GroveLight,_YodoRunner;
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
 // Keeping both lattice coordinates small before the dot product
 // prevents diagonal bands at millimetre scale near the far turns.
 float soilCell(float2 p){
   float3 u=frac(p.xyx*float3(.1031,.0973,.1099));
   u+=dot(u,u.yzx+31.32);
   return frac((u.x+u.z)*u.y);
 }
 float soilGrain(float2 p){
   float2 b=floor(p), f=frac(p);
   f=f*f*(3-2*f);
   return lerp(lerp(soilCell(b),soilCell(b+float2(1,0)),f.x),
               lerp(soilCell(b+float2(0,1)),soilCell(b+1),f.x),f.y);
 }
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
 float z=LinearEyeDepth(raw),range=z*length(i.dir);if(range>lerp(2400,11750,saturate(_FieldActive)))return float4(skyColor(c,dir),1);
 float3 w=_WorldSpaceCameraPos+i.dir*z;
 float3 dx=ddx(w),dy=ddy(w),normal=normalize(cross(dx,dy)+float3(0,.000001,0));normal*=dot(normal,dir)>0?-1:1;
 // Small-radius contact shading in the spectator area only. Reconstruct
 // neighbour positions from the existing camera depth and ray derivatives.
 // Use paired offsets to avoid bright outlines on sloped floors and eaves.
 float3 rayDx=ddx(i.dir),rayDy=ddy(i.dir);
 float2 uvDx=ddx(uv),uvDy=ddy(uv);
 bool kawasaki=_KawasakiSite>.5;
 // Preserve the runner's toon lighting and separate wet/snow coat.
 // Use one soft grade across skin and fabric, excluding pavement AO,
 // reconstructed triangle normals and ground reflections.
 [branch] if(kawasaki && tex2Dlod(_KawasakiRunner,float4(uv,0,0)).r>.49){
    float exposed=1.-_RunnerShelter;
    float3 ambient=1.-_Day.x*float3(.0,.055,.12)-_Day.y*float3(.012,.125,.205)
                    -_Day.z*lerp(float3(.115,.12,.13),float3(.42,.36,.255),exposed);
    ambient*=1.-_Climate.x*(.25+.75*exposed)*float3(.115,.092,.061);
    c=lerp(c,dot(c,float3(.213,.715,.072)).xxx,_Climate.x*(.035+.085*exposed));
    return float4(saturate(c*ambient),1);
 }
 // The two larger canopy maps share the depth encoding, not their local axes.
 bool wideMap=_FieldActive>1.5;
 bool yodo=abs(_FieldActive-3.)<.25;
 // The toon shader and face pass already lit the runner. Reconstructing
 // a second normal from depth exposes the skin triangles and projects
 // track occlusion, puddles and snow onto the face. Keep the sky grade,
 // natural fog and indoor lighting. The animated coat draws separately.
 float runner=0;
 [branch] if(yodo)runner=tex2Dlod(_YodoRunner,float4(uv,0,0)).r;
 float3 toon=c;
 float2 frontAxis=yodo?float2(.98836151,-.15212339):(wideMap?float2(.999391,.034899):float2(.95246,-.30465));
 float2 backAxis=float2(-frontAxis.y,frontAxis.x);
 float hall=dot(w.xz,backAxis);
 [branch] if(runner<1 && _FieldActive>.5 && _Reflections>=6 && (hall>205 || (hall<139 && hall> -186 && w.x> -380 && w.x<373 && w.y<15)) && range<48){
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
 [branch] if(!wideMap && _FieldActive>.5 && w.y<5.6 && hall>154 && hall<242)
    c=apronFinish(c,w,hall,flat,max(length(dx),length(dy)),salt,grain);
 // The original circuit extends far beyond the Nigawa shadow map.
 [branch] if(wideMap && flat>.22 && w.y<7){
    float baked=fieldShade(w+normal*.13,_Day);
    c*=1.-baked*flat*(.24+.06*grain)*(1.-.80*_Climate.x)*(1.-_Day.z);
 }
 [branch] if(!wideMap && _FieldActive>.5 && flat>.22 && w.y<1.36 && hall<229){
    float2 treeUV=(w.xz+float2(512,256))/float2(1024,512);
    float4 trees=tex2Dlod(_GroveLight,float4(treeUV,0,0));
    trees*=1.-smoothstep(.493,.5,max(abs(treeUV.x-.5),abs(treeUV.y-.5)));
    float shade=dot(trees.rgb,float3(saturate(1-_Day.x-_Day.y-_Day.z),_Day.xy));
    c*=1-flat*(trees.a*.27+shade*(.356+.119*grain)*(1-.74*_Climate.x));
    // Restrict the leaf litter to planted ground at the foot of each trunk.
    [branch] if(trees.a>.017 && range<22.){
        float d=max(length(dx),length(dy));
        float detail=1-smoothstep(.004,.021,d);
        float pocket=flat*smoothstep(.024,.63,trees.a+.23*(grain-.5));
        float2 uvLeaf=float2(dot(w.xz,float2(.8,-.6)),dot(w.xz,float2(.6,.8)));
        float2 cell=floor(uvLeaf*8.5),q=frac(uvLeaf*8.5)-.5;
        float seed=soilCell(cell),spin=6.28*soilCell(cell+8.);
        q-=float2(soilCell(cell+29.),soilCell(cell-51.))*.42-.21;
        float2 axis=float2(cos(spin),sin(spin));
        float along=dot(q,axis),across=dot(q,float2(-axis.y,axis.x));
        float tip=along*(3.8+2.11*soilCell(cell+62.));
        float width=.097*max(0.,1.-tip*tip)+.007;
        float leaf=(1.-smoothstep(width-.016,width+.013,abs(across+.034*tip*tip)))*step(.654,seed)*step(abs(tip),1.);
        float2 warp=float2(soilGrain(w.xz*12.),soilGrain(uvLeaf*13.));
        float coarse=soilGrain(uvLeaf*27.+warp*1.45);
        float grains=soilGrain(w.xz*67.+warp*2.57);
        float fine=soilCell(floor(uvLeaf*241.))-.5;
        float fleck=.43*(coarse-.5)+.56*(grains-.5)+.40*fine;
        float3 soil=float3(.304,.246,.193)*(.61+.54*grain+.25*salt+detail*fleck);
        float3 litter=lerp(float3(.338,.224,.133),float3(.64,.451,.17),soilCell(cell+13.));
        soil=lerp(soil,litter*(.76+.43*grains),leaf*detail*.76);
        c=lerp(c,soil,pocket*.74*(1-smoothstep(9.,22.,range)));
    }
    float2 delta=w.xz-float2(139.2428,45.59295);
    float sx=dot(delta,float2(.92323,-.384252)),sz=dot(delta,float2(.384252,.92323));
    if(sz< -2.38 && sz> -11.5 && abs(sx+4)<37.1 && w.y<.04){
        float2 p=float2(sx,sz);
        float2 lane=abs(frac((p+float2(36.3,2.59))/float2(4.,2.53))-.5);
        float jointStrength=smoothstep(.489,.497,max(lane.x,lane.y))*(1-smoothstep(12,44,range));
        float asphalt=.59*soilGrain(p*21.3)+.41*soilGrain(w.xz*77.)-.5;
        float foot=saturate(1-abs(sz+2.5)/2.3);
        float paint=1-smoothstep(.038,.075,abs(sz+4.646));
        c*=1+.12*(salt-.5)+.167*asphalt*(1-smoothstep(8,27,range))-.18*jointStrength-.39*foot;
        c=lerp(c,float3(.87,.73,.416),paint*.63);
    }
    [branch] if(sz>.1 && sz<7.9 && abs(sx+2)<35.5 && w.y<-.18 && range<40.){
        // Compacted pedestrian strip between the two low hedges, with
        // finer material in the worn centre. Leave the grass ungraded.
        float2 p=float2(sx,sz);
        float close=1-smoothstep(.009,.052,max(length(dx),length(dy)));
        float band=smoothstep(.34,1.66,abs(sz-4.27)+.52*(salt-.5));
        float shoulder=soilGrain(p*float2(2.36,6.44));
        float grit=soilGrain(w.xz*38.+shoulder);
        float fine=soilCell(floor(p*180.));
        float contact=(1-smoothstep(.05,1.1,abs(sz-2.45)))+(1-smoothstep(.08,1.,abs(sz-6.1)));
        float treatment=.12*(shoulder-.5)+close*(.34*(grit-.5)+.16*(fine-.5))-.22*contact-.06*band;
        c*=1.+treatment*flat*(1-smoothstep(17.,40.,range))*(1.-smoothstep(.008,.073,c.g-c.r))*(1.-smoothstep(32.,35.5,abs(sx+2)));
    }
 }
 // Limit the artificial light to public interiors. Compute colour from the
 // local luminaires before global grading clamps it into a moonlit range.
 float3 fixtureColor=c;
 float lightingMask=(1-runner)*smoothstep(.92,.989,min(c.r,min(c.g,c.b)));

 float rain=_Climate.y*(1-cover),snow=_Climate.z*(1-cover);
 float green=smoothstep(.01,.13,c.g-c.r)*smoothstep(.035,.18,c.g-c.b);
 float earth=1-green;
 float basin=max(ground,flat*saturate(_FieldActive)*step(205,hall)*step(w.y,8.4))*earth*smoothstep(.44,.72,salt);
 c*=1-rain*(.07+.25*flat+.10*basin);
 float grazing=pow(saturate(1-abs(dir.y)),3);
 [branch] if(runner<1 && rain*basin*grazing>.004){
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
 [branch] if(runner<1){
    float3 bounce;float3 vis=lighting(uv,range,bounce);
    float transport=lerp(1,.60+.40*vis.x,(1-_Climate.x*.68)*_Trace);
    float ambient=.86+.14*vis.y;
    c*=dst*lerp(1,.88+direct,.47)*transport*ambient;
    if(_WeatherSky>.5 && ground>.25 && range<1600) c*=1-.13*cloudShadow(w,range)*ground;
    c+=bounce*.13*(1-_Climate.x*.65)*dst*max(0,1-_Day.z*.66);
 }
 [branch] if(runner>0){
    // Mix fractional MSAA coverage at silhouettes, including thin hair
    // and railings. Use a neutral soft sky term with no extra sunny gain.
    float l=dot(toon,float3(.2126,.7152,.0722));
    float3 shaded=lerp(l.xxx,toon,1-.29*_Climate.x)*dst*(1.-.026*_Climate.x-.035*_Day.z);
    c=lerp(c,shaded,runner);
    fixtureColor=lerp(fixtureColor,toon,runner);
    normal*=1-runner;
 }
 // Replace the outdoor grade only where there is an actual lamp, panel or roof.
 // Direction, plane offset and bounds follow the two meshes in YodoVision().
 [branch] if(yodo && (_Day.w>.001 || w.y<-.12)){
    float u=dot(w.xz,frontAxis);
    float underRoof=max(cover,fieldRoof(w+normal*.085));
    float stand=step(163,hall)*step(hall,314)*step(-425,u)*step(u,82)*step(w.y,38);
    float bridge=step(273,hall)*step(hall,550)*step(-510,u)*step(u,-156)*step(4.,w.y)*step(w.y,12.);
    float subway=yodoPassage(w);
    if(normal.y<-.6)underRoof=max(underRoof,fieldRoof(w-float3(0,.48,0)));
    float inside=max(stand,.91*bridge)*_Day.w;
    float lit=max(inside*underRoof,subway);
    // Luminaires sit close to the soffit where a single overhead texel can miss.
    float lamp=max(stand,max(bridge,subway))*lightingMask*max(subway,_Day.w);
    float3 lampColor=fixtureColor*lerp(float3(.99,.954,.887),float3(.967,.986,1.),max(subway,bridge));
    c=lerp(c,lampColor,max(lit*lerp(.795,.965,subway),lamp*.94));
    c+=lamp*float3(.118,.097,.072);
    float2 a=w.xz-float2(-78.67435,49.61893),b=w.xz-float2(-269.1555,74.4168);
    const float2 along=float2(.98768834,-.15643447),face=float2(.15643447,.98768834);
    bool primary=abs(dot(a,face)-.115)<.043 && abs(dot(a,along))<32.01 && abs(w.y-8.96323)<5.404;
    bool secondary=abs(dot(b,face)-.115)<.043 && abs(dot(b,along))<11.01 && abs(w.y-8.44919)<5.404;
    if(primary||secondary)c=lerp(c,fixtureColor*float3(.954,.985,1.02),.94*_Day.w*(1-runner));
 }
 [branch] if(kawasaki && (_Day.w>.001 || w.y<-.12)){
    float2 site=float2(-120.-w.x,112.15-w.z);
    float radius=length(site-float2(clamp(site.x,-274.5,76.5),105));
    float flood=(1.-smoothstep(103,142,radius))*smoothstep(42,82,radius);
    flood=max(flood,(1.-smoothstep(13.,35.,abs(site.y-12.)))*step(-438.,site.x)*step(site.x,-220.));
    float screen=step(abs(site.x+18.5),36.1)*step(abs(site.y-214.45),.12)*step(abs(w.y-11.55),8.1);
    float hallLight=cover*step(-83.,site.y)*step(site.y,-9.)*step(-97.,site.x)*step(site.x,92.);
    float tunnel=cover*step(w.y,-.11);
    float white=lightingMask*step(2.,w.y);
    float energy=max(max(.68*flood,.76*hallLight),max(screen,white))*_Day.w;
    c=lerp(c,fixtureColor*float3(1.,.98,.968),max(energy,.88*tunnel));
    c+=lightingMask*float3(.24,.22,.195)*max(energy,tunnel);
 }else if(wideMap && !yodo && (_Day.w>.001 || w.y<-.12)){
    float inside=cover*step(224,hall)*step(hall,321);
    float passage=step(w.y,-4.6)*step(abs(w.x+5.6),8.)*cover;
    float bridge=cover*step(264,hall)*step(4.,w.y)*step(w.y,20.)*step(321,hall);
    bridge=max(bridge,cover*step(256,hall)*step(3.,w.y)*step(w.y,21.)*step(w.x,-319.));
    float basement=cover*step(w.y,-.12)*step(105,w.x)*step(235,hall)*step(hall,310);
    float local=max(max(inside,passage),.77*bridge)*max(_Day.w,basement);
    c=lerp(c,fixtureColor*lerp(float3(.965,.937,.894),float3(1.,1.,1.),basement),lerp(.835,.99,basement)*local);
    c+=lightingMask*float3(.42,.393,.311)*local;
    float2 a=w.xz-float2(-90.41872,86.61323),b=w.xz-float2(129.90335,98.096);
    bool west=abs(dot(a,float2(-.104528,.994522))-.115)<.05 && abs(dot(a,float2(.994522,.104528)))<33.205 && abs(w.y-7.6)<5.61;
    bool east=abs(dot(b,float2(-.034899,.999391))-.115)<.05 && abs(dot(b,float2(.999391,.034899)))<13.205 && abs(w.y-8.)<5.61;
    if(west||east)c=lerp(c,fixtureColor,.89*_Day.w);
 }
 [branch] if(!wideMap && _FieldActive>.5 && _Day.w>.001 && hall>205 && range<170){
    float u=dot(w.xz,float2(.95246,-.30465));
    if(hall<238 && w.y<4.4 && u>10 && u<326){
        float strength=_Day.w*(1-smoothstep(110,169,range));
        c+=strength*apronPool(float2(u,hall),w.y,flat);
        c=lerp(c,fixtureColor*float3(1,.94,.76),strength*lightingMask*.82);
    }
    // Isolate the rear gallery fixtures from the inner concourse.
    if(hall>258.35 && hall<347 && u>10 && u<337 && w.y>=-.09 && w.y<5.22){
        float bay=(u-12.)/13.1125;
        float dxBay=abs(frac(bay)-.5)*13.1125;
        float aisle=exp2(-.24*abs(hall-259.37)*abs(hall-259.37)-.087*(dxBay-2)*(dxBay-2));
        float lx=min(min(abs(u-39),abs(u-62)),min(abs(u-84),min(abs(u-106),abs(u-128))));
        lx=min(lx,min(abs(u-282),min(abs(u-303),abs(u-325))));
        float ln=min(abs(hall-278.95),abs(hall-337.67));
        float pool=exp2(-.073*(lx*lx+ln*ln));
        float ledge=(u<145||u>272)?1:0;
        float energy=(pool*.21+aisle*.28*ledge)*_Day.w;
        c+=fixtureColor*float3(1,.837,.52)*energy*(.68+.66*flat);
        c=lerp(c,fixtureColor*float3(1,.945,.767),lightingMask*_Day.w*.78);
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
 // Night radiance belongs to the emissive LED face only. Reuse the
 // opaque source and test the actual display plane before atmospheric fog.
 if(!wideMap && _FieldActive>.5 && _Day.w>0 && w.y>2.35 && w.y<13.56){
    float2 delta=w.xz-float2(139.2428,45.59295);
    float plane=dot(delta,float2(.384252,.92323));
    float s=dot(delta,float2(.92323,-.384252));
    if(abs(s)<23.203 && abs(plane-.098)<.044)
        c=lerp(c,fixtureColor*float3(.98,.99,1.0),.90*_Day.w);
 }
 float3 standDelta=w-_StandCenter.xyz;
 float lateral=abs(dot(standDelta.xz,frontAxis));
 float facade=abs(dot(standDelta.xz,backAxis));
 float window=smoothstep(.17,.04,abs(frac(w.y/5.55)-.59))*(1-smoothstep(15,28,facade))*(1-smoothstep(160,190,lateral))*(1-flat)*smoothstep(3,10,w.y);
 float nearStand=(1-smoothstep(3,49,facade))*(1-smoothstep(180,220,lateral))*ground;
 c+=(1-runner)*(float3(.42,.30,.09)*window*lerp(.72,.19,_PaneFinish)+float3(.12,.082,.03)*nearStand)*(_Day.z+.45*_Day.y);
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
