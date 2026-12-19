Shader "Course/SapporoStudy"
{
    Properties {
        _Albedo ("Diffuse",2D)="white"{}
        _Bump ("GL normal",2D)="bump"{}
        _Rough ("Roughness",2D)="white"{}
        _Shade ("Local depth",2D)="black"{}
        _Paint ("Paint",Color)=(1,1,1,1)
        _Kind ("Surface",Float)=0
        _Sun ("Sun",Float)=1
        _Center ("Plot",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry+8" }
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _Center;
        float2 project(float3 w) {return (w.xz + w.y*float2(.62,.44)-_Center.xy)/40+.5;}
        ENDCG
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            sampler2D _Albedo,_Bump,_Rough,_Shade;
            float4 _Paint;
            float _Kind,_Sun;
            struct Data {float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; float4 col:COLOR;};
            Data vert(appdata_full v)
            {
                Data o;
                o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.n=UnityObjectToWorldNormal(v.normal);
                o.uv=v.texcoord.xy;
                o.col=v.color;
                return o;
            }
            float shade(float3 w)
            {
                float2 p=project(w);
                float occ=0;
                [unroll] for(int i=-1;i<=1;i++)
                [unroll] for(int j=-1;j<=1;j++)
                {
                    float h=tex2Dlod(_Shade,float4(p+float2(i,j)/2048,0,0)).r;
                    occ+=smoothstep(.026,.095,h-w.y);
                }
                return 1-occ/9;
            }
            float4 frag(Data i):SV_Target
            {
                float3 V=normalize(_WorldSpaceCameraPos-i.w);
                float3 L=normalize(float3(-.62,1,-.44));
                float3 N=normalize(i.n);
                if(dot(N,V)<0) N=-N;
                float3 color=_Paint.rgb;
                float rough=_Paint.a,opacity=1;
                // 1 wood, 2 bark, 3 lawn, 4 dirt, 5 leaves, 6 blades.
                if(_Kind>=1 && _Kind<=4)
                {
                    float2 uv=i.uv;
                    if(_Kind==1) uv=uv.yx;
                    float3 c=tex2D(_Albedo,uv).rgb;
                    float3 bump=tex2D(_Bump,uv).xyz*2-1;
                    rough=clamp(rough*tex2D(_Rough,uv).r,.24,1);
                    float3 x=ddx(i.w),y=ddy(i.w);
                    float2 a=ddx(uv),b=ddy(uv);
                    float parity=sign(a.x*b.y-a.y*b.x);
                    float3 t=normalize(x*b.y-y*a.y)*parity;
                    float3 s=normalize(y*a.x-x*b.x)*parity;
                    N=normalize(N+bump.x*t*.76+bump.y*s*.76);
                    if(_Kind==1) color*=.32+1.58*c.g;
                    if(_Kind==2) color*=c*1.22;
                    if(_Kind>2)
                    {
                        float2 edge=_Center.zw-abs(i.w.xz-_Center.xy);
                        opacity=smoothstep(0,3.6,min(edge.x,edge.y));
                        float macro=tex2D(_Albedo,uv*.29+.4).r-.43;
                        if(_Kind==3) color*=.18+2*c.g+macro*.91;
                        else
                        {
                            float lines=sin(i.w.z*78+sin(i.w.x*.6)*.95);
                            color*=max(.20,1+(c.g-.39)*3.1+macro*1.5+lines*.054*saturate(1-18*fwidth(i.w.z)));
                        }
                        color*=i.col.rgb;
                    }
                }
                if(_Kind>=5) color*=i.col.rgb;
                float sun=shade(i.w)*_Sun;
                float nl=saturate(dot(N,L));
                if(_Kind>=5) nl=.43+.57*abs(dot(N,L));
                float3 H=normalize(V+L);
                float nv=max(.03,dot(N,V)), nh=saturate(dot(N,H));
                float r2=pow(rough,4), d=nh*nh*(r2-1)+1;
                float k=(rough+1)*(rough+1)/8;
                float F=.04+.96*pow(1-saturate(dot(V,H)),5);
                float spec=F*r2/(4*d*d*(nv*(1-k)+k)*(nl*(1-k)+k));
                float3 sky=float3(.21,.239,.29)*(.8+.2*N.y);
                float3 rgb=color*color*(sky+float3(1.09,1.01,.87)*nl*sun)+min(.65,spec)*nl*sun*.43;
                return float4(sqrt(saturate(rgb)),opacity);
            }
            ENDCG
        }
        // Fixed sun. Cache the highest occluder on each ray only once per plot.
        Pass
        {
            Tags { "LightMode"="StudyDepth" }
            ZTest Always ZWrite Off Blend One One BlendOp Max
            CGPROGRAM
            #pragma vertex depthVert
            #pragma fragment depthFrag
            struct ShadowVertex { float4 pos:SV_POSITION; float h:TEXCOORD0; };
            ShadowVertex depthVert(float4 vertex:POSITION)
            {
                ShadowVertex o;
                float3 w=mul(unity_ObjectToWorld,vertex).xyz;
                o.pos=float4(project(w)*2-1,.5,1);
                #if UNITY_UV_STARTS_AT_TOP
                    o.pos.y=-o.pos.y;
                #endif
                o.h=w.y;
                return o;
            }
            float depthFrag(ShadowVertex i):SV_Target { return i.h; }
            ENDCG
        }
    }
}
