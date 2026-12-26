#ifndef KYOTO_FINISH_INCLUDED
#define KYOTO_FINISH_INCLUDED
// Local axes of the Yodo front straight, clockwise from Unity X.
float2 kyotoPlan(float2 p) {
    return float2(dot(p,float2(.98836151,-.15212339)), dot(p,float2(.15212339,.98836151)));
}
float3 kyotoFinish(float3 albedo,float3 paint,float3 w,float3 n,float3 v,float k,float pixel){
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
