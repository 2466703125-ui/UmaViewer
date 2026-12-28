Shader "Course/KawasakiGrass" {
SubShader {
    Tags { "Queue"="Geometry+6" "RenderType"="Opaque" }
    Pass {
        Cull Off ZWrite On
        CGPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        #include "HanshinCanopy.hlsl"
        #include "SapporoStudy/Cycle.hlsl"
        #include "SapporoStudy/Wind.hlsl"
        #include "SapporoStudy/WalkerProjection.hlsl"
        sampler2D _PlantMask, _WalkerMask;
        float4 _PlantRect;
        float _HanshinGrassShadow;

        struct Input {
            float3 offset:POSITION;
            float3 root:TEXCOORD0;
            float4 colour:COLOR;
        };
        struct Output {
            float4 pos:SV_POSITION;
            float3 w:TEXCOORD0;
            half3 colour:COLOR;
        };

        Output vert(Input i)
        {
            Output o=(Output)0;
            o.pos=float4(0,0,-2,1);
            // Wrap the anchor by whole metres only. A shift to the next tile
            // occurs beyond the fully faded radius. No camera-relative jitter.
            float period=i.root.z;
            float2 anchor=i.root.xy+period*floor((_WorldSpaceCameraPos.xz-i.root.xy)/period+.5);
            float3 root=float3(anchor.x,0.,anchor.y);
            float d=distance(_WorldSpaceCameraPos,root);
            float fade=1.-smoothstep(.255,.474,d/period);
            [branch] if(fade<=0.||_WorldSpaceCameraPos.y<-.08) return o;
            float2 uv=(anchor-_PlantRect.xy)*_PlantRect.zw;
            // Sample diagonally on both sides. The bilinear mask and inset
            // keep even bent tips inside the grass rather than over the road.
            float2 halfCell=.0625*_PlantRect.zw;
            float cover=tex2Dlod(_PlantMask,float4(uv+halfCell,0,0)).r;
            cover=min(cover,tex2Dlod(_PlantMask,float4(uv-halfCell,0,0)).r);
            halfCell.x=-halfCell.x;
            cover=min(cover,tex2Dlod(_PlantMask,float4(uv+halfCell,0,0)).r);
            cover=min(cover,tex2Dlod(_PlantMask,float4(uv-halfCell,0,0)).r);
            [branch] if(cover<.998) return o;
            float wet=courseWetness(),snow=saturate(_SapporoWeather.z);
            float3 rel=root-_WalkerOrigin.xyz;
            float press=step(.5,_WalkerOrigin.w)*(1.-smoothstep(1.,1.32,_WalkerOrigin.w))
                        *(1.-smoothstep(.06,.21,length(rel.xz)))*(1.-smoothstep(.08,.28,abs(rel.y)));
            float t=_SapporoWeather.w,tip=i.colour.w;
            float gust=.38+.3*sin(dot(anchor,float2(.61,.41))-2.6*t)
                        +.16*sin(dot(anchor,float2(1.5,-2.07))-4.2*t);
            float2 wind=courseWindDirection()*gust*saturate(_SapporoWind.z);
            float3 leaf=i.offset;
            leaf.xz+=tip*(wind*.016*(1.-snow)+press*rel.xz*.14);
            leaf.y*=1.-.13*wet-.55*snow;
            leaf.y*=1.-.73*press;
            o.w=root+leaf*fade;
            o.pos=mul(UNITY_MATRIX_VP,float4(o.w,1));
            float contrast=fade*(1.-smoothstep(2.5,10.,d)*.81);
            float3 colour=lerp(float3(.368,.526,.246),i.colour.rgb,contrast);
            o.colour=lerp(colour,float3(.78,.815,.81),snow*(.64+.25*tip));
            return o;
        }

        half4 frag(Output i):SV_Target
        {
            float sun=(1.-_SapporoTime.z)*(1.-_SapporoWeather.x*.74);
            float shade=fieldShade(i.w,_SapporoTime);
            float3 c=i.colour*(.78+.22*saturate(courseSun().y))*(1.-.30*sun*shade);
            float3 rel=i.w-_WalkerOrigin.xyz;
            [branch] if(_HanshinGrassShadow>.5 && _WalkerOrigin.w>.5 && abs(rel.y)<.38 && dot(rel.xz,rel.xz)<40.)
            {
                float2 uv=walkerUV(i.w);
                float2 ds=float2(.0034,.0017);
                float silhouette=.5*(tex2Dlod(_WalkerMask,float4(uv+ds,0,0)).r
                                   +tex2Dlod(_WalkerMask,float4(uv-ds,0,0)).r);
                float contact=.38*exp2(-9.*dot(rel,rel))*(1.-smoothstep(1.,1.35,_WalkerOrigin.w));
                float caster=silhouette*(.56-.38*_SapporoWeather.x)*(1.-.7*_SapporoTime.z);
                c*=1.-(1.-smoothstep(.17,.38,abs(rel.y)))*max(contact,caster);
            }
            return half4(c,1);
        }
        ENDCG
    }
}
}
