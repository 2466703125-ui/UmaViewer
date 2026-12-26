#ifndef HANSHIN_CANOPY_INCLUDED
#define HANSHIN_CANOPY_INCLUDED
// R = vertical shelter. GBA = projected noon, dawn and evening blockers.
// Encoded at 20 cm intervals. Outside the surveyed rectangle depth is invalid.
sampler2D _FieldDepth;
float _FieldActive;
float2 fieldUV(float2 xz){if(_FieldActive>2.5)return (xz+float2(768,360))/float2(1536,960);if(_FieldActive>1.5)return (xz+float2(960,288))/float2(1536,960); return (xz+float2(60,40))/float2(768,512);}
float4 fieldSample(float2 st){
 if(any(st<=0)||any(st>=1)||_FieldActive<.5)return -8;
 return tex2Dlod(_FieldDepth,float4(st,0,0))*(_FieldActive>1.5?76.5:51)-7;
}
// Signed distances to the four portal planes in Horse/sections.csv.
// The highest roof texel alone is ambiguous along the narrow curved walls.
float yodoPassage(float3 p){
 if(p.y>-.12||p.x<69||p.x>131||p.z<11||p.z>69)return 0;
 bool east=p.z>39;
 float2 nearEdge=east?float2(87.37478,59.73997):float2(75.29490,25.18914);
 float2 farEdge=east?float2(124.50460,48.33876):float2(106.84450,18.33627);
 float atEntry=dot(p.xz-nearEdge,east?float2(.9867,-.1625):float2(.98698,-.16082));
 float atExit=dot(farEdge-p.xz,east?float2(.9185,-.3954):float2(.84195,-.53956));
 return smoothstep(-3.4,2.7,min(atEntry,atExit));
}
float fieldRoof(float3 w){
 return smoothstep(.20,.58,fieldSample(fieldUV(w.xz)).r-w.y);
}
float fieldShade(float3 p,float4 hour){
 if(_FieldActive<.5)return 0;
 float3 z=float3(fieldSample(fieldUV(p.xz-p.y*float2(-.28,-.18)/.94)).g,
                 fieldSample(fieldUV(p.xz-p.y*float2(.92,.32)/.23)).b,
                 fieldSample(fieldUV(p.xz-p.y*float2(-.96,-.24)/.19)).a);
 return dot(smoothstep(.19,.73,z-p.y),float3(saturate(1-hour.x-hour.y),hour.xy));
}
#endif
