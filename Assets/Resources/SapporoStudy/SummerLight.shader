Shader "Course/SapporoSummerLight"
{
    Properties { _Sky ("Sky",2D)="white"{} _RayLight ("Sun and sky",2D)="white"{} }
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
            sampler2D _CameraOpaqueTexture, _Sky, _RayLight;
            float4 _RayLight_TexelSize;
            float _SapporoNatural,_Trace,_MistScale;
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
                float2 uv=float2(atan2(dir.x,dir.z)*.15915494+.5+(_SapporoNatural>.5?0:_Time.y*.00028),
                    asin(max(.001,dir.y))*.63661977);
                return tex2Dlod(_Sky,float4(uv,0,0)).rgb;
            }
            float depthAt(float2 uv)
            {
                return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
            }
            float3 colorAt(float2 uv) {return tex2Dlod(_CameraOpaqueTexture,float4(uv,0,0)).rgb;}
            // Bilateral reconstruction keeps the half-resolution lighting off
            // foreground rails, leaf silhouettes and the skyline.
            float3 lighting(float2 uv, float distanceToEye)
            {
                if(_Trace<.5 || distanceToEye>210) return 1;
                float3 value=0;
                float weight=0;
                [unroll] for(int j=-1;j<=1;j++)
                [unroll] for(int i=-1;i<=1;i++)
                {
                    float4 q=tex2Dlod(_RayLight,float4(uv+float2(i,j)*_RayLight_TexelSize.xy,0,0));
                    float diff=abs(q.a-distanceToEye)/(.026+distanceToEye*.019);
                    float w=exp2(-diff*diff-.67*(i*i+j*j));
                    value+=w*q.xyz;
                    weight+=w;
                }
                return lerp(1,value/max(.001,weight),saturate(weight*4)*(1-smoothstep(155,208,distanceToEye)));
            }

            float3 natural(float3 base, float2 uv, float z, float range, float glare)
            {
                float3 visibility=lighting(uv,range);
                float3 col=pow(max(0,base),2.2);
                // Existing surfaces include baked direct light. Keep a diffuse
                // sky floor under eaves, and vary its tint with sky visibility.
                float sun=visibility.x;
                float bounce=visibility.y*.65+visibility.z*.35;
                float3 fill=lerp(float3(.36,.411,.476),float3(.58,.657,.742),bounce);
                float3 direct=float3(.50,.40,.289)*sun;
                float3 light=(fill+direct)*lerp(.61,1,bounce);
                if(_Trace<.5) light=float3(1.04,1.02,.99);
                col*=light;
                float lum=dot(col,float3(.2126,.7152,.0722));
                col=lerp(lum.xxx,col,.93);
                float3 glint=0;
                float ao=0;
                float scale=min(.75,.09+.004*z);
                [unroll] for(int k=0;k<8;k++)
                {
                    float2 r=float2(cos(k*2.39996),sin(k*2.39996))*float2(_ScreenParams.y/_ScreenParams.x,1);
                    float2 tap=uv+r*min(.015,scale/max(.15,z))*(.23+.098*k);
                    float delta=(z-depthAt(tap))/scale;
                    ao+=smoothstep(.055,.36,delta)*(1-smoothstep(.55,1.34,delta));
                    float3 c=colorAt(uv+r*(.0015+.00165*k));
                    glint+=max(0,c-.775)*.125;
                }
                col=col*(1-ao*.046)+glint*.184;
                col=col*1.19+float3(.002,.004,.008);
                float path=range*_MistScale;
                float haze=1-exp2(-lerp(.00079,.00252,smoothstep(74,340,path))*max(0,path-15));
                float3 fog=lerp(float3(.29,.453,.64),float3(.74,.789,.87),glare*.45+smoothstep(150,560,path)*.51);
                col=lerp(col,fog,haze);
                col+=float3(1,.81,.53)*glare*.037;
                float2 q=uv-.5;
                return pow(saturate(col*(1-.22*dot(q,q))),1/2.2);
            }
            float4 frag(Data i):SV_Target
            {
                float2 uv=i.screen.xy;
                float raw=SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv);
                float3 dir=normalize(i.ray);
                float3 base=colorAt(uv);
                // Only clear depth is sky. Reconstructed far depth loses
                // precision with the 0.05 to 5000 metre course clip planes.
                #if defined(UNITY_REVERSED_Z)
                    const float clearDepth=0;
                #else
                    const float clearDepth=1;
                #endif
                if(raw==clearDepth)
                    return float4(lerp(base,sky(dir),smoothstep(-.15,0,dir.y)),1);
                float z=LinearEyeDepth(raw);
                float distanceToEye=length(i.ray)*z;
                float3 light=normalize(float3(-.62,1,-.44));
                float glare=pow(saturate(dot(dir,light)),6);
                if(_SapporoNatural>.5) return float4(natural(base,uv,z,distanceToEye,glare),1);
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
                float path=distanceToEye*_MistScale;
                float mist=1-exp2(-.00355*max(0,path-19));
                float3 fog=lerp(float3(.449,.712,.964),float3(.94,.971,1),smoothstep(90,450,path)*.55+glare*.32);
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
