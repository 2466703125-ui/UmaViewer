Shader "Course/KyotoViewingGlass"
{
    Properties {
        _Dome ("Daylight panorama", 2D) = "white" {}
        _YodoFiber ("Glass finish", 2D) = "gray" {}
    }
    SubShader {
        // Climate composites the opaque colour buffer at 2999. Blend the
        // closed panes once, afterwards, but before precipitation at 3042.
        Tags { "Queue"="Transparent+4" "RenderType"="Transparent" }
        Pass {
            ZTest LEqual ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SapporoStudy/Cycle.hlsl"
            sampler2D _Dome, _YodoFiber;
            float4 _SapporoWeather;
            struct Output { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float3 tint:COLOR; };
            Output vert(appdata_full i){
                Output o;
                o.pos=UnityObjectToClipPos(i.vertex);
                o.w=mul(unity_ObjectToWorld,i.vertex).xyz;
                o.n=UnityObjectToWorldNormal(i.normal);
                o.tint=i.color.rgb;
                return o;
            }
            float2 localAxes(float2 p){
                return float2(dot(p,float2(.98836151,-.15212339)),dot(p,float2(.15212339,.98836151)));
            }
            float3 gradedSky(float3 dir){
                float h=saturate(dir.y);
                float2 uv=float2(atan2(dir.x,dir.z)*.15915494+.9432,.5+asin(h)*.31830989);
                float3 rad=tex2Dlod(_Dome,float4(frac(uv.x),uv.y,0,2)).rgb;
                rad*=float3(.52,.59,.76);
                float3 sky=pow(saturate(rad*(2.51*rad+.03)/(rad*(2.43*rad+.59)+.14)),.4545);
                sky=lerp(sky,float3(.58,.64,.69),.76*_SapporoWeather.x);
                float3 land=lerp(float3(.18,.34,.26),float3(.48,.56,.54),smoothstep(-.28,.02,dir.y));
                float3 light=lerp(land,sky,smoothstep(-.015,.07,dir.y));
                light*=1.-(_SapporoTime.y+.48*_SapporoTime.x)*float3(.09,.28,.47);
                return lerp(light,float3(.09,.155,.21),_SapporoTime.z);
            }
            float4 frag(Output i):SV_Target{
                float3 n=normalize(i.n),eye=normalize(_WorldSpaceCameraPos-i.w);
                float3 ray=reflect(-eye,n);
                float cosI=saturate(dot(eye,n));
                float edge=pow(1.-cosI,4.);
                float2 plan=localAxes(i.w.xz);
                float2 localN=localAxes(n.xz);
                float height=i.w.y-.14;
                float base=height>=32.22?32.22:height>=26.76?26.76:height>=21.30?21.30:
                           height>=15.84?15.84:height>=9.60?9.60:height>=4.80?4.80:0.;
                float h=height-base;
                float along=abs(localN.y)>.69?plan.x:plan.y;
                float2 q=float2(along,h);
                float2 footprint=max(.0005,fwidth(q));
                float detail=1.-smoothstep(.02,.090,max(footprint.x,footprint.y));
                float facing=step(.72,abs(localN.y));
                float inside=facing*(plan.y<218.?step(.1,localN.y):step(.1,-localN.y));
                float3 env=gradedSky(ray);
                // Specular projection of ceiling and the parallel gallery
                // luminaire rows on the viewing lites, clipped at the eaves.
                float top=(base<9.59?4.8:base<15.8?6.24:5.46)-.57;
                float travel=(top-h)/max(.025,ray.y);
                float2 hit=plan+localAxes(ray.xz)*travel;
                float pool=min(abs(hit.y-207.4),abs(hit.y-225.5));
                float ends=abs(frac((hit.x+1.5)/10.7)-.5)*10.7;
                float fp=min(4.,max(fwidth(hit.x),fwidth(hit.y)));
                float strip=(1.-smoothstep(.11,.20+fp,pool))*(1.-smoothstep(1.82,2.2+fp,ends));
                strip*=inside*smoothstep(.035,.16,ray.y)*(1.-smoothstep(15.,36.,travel))/(1.+fp*3.);
                float3 metal=lerp(float3(.125,.254,.284),float3(.47,.617,.645),smoothstep(-.44,.4,ray.y));
                float3 reflection=lerp(env,metal,inside*.68);
                float4 grain=tex2D(_YodoFiber,q*float2(.16,.042));
                float wet=_SapporoWeather.y*(1.-inside)*(.55+.41*grain.g);
                float3 colour=lerp(i.tint*float3(.49,.67,.76),reflection,.34+.43*edge);
                colour*=1.-.34*_SapporoTime.z+.047*(grain.b-.5);
                colour+=strip*float3(.82,.744,.57);
                // Two ceramic frit rows, explicitly filtered beyond the point
                // where individual dots can be resolved. They mark real glass
                // only. The gaps between lites are unobstructed portals.
                float band=min(abs(h-1.055),abs(h-1.126));
                float u=abs(frac(along/.075)-.5)*.075;
                float dots=1.-smoothstep(.010,.016+min(.025,length(footprint)),length(float2(u,band)));
                float soft=.26*(1.-smoothstep(.006,.02+footprint.y,band))*min(1.,.018/footprint.y);
                float frit=lerp(soft,dots,detail)*(1.-smoothstep(.12,.36,abs(n.y)));
                colour=lerp(colour,float3(.84,.884,.87),frit*.83);
                float spec=pow(saturate(dot(ray,courseSun())),160.)*(1.-_SapporoTime.z)*(1.-_SapporoWeather.x);
                colour+=.39*spec+wet*.075;
                float alpha=.26+.39*edge+.067*wet+.3*strip+.43*frit+.18*spec;
                return float4(colour,saturate(alpha));
            }
            ENDCG
        }
    }
}
