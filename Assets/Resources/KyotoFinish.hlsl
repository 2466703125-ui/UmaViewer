#ifndef KYOTO_FINISH_INCLUDED
#define KYOTO_FINISH_INCLUDED
#include "KyotoLight.hlsl"
sampler2D _YodoLeaves;
// Local axes of the Yodo front straight, clockwise from Unity X.
float2 kyotoPlan(float2 p) {
    return float2(dot(p,float2(.98836151,-.15212339)), dot(p,float2(.15212339,.98836151)));
}
float3 kyotoFinish(float3 albedo,float3 paint,float3 w,float3 n,float3 v,float k,float pixel){
    if(k>=32&&k<=34){
        // Unwrapped, world-locked leaf and bark detail. Three skewed planes
        // keep the grain visible on the top and on both sides of the hedge.
        float2 q=kyotoPlan(w.xz),a=q+float2(.67,-.73)*w.y,b=float2(.43*q.x-.85*q.y,w.y+.15*q.x);
        float fade=1-smoothstep(26,96,distance(_WorldSpaceCameraPos,w));
        float macro=fieldNoise(a*1.75)*.59+fieldNoise(b*3.1)*.41;
        if(k==34)return yodoFoliageLight(w,n,albedo)*(.72+.44*fieldNoise(float2(a.x*13,w.y*2.6)));
        float grain=fieldNoise(a*21.)*.51+fieldNoise(b*15.7)*.49;
        // Mipmapped world projections retain the same physical leaf scale
        // on long faces, rounded corners and tops. Bend UVs very gently.
        float3 axis=pow(abs(n),5.);
        axis/=max(.001,axis.x+axis.y+axis.z);
        float3 p=w*.51+float3(.065,.048,.081)*macro;
        float4 top=tex2D(_YodoLeaves,p.xz+.03*p.y);
        float4 side=tex2D(_YodoLeaves,p.xy+.11*p.z+.33);
        float4 endLeaf=tex2D(_YodoLeaves,p.zy+.16*p.x+.67);
        float4 bud=top*axis.y+side*axis.z+endLeaf*axis.x;
        float3 light=courseSun();
        float relief=axis.y*dot(top.rg-.5,light.xz)+axis.z*dot(side.rg-.5,light.xy)+axis.x*dot(endLeaf.rg-.5,light.zy);
        float wrap=pow(saturate(dot(-v,light)),4);
        float rough=.905+.165*macro+fade*((grain-.5)*.34+(bud.b-.495)*1.33+relief*.72);
        float3 tone=lerp(float3(.72,.84,.94),float3(1.18,1.045,.86),.39*macro+.61*bud.a);
        // Thickness and sun transmission are independent of the quantised
        // canopy depth. It casts onto the terrain in the climate pass.
        float sky=saturate(.57+.43*n.y);
        float open=(1.-_SapporoWeather.x*.82)*(1.-_SapporoTime.z*.94);
        float direct=saturate((dot(n,light)+.31)/1.31);
        float3 diffuse=paint*(.68+.21*sky+.19*direct*open+.075*_SapporoWeather.x);
        float3 c=diffuse*tone*max(.28,rough);
        c=yodoFoliageLight(w,n,c);
        float3 bent=normalize(n+float3(bud.r-.5,bud.g-.5,bud.b-.5)*.56);
        float ndh=saturate(abs(dot(bent,normalize(light+v))));
        float film=courseWetness();
        float scatter=pow(ndh,lerp(17.,42.,film))*saturate(.38+relief);
        c+=float3(.075,.092,.065)*scatter*(1.+1.85*film)*(.32+.68*open);
        c+=paint*float3(.46,.41,.125)*(k==33?.37:.20)*wrap*open;
        c+=float3(.018,.026,.031)*film*pow(1.-saturate(abs(dot(bent,v))),3.);
        return lerp(c,float3(.77,.826,.82),_SapporoWeather.z*smoothstep(.39,.94,n.y)*(.55+.42*grain));
    }
    if(k==29){
        float grit=fieldNoise(w.xz*6.0+w.y*2.43+_Time.y*3.);
        return lerp(paint, float3(.86,.96,1.),.32+.54*grit)*(.88+.17*grit);
    }
    if(w.y<-.12 && w.x>74 && w.x<126 && w.z>14 && w.z<64 && k!=9){
        float t=w.z>40 ? (w.x-87.375)/37.13 : (w.x-75.295)/31.549;
        float lamps=.5+.5*cos(t*69.115);
        float fall=yodoPassage(w)*smoothstep(0,.09,t)*(1-smoothstep(.91,1,t));
        float3 pool=float3(1.,.938,.814)*(.55+.45*lamps);
        albedo+=fall*(pool*(paint*.205+.042)*(.82+.32*_SapporoTime.z));
    }
    if(k==9||k>=13||k==5) return albedo;
    float2 q=kyotoPlan(w.xz);
    float close=1-smoothstep(30,140,distance(_WorldSpaceCameraPos,w));
    if(k==10){
        float2 g=float2(q.x*.65+q.y*.45, w.y*35+q.y*17);
        float grain=fieldNoise(g+fieldNoise(g*.09)*.84);
        albedo*=1+(grain-.5)*close*.17;
    }
    if(k==3||k==2){
        float rim=pow(1-saturate(abs(dot(n,v))),3.8);
        albedo+=float3(.073,.113,.134)*rim*(k==3?.85:.32);
    }
    // Luminaires in the covered galleries are warm. The directional atlas
    // leaves all exterior stairs and uncovered courtyards open to rain.
    if(q.y>162 && q.y<455 && q.x> -495 && q.x<90){
        float roof=fieldRoof(w+n*.086);
        float2 cell=abs(frac((q+float2(1,1.75))/float2(6,5))-.5);
        float pool=exp(-dot(cell,cell)*7.);
        float3 warm=float3(1,.935,.813);
        float lamp=(.09+.16*pool)*(.68+.45*_SapporoTime.z+.29*_SapporoWeather.x);
        float3 colour=max(albedo,paint*(.625+.04*pool))+warm*lamp*paint;
        if(k==1 && n.y>.88){
            // Integrate a 3 mm joint over the projected footprint, keeping
            // a constant mean instead of alternating one-pixel black lines.
            float2 uv=q/float2(.60,.45);
            float2 fw=max(.0002,1.56*fwidth(uv));
            float2 phase=abs(frac(uv+.5)-.5);
            float2 halfWidth=.0015/float2(.60,.45);
            float2 overlap=saturate((min(phase+fw*.5,halfWidth)-max(phase-fw*.5,-halfWidth))/fw);
            overlap=lerp(overlap,halfWidth*2.,smoothstep(.17,.84,fw));
            float edge=max(overlap.x,overlap.y);
            float fade=1.-smoothstep(.09,.68,max(fw.x,fw.y));
            // Blend neighbouring colours across a pixel at the seam.
            float2 dir=sign(frac(uv)-.5);
            float2 f=smoothstep(.5-.5*fw,.5+.5*fw,abs(frac(uv)-.5));
            float2 id=floor(uv);
            float batch=(lerp(lerp(hash(id),hash(id+float2(dir.x,0)),f.x),
                              lerp(hash(id+float2(0,dir.y)),hash(id+dir),f.x),f.y)-.5)*fade;
            float4 finish=tex2Dgrad(_YodoFiber,q*.76,ddx(q)*1.14,ddy(q)*1.14);
            float flecks=(finish.a-.5)*.104+(finish.b-.5)*.090;
            float spread=fieldNoise(q*.78)-.5;
            float3 quartz=paint*(1.+.082*batch-.245*edge+flecks+.040*spread);
            float3 floorTone=quartz*(.855+lamp*warm*.97);
            float2 glint=q-kyotoPlan(v.xz)*3.83/max(.20,v.y);
            float lights=min(abs(glint.y-207.4),abs(glint.y-225.5));
            float gloss=exp2(-1.75*lights*lights)*(.37+.63*pool);
            float footing=min(min(abs(q.y-200.28),abs(q.y-201.88)),min(abs(q.y-233.82),abs(q.y-235.82)));
            floorTone*=1.-.143*exp2(-footing*6.);
            floorTone+=warm*gloss*(.041+.09*pow(1.-saturate(v.y),3.));
            // Remove the high-frequency legacy procedural UV hash even on open landings.
            colour=floorTone;
            albedo=quartz*clamp(dot(albedo,float3(.25,.55,.2))/max(.1,dot(paint,float3(.25,.55,.2))),.64,1.14);
            albedo=lerp(albedo,quartz,.88);
        }else if(k==7){
            float stipple=tex2D(_YodoFiber,(q+w.y*float2(.73,.39))*1.46).a-.5;
            colour*=1.+stipple*.083;
            float3 h=normalize(v+float3(.09,1,-.17));
            colour+=.045*warm*pow(saturate(dot(n,h)),27)*pool;
        }
        albedo=lerp(albedo,colour,roof);
    }
    return albedo;
}
#endif
