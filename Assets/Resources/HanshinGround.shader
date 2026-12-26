Shader "Course/HanshinGround" {
Properties {
 _Map("Detail",2D)="gray"{} _Normal("Micro relief",2D)="bump"{}
 _Rough("Roughness",2D)="white"{} _Lane("Lane coordinates",2D)="black"{}
 _Meadow("Infield",Float)=0
 _HasLane("Surveyed",Float)=0 _Soil("Dirt",Float)=0 _Wet("Weather",Float)=0
}
SubShader {Tags {"Queue"="Geometry+9" "RenderType"="Opaque"}
Pass { Cull Off ZWrite Off ZTest LEqual Offset -1,-1 Blend DstColor Zero
CGPROGRAM
#pragma target 3.5
#pragma vertex vert
#pragma fragment frag
#include "UnityCG.cginc"
#include "SapporoStudy/Cycle.hlsl"
#include "SapporoStudy/Wind.hlsl"

sampler2D _Map,_Normal,_Rough,_Lane;
float4x4 _LaneSpace;
float _Soil,_Wet,_HasLane,_Meadow;
// World-space fits from the same nine beams ground-truthed in the Blender
// survey. The high traffic regions are offset from, not under, the brush.
static const float4 runUp[9]={
    float4(211.544337,49.227536,-0.9571151,0.28969357),
    float4(92.510901,85.285719,-0.95711588,0.28969099),
    float4(-11.136117,117.037176,-0.95711552,0.28969217),
    float4(-158.45269,-72.065323,0.24529795,-0.96944344),
    float4(86.855788,-90.237189,0.81832583,0.57474735),
    float4(160.398516,-38.179497,0.81698431,0.57665267),
    float4(248.476641,-149.618223,0.99954874,0.02989974),
    float4(74.330906,-155.422606,0.99939094,0.0347769),
    float4(-133.236336,99.871058,0.63579845,0.77184973)
};

float2 seedPair(float2 p){
    float3 v=frac(p.xyx*float3(.1031,.1137,.1099));
    v+=dot(v,v.yzx+33.33);
    return frac((v.xx+v.yz)*v.zy);
}
float grain(float2 p,float scale,float pixel){
    // Jitter a small spot inside each cell with a smooth edge and a
    // full fade *before* it becomes subpixel. No sharp square grid.
    float2 q=p*scale;
    float2 h=seedPair(floor(q));
    float2 d=frac(q)-.5+(h-.5)*.4;
    float spot=1-smoothstep(.006,.09,dot(d,d));
    return spot*(h.x+h.y-1)*(1-smoothstep(.11,.54,pixel*scale));
}

float hoof(float2 p,float2 forward,float pixel,float pressure){
    // Scattered local impressions left by earlier traffic. An open heel,
    // compacted toe, and rolled lip, all in the LOCAL forward frame.
    // Both the impression and its antialiasing support fit inside the cell.
    float2 q=p*1.21;
    float2 r=seedPair(floor(q)+float2(7,61));
    float2 h=seedPair(floor(q)+float2(17,13));
    float2 d=(frac(q)-.5-(r-.5)*.62)/1.21;
    float2 side=float2(-forward.y,forward.x);
    float2 xy=float2(dot(d,side),dot(d,forward));
    xy+=float2(-xy.y,xy.x)*(h.x-.5)*.47;
    xy*=lerp(.88,1.17,r.y);
    float a=length(xy*float2(1.12,1));
    float aa=clamp(pixel*.63,.001,.012);
    float heel=smoothstep(-.052-aa,-.026+aa,xy.y+.28*abs(xy.x));
    float ring=1-smoothstep(.004,.012+aa,abs(a-.059));
    float lip=1-smoothstep(.002,.008+aa,abs(a-.075));
    float depression=1-smoothstep(.04,.060+aa,a);
    float strength=saturate((pressure*.46+.20-h.y)*5);
    return (.127*lip-.24*ring-.086*depression)*heel*strength*(1-smoothstep(.007,.029,pixel));
}

struct output {float4 pos:SV_POSITION;float3 wp:TEXCOORD0;float2 track:TEXCOORD1;};
output vert(appdata_base v){
    output o;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.wp=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.track=mul(_LaneSpace,float4(o.wp,1)).xz;
    return o;
}
float4 frag(output i):SV_Target {
    float2 p=lerp(i.wp.xz,i.track,_HasLane);
    float2 dpdx=ddx(p),dpdy=ddy(p);
    float pixel=max(length(dpdx),length(dpdy));
    float3 eye=_WorldSpaceCameraPos-i.wp;
    float dist=length(eye);
    float3 view=eye/max(.0001,dist);
    float nearFade=(1-smoothstep(24.,126.,dist))*(1-smoothstep(.14,.6,pixel));
    float medium=(1-smoothstep(145.,410.,dist))*(1-smoothstep(.6,3.4,pixel));
    float wet=courseWetness();
    float weather=1-.68*saturate(_SapporoWeather.z);

    // HSW1 stores (lateral metres + 8) * 1024 in RG, with the tangent
    // scaled by coverage in BA. The neutral tangent is exactly (128,128).
    // No UV singularity at the finish, no lighting streak across a fork.
    float4 lane=tex2Dlod(_Lane,float4(p/float2(1024,512)+.5,0,0));
    float2 flow=(lane.ba*255-128)/127;
    float confidence=saturate(length(flow))*_HasLane*(1-_Meadow);
    float2 along=flow/max(.001,length(flow));
    float2 normal2=float2(-along.y,along.x);
    float across=dot(lane.rg,float2(65280,255))/1024-8;
    float transverse=max(abs(dot(normal2,dpdx)),abs(dot(normal2,dpdy)));
    float pressure=smoothstep(.25,2.3,across)*(1-smoothstep(3.,8.5,across));

    // Keep the very fine texture isotropic so local bends do not rotate
    // its origin or stretch it across a joint. The large-scale directional
    // features below follow the survey. The two normal JPGs are linear
    // RGB, not DXT5nm normal maps. Decode the actual R and G channels.
    float2 uv=float2(dot(p,float2(.951,-.309)),dot(p,float2(.309,.951)));
    float2 turn=float2(dot(p,float2(.646,.763)),dot(p,float2(-.763,.646)));
    float2 a=uv*lerp(1.17,1.03,_Soil),b=turn*.657+.17;
    float3 weights=float3(.27,.55,.18);
    float g=dot(tex2D(_Map,a).rgb,weights);
    float g2=dot(tex2D(_Map,b).rgb,weights);
    float rough=saturate(tex2D(_Rough,a).r);
    float2 bump=tex2D(_Normal,a).rg*2-1;
    float3 sun=courseSun();
    float2 normalXZ=float2(dot(bump,float2(.951,.309)),dot(bump,float2(-.309,.951)));
    float light=dot(normalXZ,sun.xz)*(.53-.22*_SapporoWeather.x);
    float relief=clamp((g-g2)*1.68+light,-.45,.39);
    float highlight=wet*(1-rough)*saturate(.35-view.y)*.47;
    float broad=SimplexNoise(p*.076);
    float fleck=SimplexNoise(turn*.72+float2(1.2,3.1));
    float mottle=.051*broad+.027*fleck*(1-smoothstep(.21,.7,pixel));

    float3 colour;
    [branch] if(_Soil<.5){
        // Alternating 3.75 m comb passes. The side of the blade facing
        // the eye brightens in raking light. Suppress width frequencies
        // in oblique and aerial views before they can form moire.
        float stripe=sin(across*.837758);
        float nap=lerp(stripe,clamp(stripe*4,-1,1),1-smoothstep(.08,.65,transverse));
        float sheen=.069+.043*dot(view.xz,along)*(1-.63*_SapporoWeather.x);
        float mow=confidence*nap*sheen*(1-smoothstep(.92,3.35,transverse));
        float wear=confidence*pressure*saturate(.56+.54*broad+.38*fleck);
        float fibre=0;
        [branch] if(pixel<.008 && nearFade>.001){
            fibre=.35*grain(uv*float2(1,.32),94,pixel)
                 +.21*grain(turn*float2(.32,1.),123,pixel);
        }
        // Less chlorophyll and a little thatch in the inner traffic band.
        // RG=65535 is reserved for the separate steeplechase turf mesh.
        // Spring noshiba, without the flat course's Italian rye overseed.
        float jumps=smoothstep(50.,55.,across)*_HasLane*(1-_Meadow);
        colour=float3(.956,.969,1.04)+weather*jumps*float3(.106,-.022,-.073);
        colour+=weather*medium*(wear*float3(.127,-.044,-.085)+broad*float3(.028,.006,-.017));
        [branch] if(jumps>.66&&dist<180){
            [unroll] for(int j=0;j<9;j++){
                float2 r=p-runUp[j].xy;
                float2 axis=runUp[j].zw;
                float station=dot(r,axis),side=abs(dot(r,float2(-axis.y,axis.x)));
                float bank=saturate(1-smoothstep(8.5,9.24,side));
                float threshold=j==1?.5:1.;
                float contact=bank*(1-smoothstep(threshold,threshold+.63,abs(station)));
                float departure=j==1&&station>0?5.27:3.82;
                float press=bank*(1-smoothstep(.4,2.7,abs(abs(station)-departure)));
                press*=saturate(.91+.76*fleck)*(.48+.52*(1-smoothstep(4.,9.,side)));
                colour*=1-contact*.246;
                colour+=weather*press*float3(.158,-.087,-.033);
                if(press>.04&&pixel<.031)colour*=1+hoof(p,axis,pixel,press)*press;
            }
        }
        if(_Meadow>.5){
            float drift=SimplexNoise(p*.029+.33)+.53*broad;
            float streak=sin(uv.x*.62+.30*sin(uv.y*.167));
            colour*=float3(.94,.918,1.023)+drift*float3(.072,.064,-.023);
            colour+=weather*(.025*streak+.085*fleck)*medium;
        }
        colour*=1+weather*((fibre+relief+highlight)*nearFade+(mottle+mow)*medium);
    }else{
        // Long maintenance passes with fine harrow teeth. Attenuate in the
        // projected *cross*-track direction so grooves remain stable down
        // the long straights. The widths and traffic marks are illustrative.
        float shifted=across+.018*broad+.004*fleck;
        float stroke=sin(shifted*2.856);
        float tooth=sin(shifted*87.2665);
        float rake=(tooth*.047+.012*(2*tooth*tooth-1)*(1-smoothstep(.005,.015,transverse)))
                   *(1-smoothstep(.012,.031,transverse));
        float compact=confidence*pressure*saturate(.61+.37*broad+.18*fleck);
        float fine=0;
        [branch] if(pixel<.035 && nearFade>.001){
            // Optical sand relief and small clumps only. No displacement
            // of the 90 mm cushion or alteration of collision geometry.
            fine=.62*grain(uv,500,pixel)+.36*grain(turn,97,pixel)+.21*grain(uv,21,pixel);
            fine+=hoof(turn,float2(dot(along,float2(.646,.763)),dot(along,float2(-.763,.646))),
                       pixel,pressure)*confidence*(.84+.33*wet);
        }
        float passes=confidence*(stroke*.028*(1-smoothstep(.25,.85,transverse))
                     +rake*(.88-.32*compact)*(1-.28*wet));
        colour=1-weather*compact*medium*float3(.048,.063,.077);
        colour+=weather*medium*broad*float3(.025,.009,-.016);
        colour*=1+weather*((fine+relief+highlight)*nearFade+(mottle+passes)*medium);
        colour*=1-wet*(.05+.04*compact*medium);
    }
    return float4(clamp(colour,.36,1.62),1);
}
ENDCG
} } }
