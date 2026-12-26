Shader "Course/HanshinRunningRail"
{
    Properties { _Haze ("Distance tint",Color) = (.76,.85,.91,1) }
    SubShader
    {
        Tags {"Queue"="Geometry" "RenderType"="Opaque"}
        Pass
        {
            Cull Back ZWrite On
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SapporoStudy/Wind.hlsl"
            float4 _SapporoSun, _SapporoTime;
            half4 _Haze;
            struct App
            {
                float4 vertex:POSITION;
                float3 normal:NORMAL;
                float4 profile:TEXCOORD0;
            };
            struct Vtx
            {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 normal:TEXCOORD1;
                float4 profile:TEXCOORD2;
            };
            Vtx vert(App i)
            {
                Vtx o;
                o.pos=UnityObjectToClipPos(i.vertex);
                o.world=mul(unity_ObjectToWorld,i.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(i.normal);
                o.profile=i.profile;
                return o;
            }
            float grain(float3 p)
            {
                p=frac(floor(p)*float3(.1031,.1030,.0973));
                p+=dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z)-.5;
            }
            float band(float d,float radius,float aa)
            {
                return 1-smoothstep(radius-aa,radius+aa,d);
            }
            float4 frag(Vtx i):SV_Target
            {
                float3 N=normalize(i.normal);
                float3 toEye=_WorldSpaceCameraPos-i.world;
                float dist=max(.001,length(toEye));
                float3 view=toEye/dist;
                float3 sun=_SapporoSun.w>.5 ? _SapporoSun.xyz : float3(-.28,.94,-.18);
                float wet=courseWetness(),cloud=saturate(_SapporoWeather.x);
                float h=i.profile.z;
                float run=i.profile.w<0 ? 1 : min(i.profile.x,i.profile.y);
                float footprint=max(.00035,max(fwidth(i.profile.x),fwidth(i.profile.y)));
                float edgeAA=clamp(.65*fwidth(h),.015,.52);
                float metal=1-smoothstep(-.48-edgeAA,-.48+edgeAA,h);
                float3 paint=lerp(float3(.923,.928,.900),float3(.111,.401,.282),metal);
                // Filter narrow ferrule edges against the projected pixel width.
                // The geometric sleeve remains visible when these marks fade.
                float close=1-smoothstep(16,51,dist);
                float stripWeight=close*(1-smoothstep(.010,.044,footprint));
                float sealWeight=close*(1-smoothstep(.003,.012,footprint));
                float aa=min(.017,footprint*.66+.0004);
                float fit=band(run,.076,aa)*stripWeight;
                float green=band(abs(run-.056),.009,aa)*stripWeight;
                float groove=band(abs(run-.074),.002,aa)*sealWeight;
                float seam=band(run,.0025,aa)*sealWeight;
                paint=lerp(paint,float3(.764,.819,.793),fit*(1-metal)*.66);
                paint=lerp(paint,float3(.101,.335,.226),green*.94);
                paint*=1-.23*groove-.39*seam;

                // Recessed side heads, a narrow ferrule shadow and lightly
                // weathered paint. No extra coplanar geometry or decal pass.
                float2 boltUV=float2(run-.027,(h+.09)*i.profile.w);
                float bolt=length(boltUV);
                float washer=band(bolt,.008,aa)*sealWeight;
                float head=band(bolt,.005,aa)*sealWeight;
                paint*=1-.54*washer;
                paint=lerp(paint,float3(.72,.75,.71)+clamp(boltUV.y*42,-.16,.17),head);
                float grainFade=1-smoothstep(.0018,.006,footprint);
                float marks=grain(i.world*211)*grainFade+.76*grain(i.world*42)*stripWeight;
                float runOff=grain(float3(i.world.x*49,i.world.y*3,i.world.z*49));
                paint*=1+close*marks*.062+runOff*.059*stripWeight*(1-saturate(h));
                float snow=smoothstep(.49,.90,N.y)*_SapporoWeather.z;
                paint=lerp(paint,float3(.94,.958,.98),snow);
                // The climate pass handles exposure, fog and day colour.
                // This material supplies only the local sky/ground gradient
                // and the view-dependent highlight on the wet curved cover.
                float sky=saturate(N.y*.5+.5);
                float hot=saturate(dot(reflect(-view,N),sun));
                float grazing=pow(1-saturate(dot(N,view)),4);
                float shine=pow(hot,lerp(27,75,wet))*(1-cloud*.87)*(1-_SapporoTime.z);
                float3 tint=lerp(float3(.89,.936,.825),float3(.98,.992,1),sky);
                float light=.738+.202*sky+.091*saturate(dot(N,sun))*(1-cloud);
                float3 col=paint*tint*light*(1-.053*wet);
                col+=(.035+.114*wet)*(shine+grazing*.53)*(1-snow);
                col=lerp(col,_Haze.rgb,saturate((dist-80)/1200)*.27);
                return float4(col,1);
            }
            ENDCG
        }
    }
}
