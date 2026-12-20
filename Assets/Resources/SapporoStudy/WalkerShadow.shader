Shader "Course/SapporoWalkerShadow"
{
    SubShader
    {
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Cycle.hlsl"
            #include "WalkerProjection.hlsl"
            float4 vert(float4 vertex:POSITION):SV_POSITION
            {
                float2 p=walkerUV(mul(unity_ObjectToWorld,vertex).xyz)*2-1;
                #if UNITY_UV_STARTS_AT_TOP
                    p.y=-p.y;
                #endif
                return float4(p,.5,1);
            }
            float4 frag():SV_Target {return 1;}
            ENDCG
        }
    }
}
