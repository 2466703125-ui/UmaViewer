Shader "Course/SapporoScreen"
{
    Properties { _MainTex ("Trackside image", 2D) = "black" {} }
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Output { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Output vert(float4 vertex : POSITION)
            {
                Output o;
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = float2((-75.11 - vertex.x) / 21.82, (vertex.y - 2.45) / 12.30);
                return o;
            }
            half4 frag(Output i) : SV_Target
            {
                half3 picture = tex2D(_MainTex, i.uv).rgb;
                float row = i.uv.y * 270;
                float mask = saturate(1 - fwidth(row) * 2);
                picture *= 1 - .16 * mask * step(.78, frac(row));
                return half4(picture * .95 + half3(.012,.023,.033), 1);
            }
            ENDCG
        }
    }
}
