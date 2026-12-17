Shader "Hidden/CoursePick"
{
    SubShader
    {
        Pass
        {
            Cull Off ZWrite On ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float4x4 _CourseVP;
            sampler2D _CourseMask;
            float _CourseCutoff;
            struct Output { float4 clipPosition : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; };
            Output vert(appdata_base v)
            {
                Output o;
                float4 world = mul(unity_ObjectToWorld, v.vertex);
                o.clipPosition = mul(_CourseVP, world);
                o.world = world.xyz;
                o.uv = v.texcoord.xy;
                return o;
            }
            float4 frag(Output i) : SV_Target
            {
                if (_CourseCutoff > 0) clip(tex2D(_CourseMask, i.uv).a - _CourseCutoff);
                return float4(i.world, 1);
            }
            ENDCG
        }
    }
}
