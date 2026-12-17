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
                o.pos = UnityObjectToClipPos(v.pos);
                float depth = -UnityObjectToViewPos(v.pos).z;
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
            half4 frag(Output i) : SV_Target
            {
                half4 color = i.color;
                if (_Depth > .5 && color.a < .998)
                {
                    float3 p = i.surface.xyz;
                    float leaves = .38*grain(p*10) + .23*grain(p*23) + .27*grain(p*4.5);
                    color.rgb *= 1 + leaves * saturate(1 - i.surface.w/185);
                    color.a = 1;
                }
                return color;
            }
            ENDCG
        }
    }
}
