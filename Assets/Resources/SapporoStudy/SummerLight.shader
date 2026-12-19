Shader "Course/SapporoSummerLight"
{
    Properties { _Sky ("Sky",2D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Transparent+20" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _CameraOpaqueTexture, _Sky;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float3 _Right,_Up,_Forward;
            struct Data {float4 pos:SV_POSITION; float4 screen:TEXCOORD0; float3 ray:TEXCOORD1;};
            Data vert(float4 p:POSITION)
            {
                Data o;
                o.pos=float4(p.xy,0,1);
                o.screen=ComputeScreenPos(o.pos);
                o.ray=_Forward+p.x*_Right+p.y*_ProjectionParams.x*_Up;
                return o;
            }
            float3 sky(float3 dir)
            {
                float2 uv=float2(atan2(dir.x,dir.z)*.15915494+.5+_Time.y*.00028,
                    asin(max(.001,dir.y))*.63661977);
                return tex2Dlod(_Sky,float4(uv,0,0)).rgb;
            }
            float depthAt(float2 uv)
            {
                return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
            }
            float3 colorAt(float2 uv) {return tex2Dlod(_CameraOpaqueTexture,float4(uv,0,0)).rgb;}
            float4 frag(Data i):SV_Target
            {
                float2 uv=i.screen.xy;
                float z=depthAt(uv);
                float3 dir=normalize(i.ray);
                float3 base=colorAt(uv);
                float distanceToEye=length(i.ray)*z;
                if(distanceToEye>1550) return float4(sky(dir),1);
                float3 world=_WorldSpaceCameraPos+i.ray*z;
                float3 light=normalize(float3(-.62,1,-.44));
                float glare=pow(saturate(dot(dir,light)),6);
                float lum=dot(base,float3(.26,.63,.11));
                float3 col=base;
                // Blue fill under eaves and warmer sunlit edges.
                float shade=1-smoothstep(.14,.65,lum);
                col=lerp(lum.xxx,col,1.075);
                col=col*lerp(float3(1.095,1.035,1.007),float3(.77,.99,1.22),shade);
                col+=float3(.031,.054,.098)*shade;
                float3 glow=0;
                float occ=0;
                float scatter=min(1.2,.24+z*.012);
                float2 aspect=float2(_ScreenParams.y/_ScreenParams.x,1);
                [unroll] for(int k=0;k<8;k++)
                {
                    float2 delta=float2(cos(k*2.39996),sin(k*2.39996))*aspect;
                    float2 tap=uv+delta*min(.025,scatter/max(.4,z))*(.14+k*.10);
                    float diff=z-depthAt(tap);
                    occ+=smoothstep(.028,.16,diff/scatter)*(1-smoothstep(.23,1.7,diff/scatter));
                    float3 c=colorAt(uv+delta*(.0016+.00165*k));
                    glow+=max(0,c-.735)*.125;
                }
                col*=1-occ*.052;
                col+=glow*.305;
                float mist=1-exp2(-.00355*max(0,distanceToEye-19));
                float3 fog=lerp(float3(.449,.712,.964),float3(.94,.971,1),smoothstep(90,450,distanceToEye)*.55+glare*.32);
                col=lerp(col,fog,mist*.84);
                col+=float3(1,.785,.436)*glare*.11;
                float2 q=uv-.5;
                col*=1-.145*dot(q,q);
                return float4(saturate(col),1);
            }
            ENDCG
        }
    }
}
