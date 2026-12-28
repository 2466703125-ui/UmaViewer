Shader "Course/KyotoTrackBlades" {
Properties {
    _YodoBounce("Sky and bounce",2D)="black"{}
    _YodoFiber("Surface detail",2D)="gray"{}
    _TokyoLane("Plan",2D)="black"{} }
SubShader {
    Tags { "Queue"="Geometry+6" "RenderType"="Opaque" }
    Pass {
        Cull Off ZWrite On
        CGPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #include "TokyoTrackField.hlsl"
        #include "KyotoLight.hlsl"
        #include "SapporoStudy/WalkerProjection.hlsl"
        sampler2D _WalkerMask;
        struct Input {
            float4 vertex:POSITION;
            float4 colour:COLOR;
            float4 displacement:TEXCOORD0; // rest offset XYZ, tip factor + 2 for fine layer
        };
        struct Output {
            float4 pos:SV_POSITION;
            float3 world:TEXCOORD0;
            half4 tint:COLOR;
            half lateral:TEXCOORD1;
        };
        Output vert(Input i)
        {
            Output o;
            float3 root=i.vertex.xyz-i.displacement.xyz;
            float3 w=mul(unity_ObjectToWorld,float4(root,1)).xyz;
            // 4..5 tags buried rim and raised tip of a grain cluster. Keep
            // these still, even in strong winds and under a jumping runner.
            if(i.displacement.w>3.5){
                // Transition to the filtered aggregate texture before the
                // projected rims degenerate into single bright/dark pixels.
                // Preserve the full stones when using a narrow macro lens.
                float lens=clamp(.5*abs(UNITY_MATRIX_P._m11)*_ScreenParams.y/1440.,.63,2.53);
                float fade=1.-smoothstep(.96,2.98,distance(w,_WorldSpaceCameraPos)/lens);
                float3 vertex=root+i.displacement.xyz*fade;
                o.world=mul(unity_ObjectToWorld,float4(vertex,1)).xyz;
                o.pos=UnityObjectToClipPos(float4(vertex,1));
                o.lateral=fade;
                o.tint=half4(i.colour.rgb,i.displacement.w);
                return o;
            }
            float fine=step(1.5,i.displacement.w);
            float tip=i.displacement.w-fine*2;
            float range=distance(w,_WorldSpaceCameraPos);
            float fade=1-smoothstep(lerp(10.,4.,fine),lerp(22.,7.8,fine),range);
            TokyoLane lane=TokyoRead(root.xz);
            float nap=clamp(4.*lane.nap,-1.,1.)*lane.coverage;
            float wet=courseWetness();
            float snow=saturate(_SapporoWeather.z);
            float2 wind=courseWindDirection();
            float t=_SapporoWeather.w;
            float wave=.42+.51*sin(dot(w.xz,float2(.61,.47))-t*2.7)
                            +.19*sin(dot(w.xz,float2(2.41,-1.76))-t*5.4);
            float2 bend=wind*wave*_SapporoWind.z*(1.-.54*snow);
            float3 leaf=i.displacement.xyz;
            leaf.xz+=tip*tip*(.022*nap*lane.along+.021*bend);
            leaf.y*=1.-.205*lane.wear-.11*wet-.14*snow;
            // A runner compresses the blades within the last 19 cm. The
            // projected shadow and leaf motion release naturally in a jump.
            float3 contact=w-_WalkerOrigin.xyz;
            float crush=step(.5,_WalkerOrigin.w)*(1.-smoothstep(1.,1.32,_WalkerOrigin.w))
                       *(1.-smoothstep(.055,.205,length(contact.xz)))*(1.-smoothstep(.08,.32,abs(contact.y)));
            leaf.y*=1.-.72*crush;
            leaf.xz+=contact.xz*(.25*tip*crush);
            float3 p=root+leaf*fade;
            o.world=mul(unity_ObjectToWorld,float4(p,1)).xyz;
            o.pos=UnityObjectToClipPos(float4(p,1));
            o.lateral=i.colour.a*2.-1.;
            float3 colour=i.colour.rgb*(.56+.49*smoothstep(0.,.91,tip)+.040*nap);
            colour*=1.+lane.wear*float3(.10,-.041,-.075);
            colour*=1.+lane.jump*float3(.18,-.051,-.12);
            colour*=1.-.19*wet-.08*crush;
            o.tint=half4(lerp(colour,float3(.79,.84,.88),snow*(.25+.40*tip)),tip);
            return o;
        }
        half4 frag(Output i):SV_Target
        {
            float3 v=normalize(_WorldSpaceCameraPos-i.world);
            float3 sun=courseSun();
            float3 normal=cross(ddx(i.world),ddy(i.world));
            float3 n=normal*rsqrt(max(1.e-24,dot(normal,normal)));
            float wet=courseWetness();
            float tip=i.tint.w;
            float rib=(1.-smoothstep(.04,.19,abs(i.lateral)))*(1.-smoothstep(.13,.73,fwidth(i.lateral)));
            float3 c=i.tint.rgb*(.908+.118*abs(dot(n,sun))+.049*i.lateral+.095*rib);
            float transmission=pow(saturate(dot(-v,sun)),3.);
            float gloss=pow(saturate(abs(dot(n,normalize(v+sun)))),22.);
            float clear=(1.-_SapporoWeather.x)*(1.-_SapporoTime.z);
            c*=1.+_TokyoFinish.z*float3(.032,.011,-.037)-_TokyoFinish.w*.037;
            c+=saturate(tip)*(transmission*float3(.060,.084,.022)*clear*(1.-.65*wet)
                   +gloss*float3(.043,.062,.036)*(.25+wet));
            if(tip>3.5){
                float height=tip-4.;
                float3 face=n.y<0.?-n:n;
                float micro=tex2D(_YodoFiber,i.world.xz/.96).a-.5;
                float3 mineral=i.tint.rgb*(.74+.13*height+.20*saturate(dot(face,sun))+.17*micro);
                mineral+=.046*gloss*(.28+wet);
                c=lerp(float3(.684,.571,.428),mineral,saturate(i.lateral))*(1.-wet*.19);
            }
            c=yodoGroundLight(i.world,c);
            float3 p=i.world-_WalkerOrigin.xyz;
            [branch] if(_WalkerOrigin.w>.5 && abs(p.y)<.38 && dot(p.xz,p.xz)<40) {
                float2 uv=walkerUV(i.world);
                float2 t=float2(.0038,.0019);
                float shadow=.5*(tex2Dlod(_WalkerMask,float4(uv+t,0,0)).r+
                                   tex2Dlod(_WalkerMask,float4(uv-t,0,0)).r);
                float nearContact=.36*exp2(-9.*dot(p,p))*(1.-smoothstep(1.,1.32,_WalkerOrigin.w));
                c*=1.-max(nearContact,shadow*(.55-.36*_SapporoWeather.x)*(1.-.7*_SapporoTime.z))
                        *(1.-smoothstep(.17,.38,abs(p.y)));
            }
            return half4(c,1);
        }
        ENDCG
    }
}
}
