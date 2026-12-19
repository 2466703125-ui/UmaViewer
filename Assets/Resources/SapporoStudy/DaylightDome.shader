Shader "Course/DaylightDome"
{
    Properties { _MainTex ("Radiance",2D)="white"{} }
    SubShader
    {
        Pass
        {
            ZWrite Off Cull Off ZTest Always
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 frag(v2f_img v):SV_Target
            {
                // In the 4096x2048 Kloofendal panorama the sun is at (2437,479).
                // Align it to the course sun while keeping the horizon and zenith.
                float2 uv=float2(v.uv.x+.4432,.5+.5*pow(saturate(v.uv.y),1.18));
                float3 x=tex2Dlod(_MainTex,float4(uv,0,0)).rgb;
                // Separate sunlit clouds from skylight before grading the blues.
                float neutral=smoothstep(.45,.81,x.r/max(.001,x.b));
                float3 whiteBalance=lerp(float3(.287,.456,.92),float3(1.03,.91,.805),neutral);
                x*=lerp(float3(.536,.622,.773),whiteBalance,smoothstep(.008,.185,v.uv.y));
                // Shoulder roll-off for the viewer's gamma-space render target.
                float3 toned=x*(2.51*x+.03)/(x*(2.43*x+.59)+.14);
                return float4(pow(saturate(toned),1/2.2),1);
            }
            ENDCG
        }
    }
}
