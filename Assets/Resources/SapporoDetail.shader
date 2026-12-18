Shader "Course/SapporoDetail"
{
    Properties {
        _Weather ("Weather", Color) = (1,1,1,1)
        _Haze ("Haze", Color) = (1,1,1,1)
        _Depth ("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            ZWrite [_Depth]
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Weather, _Haze;
            float _Depth;
            struct Vertex { float4 pos : POSITION; half4 color : COLOR; };
            struct Output { float4 pos : SV_POSITION; half4 color : COLOR; float4 surface : TEXCOORD0; };
            Output vert(Vertex v)
            {
                Output o;
                float depth = -UnityObjectToViewPos(v.pos).z;
                // Retreat the tips of subpixel grass blades into the lawn.
                if (_Depth > .5 && abs(v.color.a - 250.0/255) < .001)
                {
                    v.pos.y = lerp(v.pos.y,-.012,smoothstep(9,30,depth));
                    v.color.a = 1;
                }
                o.pos = UnityObjectToClipPos(v.pos);
                o.color = v.color;
                o.surface = float4(v.pos.xyz, depth);
                o.color.rgb = lerp(v.color.rgb * _Weather.rgb, _Haze.rgb, saturate((depth-80) / 1200) * 0.27);
                return o;
            }
            float grain(float3 p)
            {
                p = frac(floor(p) * .1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z) - .5;
            }
            // World-anchored, overlapping angled leaf marks.
            float leaves(float2 uv)
            {
                float2 cell = floor(uv);
                float v = grain(float3(cell,1.37));
                float2 q = frac(uv) - .5;
                q.y += v * q.x * 1.35;
                float d = dot(q*q,float2(3.6,10.5));
                return (1-smoothstep(.62,1,d)) * (v+.08+q.y*.4);
            }
            half4 frag(Output i) : SV_Target
            {
                half4 color = i.color;
                if (_Depth > .5 && color.a < .998)
                {
                    float3 p = i.surface.xyz;
                    // Project along the dominant face axis so side views of
                    // the hedge never stretch the leaf pattern into stripes.
                    float3 n = abs(cross(ddx(p), ddy(p)));
                    float2 plane = n.y > max(n.x,n.z) ? p.xz : (n.x > n.z ? p.zy : p.xy);
                    float2 uv = float2(.87*plane.x+.49*plane.y,.87*plane.y-.49*plane.x);
                    float marks = .50*leaves(uv*8) + .46*leaves(float2(uv.y,-uv.x)*13.5+.31)
                        + .23*leaves(uv*23);
                    float shade = .27*leaves(uv*3.7) + .13*grain(p*4.6);
                    color.rgb *= 1 + shade * saturate(1-i.surface.w/170)
                        + marks * saturate(1-i.surface.w/55);
                    color.a = 1;
                }
                return color;
            }
            ENDCG
        }
    }
}
