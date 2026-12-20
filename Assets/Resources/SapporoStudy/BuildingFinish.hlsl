#ifndef SAPPORO_BUILDING_FINISH
#define SAPPORO_BUILDING_FINISH

// Approximate a narrow strip's pixel coverage. Keep its integrated width
// when the footprint overtakes the feature, including at grazing angles.
float trimStrip(float d,float halfWidth,float footprint)
{
    float blur=max(.001,.5*footprint);
    return saturate(min(halfWidth+blur-abs(d),2*halfWidth)/(2*blur));
}

// Intersect the transmitted ray with the floor, soffit, partitions and
// back wall of a shallow room. All distances are measured in facade metres.
// Bay origin and pitch follow the window groups in FinishArchitecture.
float3 roomBehindGlass(float2 p,float2 slope,float aboveSill,float height,float2 bay,float3 tint)
{
    float2 pixel=fwidth(p);
    float pitch=bay.y;
    float x=(p.x-bay.x)/pitch;
    float3 seed=dropSeed(float2(floor(x)+bay.x,round(p.y-aboveSill)));
    float2 span=float2(pitch,height);
    float2 at=float2(frac(x)*pitch,aboveSill);
    float2 stop=lerp(at,span-at,step(0,slope))/max(.0001,abs(slope));
    float depth=2.5+seed.x*1.55;
    float travel=min(depth,min(stop.x,stop.y));
    float2 hit=at+slope*travel;
    float2 corner=min(hit,span-hit);
    float ceiling=smoothstep(height-.16,height,hit.y);
    float endWall=smoothstep(depth-.22,depth,travel);
    float reveal=smoothstep(.0,.18,min(corner.x,corner.y));
    float3 room=tint*(.77+.42*seed.z)*(.69+.24*endWall+.38*ceiling+.15*reveal);
    // A recessed ceiling tray and a narrow partition a little inside the glass.
    float tray=trimStrip(travel-1.46,.18,pixel.y+.075);
    float panel=trimStrip(frac(hit.x*3/pitch)-.5,.26,pixel.x*3/pitch+.065);
    room+=float3(.36,.31,.23)*ceiling*tray*panel*(.48+.52*seed.y);
    float pier=trimStrip(frac((at.x+slope.x*.78)*2/pitch)-.5,.033,pixel.x*2/pitch);
    room*=1-.42*pier*smoothstep(.64,.8,travel);
    // Roller shades sit just behind the pane and move less than the far wall.
    float shadeY=at.y+slope.y*.13;
    float shade=smoothstep(height*(.29+.59*seed.y),height*(.29+.59*seed.y)+pixel.y+.015,shadeY);
    float slats=trimStrip(frac(shadeY*5.6)-.5,.16,pixel.y*5.6+.04)*(1-smoothstep(.045,.16,pixel.y));
    return lerp(room,float3(.426,.454,.451)+.13*slats,shade*smoothstep(.22,.72,seed.x)*.86);
}

// Long runoff tracks remain visible beyond the range at which individual
// beads resolve. Positive time moves the beads down the window.
float3 glassDrops(float2 p)
{
    // A shallow wind-driven slant on the long runoff trails. Limit the
    // offset to the drop's local neighbourhood, even on the upper storeys.
    p.x+=.018*_SapporoWind.x*_SapporoWind.z*sin(1.22*p.y+.38*p.x);
    float2 pixel=fwidth(p);
    float size=length(pixel);
    float3 wet=0;
    [branch] if(size<.065)
    {
        float u=p.x*5.7+.031*sin(11*p.y+3*p.x);
        float3 lane=dropSeed(float2(floor(u),47));
        float dx=frac(u)-.21-.58*lane.x;
        float v=frac(p.y*(.52+.73*lane.y)+lane.z+_SapporoWeather.w*(.081+.17*lane.x));
        float tail=smoothstep(0,.085,v)*(1-smoothstep(.14,.84,v));
        float streak=trimStrip(dx,.018+.032*lane.z,5.7*pixel.x+.036);
        streak*=tail*(1-smoothstep(.018,.065,size));
        wet=float3(.069*sign(dx),.012,.112)*streak;
    }
    [branch] if(size<.009)
    {
        float2 q=p*float2(29,6.4);
        float3 column=dropSeed(float2(floor(q.x),91));
        q.y+=column.y+_SapporoWeather.w*(.31+1.07*column.x);
        float3 seed=dropSeed(floor(q));
        float2 d=frac(q)-.5;
        d.x-=.61*(seed.x-.5)+.046*sin(p.y*39+column.z*11);
        float2 bulb=d*float2(1,2.74);
        float drop=1-smoothstep(.041,.085+.043*seed.y,length(bulb));
        float trail=(1-smoothstep(.014,.048,abs(d.x)))*saturate(d.y*17)*(1-smoothstep(.1,.48,d.y));
        wet+=float3(bulb*drop,.29*drop+.16*trail)*(1-smoothstep(.0018,.009,size));
    }
    return wet;
}

// Machine marks run along the length (Y), with a second, broader finish
// visible at intermediate distances. Fade each octave independently.
float brushedAlloy(float2 p,float2 pixel)
{
    float grain=dropSeed(floor(p*float2(391,7))).x-.5;
    float bands=dropSeed(floor(p*float2(53,2))).y-.5;
    return grain*(1-smoothstep(.0009,.0035,pixel.x))+
        .54*bands*(1-smoothstep(.004,.019,pixel.x));
}
#endif
