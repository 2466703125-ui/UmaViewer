Shader "Course/SapporoSummerTrim"
{
    Properties { _Sky("Sky",2D)="white"{} _Style ("Style",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Geometry+10" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "../../ThirdParty/Sapporo/SimplexNoise2D.hlsl"
            sampler2D _Sky;
            float _Style;
            struct Data {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;float3 n:TEXCOORD2;float3 tint:COLOR;};
            Data vert(appdata_full v)
            {
                Data o;
                o.uv=v.texcoord.xy;
                float3 p=v.vertex.xyz;
                o.n=v.normal;
                if(_Style==1)
                {
                    float s=p.x*3.4-_Time.y*4.6+p.y;
                    p.z+=o.uv.x*(sin(s)*.18+sin(1.48*s)*.054);
                    p.y+=o.uv.x*(.068*sin(s*.97)-.22);
                }
                if(_Style==2)
                {
                    float a=SimplexNoise(p.xz*.34-_Time.y*float2(.51,.18));
                    p.xz+=float2(.092,.044)*(a+.18*sin(dot(p,float3(3,7,4))+_Time.y*3))*saturate(.15*p.y);
                }
                o.world=p;
                o.pos=UnityObjectToClipPos(float4(p,1));
                o.tint=v.color.rgb;
                return o;
            }
            float4 frag(Data i):SV_Target
            {
                float3 l=normalize(float3(-.62,1,-.44));
                float3 v=normalize(_WorldSpaceCameraPos-i.world);
                float3 n=normalize(i.n);
                if(dot(v,n)<0)n=-n;
                float3 col=i.tint;
                if(_Style==0)
                {
                    float3 ray=reflect(-v,n);
                    float2 uv=float2(atan2(ray.x,ray.z)*.15915494+.5+_Time.y*.00028,asin(saturate(ray.y))*.63662);
                    float3 clouds=tex2Dlod(_Sky,float4(uv,0,0)).rgb;
                    float3 mirror=lerp(float3(.102,.245,.264),clouds*float3(.7,.94,1),smoothstep(-.045,.06,ray.y));
                    float fresnel=1-saturate(dot(n,v));
                    col=lerp(i.tint,mirror,.39+.49*fresnel);
                    col+=.073*smoothstep(.64,.71,frac(i.world.x*.074-i.world.y*.121));
                }
                if(_Style==1)
                {
                    float2 uv=i.uv;
                    float a=abs(uv.y-.5);
                    float t=abs(uv.x-.54+uv.y*.185);
                    float shape=min(abs(t-.089),abs(t-.185));
                    float pattern=max(1-smoothstep(.015,.022,shape),smoothstep(.442,.462,a));
                    col=lerp(i.tint,float3(1,.975,.83),pattern);
                    col*=.86+.18*sin(i.world.x*3.4-_Time.y*4.6+i.world.y);
                }
                if(_Style==2)
                {
                    float f=dot(n,l);
                    float height=smoothstep(2,10,i.world.y);
                    float lit=.26+.25*height+.49*smoothstep(-.49,.62,f);
                    col*=lerp(float3(.31,.64,.85),float3(1.3,1.14,.71),lit);
                    col+=float3(.183,.24,.038)*height*saturate(dot(l,-v));
                }
                return float4(col,1);
            }
            ENDCG
        }
    }
}
