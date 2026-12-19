// All radiance below is linear. The lamp rows match SapporoLamps.cs.
float2 _LowSlope;
float _Oblique;
sampler2D _LowShade;

float shadowAt(float3 w)
{
    float2 uv=(w.xz+w.y*_LowSlope+float2(42,80))/1024+.5;
    float bias=saturate(max(abs(uv.x-.5),abs(uv.y-.5))*26-12);
    if(bias>=1) return 1;
    float shade=0;
    [unroll] for(int j=0;j<4;j++)
    {
        float2 q=uv+(float2(j&1,j>>1)-.5)/2048;
        shade+=smoothstep(.21,.72,tex2Dlod(_LowShade,float4(q,0,0)).r-w.y);
    }
    return 1-.25*shade*(1-bias);
}

float bell(float x) { return exp2(-x*x); }
float patch(float2 q) { return exp2(-dot(q,q)); }
float extent(float p,float a,float b,float f)
{
    return smoothstep(a-f,a,p)*(1-smoothstep(b,b+f,p));
}
float lampRow(float3 w,float3 ray,float rain,float start,float spacing,float count,float z,float endGap)
{
    float idx=clamp(round((w.x-start)/spacing),0,count-1);
    float strength=step(.5,abs(idx-endGap));
    float2 p=float2(start+idx*spacing,z);
    float lit=patch((w.xz-p)*.326)*strength;
    float reflected=0;
    if(rain>.01 && ray.y<-.016 && w.y<.26)
    {
        // A virtual light below the paving, stretched along the viewing ray.
        float2 mirrored=w.xz-ray.xz*((4.65+w.y)/ray.y);
        idx=clamp(round((mirrored.x-start)/spacing),0,count-1);
        float2 ds=mirrored-float2(start+idx*spacing,z);
        float2 along=ray.xz*rsqrt(.0001+dot(ray.xz,ray.xz));
        float spec=patch(float2(dot(ds,along)*.24,dot(ds,float2(along.y,-along.x))*2.7));
        reflected=rain*spec*step(.5,abs(idx-endGap))*(.66+.34*sin(41*w.x+27*w.z+_SapporoWeather.w));
    }
    return lit+.92*reflected;
}

float3 venueLight(float3 w,float3 ray,float rain)
{
    if(w.x< -194 || w.x>172 || w.z< -47 || w.z>232 || w.y>35) return 0;
    float warm=0, white=0;
    float ground=bell(w.y*.32);
    if(w.z>59)
    {
        // Soft grazing light from the roof, seat decks and ticket gates.
        float stand=extent(w.x,-48,107,7);
        float bays=.71+.29*bell((frac((w.x+48.81)/11.17)-.5)*3.5);
        warm+=stand*bays*(.39*patch((w.zy-float2(155,20))/float2(8,6))+
            .57*patch((w.zy-float2(152,9))/float2(8,5)));
        white+=stand*(.32+.28*bays)*patch((w.zy-float2(138,4))/float2(11,7));
        warm+=.88*patch((w.xz-float2(23,157))/float2(7,5))*bell(w.y*.2);
        warm+=extent(w.x,86,107,3)*.95*patch((w.zy-float2(148,1.45))/float2(4,3));
        warm+=extent(w.x,-150,-56,4)*.49*patch((w.zy-float2(154,1))/float2(7,3));
        warm+=extent(w.x,-6,64,2)*.37*patch((w.zy-float2(116.7,0))/float2(1.53,.8));
        white+=extent(w.x,-126,111,20)*.39*bell((w.z-99)/19)*ground;
        if(w.y<8 && w.z>111)
        {
            warm+=ground*(lampRow(w,ray,rain,88,7.6,4,126.45,-1)+
                lampRow(w,ray,rain,121,8,3,134.44,-1)+lampRow(w,ray,rain,-39.05,22.34,7,205.76,5));
            warm+=stand*.44*patch((w.zy-float2(191,1))/float2(6,4));
        }
    }
    else
    {
        warm+=ground*.69*(patch((w.xz-float2(-140,25))/float2(12,6))+
            patch((w.xz-float2(-34,35))/float2(12,6))+
            patch((w.xz-float2(46,35))/float2(12,6))+
            patch((w.xz-float2(-36.5,-3.3))/6));
    }
    return warm*float3(1.14,.599,.237)+white*float3(.816,.915,1);
}

float3 changeSunlight(float3 light,float sun,float bounce)
{
    float3 t=_SapporoTime.xyz;
    float3 fill=float3(.187,.205,.292)*lerp(.48,1,bounce);
    float3 morning=fill+float3(.998,.691,.415)*sun;
    float3 sunset=fill*.76+float3(1.19,.435,.141)*sun;
    float3 night=float3(.035,.064,.133)*(.41+.46*bounce+.24*sun);
    return light*saturate(1-t.x-t.y-t.z)+morning*t.x+sunset*t.y+night*t.z;
}
