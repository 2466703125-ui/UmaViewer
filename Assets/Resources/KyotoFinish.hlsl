#ifndef KYOTO_FINISH_INCLUDED
#define KYOTO_FINISH_INCLUDED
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
        float sun=saturate(.38+.47*n.y+.42*dot(n,courseSun()));
        if(k==34)return albedo*(.72+.44*fieldNoise(float2(a.x*13,w.y*2.6)));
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
        // A projected height atlas is discontinuous when seen from a steep
        // face. At grazing angles the canopy receives broad, scattered sky
        // light. Keep the directional atlas on flat crowns and terrain.
        float flank=1-smoothstep(.12,.70,abs(n.y));
        float lateral=lerp(.76,.98,sun)+.06*(macro-.5);
        float3 canopy=lerp(albedo,paint*lateral,(k==32?.94:.61)*flank);
        float3 c=canopy*tone*max(.27,rough)*(.88+.17*sun);
        c+=float3(.040,.045,.025)*pow(saturate(.57+relief*.91),5)*sun;
        c+=paint*float3(.48,.38,.085)*(k==33?.25:.115)*wrap;
        c+=float3(.08,.107,.124)*_SapporoWeather.y*pow(saturate(dot(reflect(-v,n),courseSun())),13.);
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
        if(k==1||k==7){
            float grain=hash(floor(w.xz*170.))-.5;
            colour*=1+grain*.085*(1-smoothstep(.004,.026,pixel));
            float3 h=normalize(v+float3(.09,1,-.17));
            colour+=.061*warm*pow(saturate(dot(n,h)),27)*pool;
        }
        albedo=lerp(albedo,colour,roof);
    }
    return albedo;
}
#endif
