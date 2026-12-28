#ifndef TOKYO_CONCOURSE
#define TOKYO_CONCOURSE
// The per-level field is in the two-degree stand frame. Texture depth = height.
// The coarser bridge map contains only lamp groups, never scene occlusion.
sampler3D _FuchuLux;
sampler2D _FuchuWalkway;
// Unset on the original Tokyo materials. Chukyo binds the measured
// local frame and its own voxel field. Directions never use the offset.
float4 _ChukyoStandFrame;   // cos, sin, enabled, reserved
float4 _ChukyoStandOrigin;  // world x, y, z
float3 tokyoPlan(float3 w){
 if(_ChukyoStandFrame.z>.5){
    float2 u=_ChukyoStandFrame.xy;
    return float3(dot(w.xz,u),dot(w.xz,float2(-u.y,u.x)),w.y);
 }
 return float3(dot(w.xz,float2(.999390827,.034899497)),
               dot(w.xz,float2(-.034899497,.999390827)),w.y);
}
float3 galleryUV(float3 p){
 if(_ChukyoStandFrame.z>.5)return (p-float3(-158.,-14.,-5.6))/float3(307.2,88.8,41.6);
 return (p-float3(-322.,243.,-4.8))/float3(547.2,67.2,38.4);}
float3 galleryFinish(float3 original,float3 paint,float3 w,float3 n,float3 v,float kind,float pixel){
 bool chukyo=_ChukyoStandFrame.z>.5;
 float3 p=tokyoPlan(chukyo?w-_ChukyoStandOrigin.xyz:w);
 float window=1-smoothstep(56,113,distance(_WorldSpaceCameraPos,w));
 if(window<.001||(chukyo?p.y< -14.:p.y<220.)||kind==9||kind>=21)return original;
 float cover=fieldRoof(w);
 float3 localN=tokyoPlan(n);
 float3 coord=galleryUV(p);
 bool inside=all(coord>0)&&all(coord<1);
 float underground=step(119.,p.x)*step(p.x,220.)*step(244.,p.y)*step(p.y,299.)*step(w.y,-.25);
 if(chukyo)underground=inside&&p.z<-.3?1.:0.;
 float strength=window*max(cover,underground);
 if(strength<.001)return original;
 float4 energy;
 if(inside){
    float3 q=galleryUV(p+localN*.39);
    energy=tex3Dlod(_FuchuLux,float4(q,0));
 }else{
    float2 lamp=tex2Dlod(_FuchuWalkway,float4(fieldUV(w.xz),0,0)).rg;
    if(lamp.x<.008)return original;
    energy=float4(lamp,.10,.73);
    strength*=smoothstep(.004,.095,lamp.x);
 }
 float lit=energy.x;
 float3 tint=lerp(float3(.88,.960,1.09),float3(1.18,.962,.728),energy.y);
 float3 sky=float3(.88,.962,1.09)*(1-.52*_SapporoTime.z-.14*_SapporoWeather.x);
 float falloff=saturate(1.05-energy.z*1.24);
 float ao=.76+.24*falloff;
 float facing=saturate(.8+.21*n.y);
 float3 flux=.46+sky*energy.w*.30+(.19+lit*.82)*tint*facing;
 float2 uv=abs(localN.z)>.64?p.xy:float2(abs(localN.y)>.66?p.x:p.y,p.z);
 float detail=1-smoothstep(.016,.088,pixel);
 float coarse=fieldNoise(uv*2.18)-.5;
 float fleck=hash(floor(uv*117.))-.5;
 float metal=step(abs(kind-3.),.24);
 float stone=step(abs(kind-1.),.2);
 float wood=step(abs(kind-10.),.2);
 float panel=step(abs(kind-7.),.2);
 float3 base=lerp(paint,original,.38);
 if(stone>.1){
    float2 joint=uv*1.67;
    float gap=groutLine(joint,.0085)*(1-smoothstep(.08,.46,pixel));
    float variation=hash(floor(joint))-.5;
    float chip=fieldNoise(uv*60.);
    float polish=fieldNoise(uv*float2(.93,.14));
    base=paint*(1+variation*.069+coarse*.075+.054*(polish-.5)-gap*.215);
    base*=1+detail*(.15*fleck+.108*(chip-.5)-.117*step(.81,chip));
 }else if(wood>.1){
    float ring=fieldNoise(float2(uv.x*.98,uv.y*34+coarse*.72));
    base*=.954+.105*ring+detail*fleck*.09;
 }else if(metal>.1){
    float scratch=fieldNoise(uv*float2(8.,135.));
    base*=.94+.13*scratch+detail*.06*fleck;
 }else if(panel>.1||kind==0.){
    float2 wall=uv*float2(1.05,1.71);
    float seam=groutLine(wall,.006)*(1-smoothstep(.034,.28,pixel));
    base*=1+coarse*.065+(.12*fleck+.04*(fieldNoise(uv*43.)-.5))*detail-seam*.13;
 }
 float3 color=base*flux*ao;
 float fresnel=pow(1-saturate(abs(dot(n,v))),4);
 float3 reflection=reflect(-v,n);
 float3 dir=tokyoPlan(reflection);
 float gloss=metal*.58+stone*.17+panel*.047+wood*.085;
 if(gloss>.001 && inside){
    // Cone taps into the same lamp field as the diffuse response, shortened
    // for rough stone. Grazing highlights fade across shadowed jambs.
    float4 nearL=tex3Dlod(_FuchuLux,float4(galleryUV(p+dir*2.55),0));
    float4 farL=tex3Dlod(_FuchuLux,float4(galleryUV(p+dir*4.83),0));
    float glossL=lerp(nearL.x,farL.x,.51)*smoothstep(.0,.68,reflection.y);
    float3 env=lerp(float3(.086,.104,.12),float3(.46,.5,.55),saturate(reflection.y*.83+.42));
    float strip=exp2(-24*abs(dir.y+.19))*smoothstep(.15,.85,abs(dir.x));
    color+=gloss*ao*((.12+.34*fresnel)*env+(glossL*glossL*.66+.18*strip)*tint);
    if(metal>.5)color+=float3(.147,.16,.17)*abs(dir.z)*(.4+.6*fresnel);
 }
 return lerp(original,color,strength);
}
#endif
