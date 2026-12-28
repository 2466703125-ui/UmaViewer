#ifndef KAWASAKI_GRASS_INCLUDED
#define KAWASAKI_GRASS_INCLUDED
// The existing CC0 Sapporo texture has bilinear filtering. Blend adjacent
// mip levels here so running across a mip boundary cannot snap the grain.
sampler2D _KawasakiLawnNormal;
float3 kwLawnSample(sampler2D source,float2 uv,float footprint)
{
    float l=clamp(log2(max(.001,footprint*1024.)),0.,10.);
    float m=floor(l);
    float3 lo=tex2Dlod(source,float4(uv,0,m)).rgb;
    float3 hi=tex2Dlod(source,float4(uv,0,min(10.,m+1.))).rgb;
    return lerp(lo,hi,l-m);
}
float3 KawasakiMownGrass(float3 baseTint,float2 p,float3 view,float pixel)
{
    float2 a=float2(.940*p.x+.341*p.y,.940*p.y-.341*p.x);
    float2 b=float2(.726*p.x-.688*p.y,.726*p.y+.688*p.x);
    float m=fieldNoise(a*.116)-.5;
    float strip=sin(1.07*p.x+.26*m);
    float cut=strip*rsqrt(.48+strip*strip)*(1.-smoothstep(.85,2.4,pixel));
    float clump=fieldNoise(b*1.31)-.5;
    // Keep resolved blades in the middle distance. Use the shallow
    // normal and two rotated scales from Sapporo's summer ground.
    float2 uv=b*.087+.37;
    float3 cluster=kwLawnSample(_KawasakiLawn,uv,pixel*.087);
    float2 tuftNormal=kwLawnSample(_KawasakiLawnNormal,uv,pixel*.087).xy*2.-1.;
    float2 slope=float2(.726*tuftNormal.x+.688*tuftNormal.y,.726*tuftNormal.y-.688*tuftNormal.x);
    float relief=dot(slope,.29*courseSun().xz+.17*view.xz);
    float cover=kwLawnSample(_KawasakiLawn,a*.276,pixel*.276).g-.378;
    float detail=kwLawnSample(_KawasakiLawn,b*.823+.24,pixel*.823).g-.378;
    float tuft=(fieldNoise(a*float2(14.6,24.5))-.5)*(1.-smoothstep(.008,.022,pixel));
    float fine=(fieldNoise(b*float2(121.,64.))-.5)*(1.-smoothstep(.002,.005,pixel));
    float light=(.045+.039*view.x*(1.-_SapporoWeather.x))*cut;
    float3 c=baseTint*float3(.911,.978,.899);
    c*=.99+light+.131*m+.116*clump*(1.-smoothstep(.14,.49,pixel));
    c*=max(.53,1.+1.24*cover+.87*detail+.184*tuft+.215*fine+relief
           +1.51*(cluster.g-.378)+.54*(cluster-float3(.431,.378,.243)));
    c+=float3(.062,.024,-.021)*m;
    return c;
}
#endif
