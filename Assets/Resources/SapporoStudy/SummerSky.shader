Shader "Course/SapporoSummerSky"
{
    Properties { _Noise ("Noise", 3D) = "white" {} }
    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../../ThirdParty/Sapporo/CloudLighting.hlsl"
            #include "../../ThirdParty/Sapporo/SimplexNoise3D.hlsl"
            sampler3D _Noise;
            // Raymarch the daylight canopy once into a cylindrical panorama.
            // The fine erosion uses a separate octave so edges stay soft at 2K.
            float noise(float3 p) { return tex3Dlod(_Noise,float4(p/64,0)).r; }
            float billow(float3 p)
            {
                float d=noise(p)*.58+noise(p*2.11)*.26+noise(p*4.17)*.16;
                return d;
            }
            float cloud(float3 p)
            {
                float a=billow(p*.83);
                float detail=billow(p*6.53)+.24*billow(p*15);
                float low=smoothstep(.95,1.22,p.y);
                float shape=.604+.225*(p.y-1.34)-.11*low;
                return saturate(DensityRemap(a-.235*(detail-.54),shape,shape+.115,0,1))*low;
            }
            float4 frag(v2f_img i):SV_Target
            {
                float a=(i.uv.x-.5)*6.2831853, h=i.uv.y*1.570796;
                float3 v=float3(sin(a)*cos(h),sin(h),cos(a)*cos(h));
                float3 l=normalize(float3(-.62,1,-.44));
                float z=max(.015,v.y);
                float mu=saturate(dot(v,l));
                float3 blue=lerp(float3(.91,.962,1),float3(.235,.715,.996),1-exp(-6.8*z));
                blue=lerp(blue,float3(.115,.315,.807),smoothstep(.03,.87,z));
                blue+=pow(mu,10)*float3(.29,.20,.07);
                float2 wisps=v.xz/(z+.033);
                float3 drift=float3(wisps.x*1.42,4.12,wisps.y*4.34);
                float cirrus=.5+.24*SimplexNoise(drift)+.18*SimplexNoise(drift*2.8)+.1*SimplexNoise(drift*7);
                blue=lerp(blue,float3(.91,.982,1),smoothstep(.47,.97,cirrus)*.126);
                float density=0;
                float3 color=0;
                float ds=min(.095,1.78/(40*z));
                float t=.961/z;
                [loop] for(int step=0;step<42;step++)
                {
                    float3 p=v*t+float3(2.21,0,1.36);
                    float c=cloud(p);
                    if(c>.01)
                    {
                        float sh=.41*cloud(p+l*.12)+.34*cloud(p+l*.36)+.25*cloud(p+l*.72);
                        float light=1-smoothstep(.06,.81,sh);
                        float3 col=lerp(float3(.425,.617,.913),float3(.945,.985,1),.7*light+.28*smoothstep(1,1.86,p.y));
                        col=lerp(col,float3(1,.991,.925),smoothstep(.72,1,light));
                        col*=PowderEffect(c,dot(v,l),.16);
                        col+=float3(1,.79,.57)*.135*pow(mu,7)*light;
                        float weight=(1-density)*(1-exp(-ds*c*14));
                        color+=weight*col;
                        density+=weight;
                        if(density>.995) break;
                    }
                    t+=ds;
                }
                float3 sky=lerp(blue,color+(1-density)*blue,smoothstep(.012,.16,z));
                sky+=float3(.9,.718,.45)*(.48*pow(mu,125)+smoothstep(.99986,.99997,mu));
                return float4(sky,1);
            }
            ENDCG
        }
    }
}
