Shader "Course/SapporoPrecipitation"
{
    SubShader
    {
        Tags { "Queue"="Transparent+42" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _SapporoWeather;
            #include "Cycle.hlsl"
            struct Data {float4 pos:SV_POSITION; float2 corner:TEXCOORD0; float3 kind:TEXCOORD1;};
            Data vert(float4 p:POSITION,float2 uv:TEXCOORD0,float4 c:COLOR)
            {
                Data o;
                float seconds=_SapporoWeather.w;
                float rain=_SapporoWeather.y;
                float snow=_SapporoWeather.z;
                float k=snow/max(.001,rain+snow);
                float3 wind=lerp(float3(2.62,-14-5*c.x,.87),float3(.66,-.91-.85*c.x,.33),k);
                float3 offset=wind*seconds;
                float theta=c.y*32+seconds*(.91+.43*p.z);
                offset.xz+=k*float2(sin(theta),cos(theta*.65))*.64;
                float3 eye=_WorldSpaceCameraPos;
                float3 delta=(frac(p.xyz+(offset-eye)/32)-.5)*32;
                float3 world=eye+delta;
                float distance=length(delta);
                float fade=smoothstep(1.2,3.4,distance)*(1-smoothstep(10,16,distance));
                // Keep the concourse and the covered upper seats dry.
                if(all(world.xz>float2(-49.32,144.65)) && all(world.xz<float2(108.1,194.5)) && world.y<28.65) fade=0;
                if(all(abs(world.xz-float2(-34.45,35))<float2(12.3,3.62)) && world.y<2.82) fade=0;
                float3 pos=mul(UNITY_MATRIX_V,float4(world,1)).xyz;
                float2 fall=mul((float3x3)UNITY_MATRIX_V,wind).xy;
                float2 along=fall*rsqrt(max(.00001,dot(fall,fall)));
                float width=max(.0032,distance*.00063);
                float2 streak=along*(uv.y*(.077+.061*c.y))+float2(-along.y,along.x)*uv.x*width;
                float radius=(.009+.020*c.y)*(.92+.08*sin(theta*3));
                pos.xy+=lerp(streak,uv*radius,k);
                o.pos=mul(UNITY_MATRIX_P,float4(pos,1));
                o.corner=uv;
                o.kind=float3(k,fade*saturate(rain+snow),c.x);
                return o;
            }
            float4 frag(Data i):SV_Target
            {
                float k=i.kind.x;
                float streak=(1-abs(i.corner.x))*(1-i.corner.y*i.corner.y);
                float flake=1-smoothstep(.13,1,dot(i.corner,i.corner));
                float alpha=i.kind.y*lerp(.31*streak,.89*flake,k)*(.65+.35*i.kind.z);
                float3 drops=lerp(float3(.716,.826,.92),float3(.968,.986,1),k);
                drops*=1-_SapporoTime.z*float3(.486,.418,.294)-_SapporoTime.y*float3(.04,.19,.28);
                return float4(drops,alpha);
            }
            ENDCG
        }
    }
}
