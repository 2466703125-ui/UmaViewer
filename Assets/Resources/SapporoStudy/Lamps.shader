Shader "Course/SapporoLamps"
{
    SubShader
    {
        // After the daylight composite, before precipitation. Screen blending
        // preserves highlights without erasing the glass or metallic backing.
        Tags { "Queue"="Transparent+30" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend OneMinusDstColor One
            ColorMask RGB
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _SapporoTime,_SapporoWeather;
            struct Data { float4 clip:SV_POSITION; float3 lens:TEXCOORD0; float3 light:COLOR; };
            Data vert(appdata_full v)
            {
                Data o;
                float on=saturate(_SapporoTime.w);
                float type=floor(v.texcoord.x*.5);
                float2 uv=float2(v.texcoord.x-type*2,v.texcoord.y)*2-1;
                o.lens=float3(uv,type);
                o.light=0;
                o.clip=float4(0,0,-1,1);
                if(on<.0001) return o;
                float3 eye=UnityObjectToViewPos(v.vertex.xyz);
                float z=max(.001,-eye.z);
                float weather=_SapporoWeather.y+.75*_SapporoWeather.z;
                float amplitude=on*exp2(-length(eye)*(.00055+.00065*weather));
                if(type==2)
                {
                    // Test the source, not just each halo fragment. An obscured
                    // light must not project a ring around the edge of the roof.
                    float4 centre=ComputeScreenPos(mul(UNITY_MATRIX_P,float4(eye,1)));
                    float2 st=centre.xy/z;
                    float depth=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_LOD(_CameraDepthTexture,float4(st,0,0)));
                    float tolerance=.023+z*.00035;
                    amplitude*=1-smoothstep(tolerance,tolerance*2,z-depth);
                    amplitude*=smoothstep(.27,1.65,z)*(1+.13*weather);
                    float radius=v.normal.x*(1+.19*weather);
                    // Keep the core perceptible from the aerial camera, with
                    // a finite size for both very close and very distant views.
                    float span=min(radius,z*.16)+min(3.9,z*.0049)*min(1,radius);
                    eye.xy+=uv*span;
                }
                else
                {
                    float3 n=mul((float3x3)UNITY_MATRIX_IT_MV,v.normal);
                    amplitude*=step(0,dot(n,-eye));
                }
                o.clip=mul(UNITY_MATRIX_P,float4(eye,1));
                o.light=v.color.rgb*amplitude;
                return o;
            }
            float4 frag(Data i):SV_Target
            {
                float2 uv=i.lens.xy;
                float strength=1;
                if(i.lens.z>1.5)
                {
                    float r2=dot(uv,uv);
                    float falloff=saturate(1-r2);
                    strength=falloff*falloff*(.52*exp2(-66*r2)+.34*exp2(-8*r2)+.14);
                }
                else if(i.lens.z>.5)
                {
                    // A recessed surround and reflected ceiling strip. Fade
                    // the slat detail before it can alias on distant panes.
                    float2 edge=1-abs(uv);
                    float rim=smoothstep(0,.12,min(edge.x,edge.y));
                    float slat=cos(uv.y*43)*saturate(1-17*fwidth(uv.y));
                    float ceiling=exp2(-125*(uv.y-.69)*(uv.y-.69));
                    strength=lerp(.54,1,rim)*(.69+.17*uv.y+.045*slat+.29*ceiling);
                }
                return float4(saturate(i.light*strength),1);
            }
            ENDCG
        }
    }
}
