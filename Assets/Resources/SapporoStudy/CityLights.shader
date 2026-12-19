Shader "Course/SapporoCityLights"
{
    SubShader
    {
        // Composite after SummerLight, using the opaque district's depth.
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ColorMask RGB
            ZWrite Off ZTest LEqual Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Cycle.hlsl"
            float4 _SapporoWeather;
            struct Data
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float kind:TEXCOORD1;
                float3 radiance:COLOR;
            };
            Data vert(appdata_full v)
            {
                Data o=(Data)0;
                float electric=_SapporoTime.w*_SapporoSun.w;
                if(electric<=0)
                {
                    o.pos=float4(2,2,0,1);
                    return o;
                }
                float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
                float3 toCamera=_WorldSpaceCameraPos-p;
                float range=length(toCamera);
                float haze=.00145+dot(_SapporoWeather.xyz,float3(.00052,.00185,.00255));
                float visibility=exp2(-haze*range)*(1-smoothstep(930,1580,range));
                // Upward quads project a light pool, downward normals mark
                // camera-facing lamps. Vertical panes keep their facade normal.
                o.kind=v.normal.y;
                o.uv=v.texcoord.xy;
                if(o.kind<-.5)
                {
                    float size=clamp(range*.0048,1.05,3);
                    p+=.19*normalize(toCamera)+size*(o.uv.x*UNITY_MATRIX_V[0].xyz+o.uv.y*UNITY_MATRIX_V[1].xyz);
                }
                else if(o.kind<.5)
                {
                    // Each room switches at its own point in the evening.
                    electric*=smoothstep(v.color.a*.63,v.color.a*.63+.31,electric);
                    electric*=smoothstep(0,.18,dot(v.normal,toCamera)/max(.01,range));
                }
                o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
                o.radiance=v.color.rgb*(visibility*electric);
                return o;
            }
            float4 frag(Data i):SV_Target
            {
                float2 q=abs(i.uv);
                float radius=dot(q,q);
                float amount;
                if(i.kind<-.5)
                    amount=1.19*exp2(-46*radius)+.27*exp2(-5*radius);
                else if(i.kind>.5)
                    amount=.19*pow(saturate(1-radius),3)*(1+.37*_SapporoWeather.y);
                else
                {
                    float frame=1-smoothstep(.82,1,max(q.x,q.y));
                    amount=frame*(.70-.14*i.uv.y-.19*(1-smoothstep(.02,.07,q.x)));
                }
                return float4(i.radiance*amount,0);
            }
            ENDCG
        }
    }
}
