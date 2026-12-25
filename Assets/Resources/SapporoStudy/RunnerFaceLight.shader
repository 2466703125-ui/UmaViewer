Shader "Hidden/Sapporo/RunnerFaceLight"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Face ambient"
            // Multiply the existing rendered skin; do not change colour hue or
            // alpha, introduce a reflection, erase other features or write depth.
            // Exact depth guards occlusion by foreground geometry and cutouts.
            ZTest Equal ZWrite Off Cull Back ColorMask RGB
            Blend Zero SrcColor
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _FaceWeatherGain;
            float4 vert(float4 p:POSITION):SV_POSITION {return TransformObjectToHClip(p.xyz);}
            half4 frag():SV_Target {return half4(_FaceWeatherGain,_FaceWeatherGain,_FaceWeatherGain,1);}
            ENDHLSL
        }
    }
}
