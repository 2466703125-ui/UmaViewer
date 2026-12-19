Shader "Hidden/Sapporo/Visibility"
{
    SubShader
    {
        Pass
        {
            Name "SapporoVisibility"
            Tags { "LightMode" = "SapporoVisibility" }
            HLSLPROGRAM
            #pragma raytracing SapporoVisibility
            struct Visibility { float distance; };
            struct Attributes { float2 barycentrics; };
            [shader("closesthit")]
            void HitSurface(inout Visibility payload, Attributes attr)
            {
                payload.distance=RayTCurrent();
            }
            ENDHLSL
        }
    }
}
