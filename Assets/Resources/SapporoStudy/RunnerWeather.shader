Shader "Hidden/Sapporo/RunnerWeather"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Name "Grounded weather"
            // Only pixels which actually wrote the character's camera depth:
            // holes in cutout cards and foreground occluders stay untouched.
            ZTest Equal ZWrite Off Cull Back ColorMask RGB
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _RunnerPrecipitation, _RunnerHeight;
            struct A {float4 pos:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;};
            struct V {float4 pos:SV_POSITION;float3 ws:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;};
            V vert(A v){V o;o.ws=TransformObjectToWorld(v.pos.xyz);o.pos=TransformWorldToHClip(o.ws);
              o.n=TransformObjectToWorldNormal(v.n);o.uv=v.uv;return o;}
            float hash21(float2 p){p=frac(p*float2(.1031,.0973));p+=dot(p,p.yx+33.33);return frac((p.x+p.y)*p.x);}
            float noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);
              return lerp(lerp(hash21(i),hash21(i+float2(1,0)),f.x),lerp(hash21(i+float2(0,1)),hash21(i+1),f.x),f.y);}
            half4 frag(V i):SV_Target
            {
              float3 n=normalize(i.n),v=SafeNormalize(GetCameraPositionWS()-i.ws);
              float h=saturate((i.ws.y-_RunnerHeight.x)*_RunnerHeight.y);
              // All grain is in the original garment UVs, not camera/world space.
              float2 uv=i.uv*float2(1.11,1.37)+float2(.271,.433);
              float patch=noise(uv*18), fine=noise(uv*64);
              float wet=_RunnerPrecipitation.x, muddy=_RunnerPrecipitation.y, frost=_RunnerPrecipitation.z;
              float film=wet*(.15+.19*patch);
              float fres=pow(1-saturate(dot(n,v)),3);
              float3 key=normalize(float3(-.42,.80,-.43));
              float glint=pow(saturate(dot(n,normalize(key+v))),22)*(.3+.7*fine);
              float3 rgb=film*float3(.013,.025,.038)+wet*(.085*fres+.16*glint)*float3(.65,.84,1);
              float alpha=film;
              float mHeight=(1-smoothstep(.09,.62+.12*patch,h));
              float spatter=smoothstep(.47,.72,.61*patch+.39*fine);
              float muck=muddy*mHeight*(.22+.77*spatter);
              float3 earth=lerp(float3(.075,.042,.022),float3(.24,.145,.085),fine);
              rgb=lerp(rgb,earth,muck);alpha=alpha*(1-muck)+muck;
              float facing=smoothstep(.02,.79,n.y);
              float grains=noise(uv*147+7.5);
              float crystals=smoothstep(.37,.76,.32*patch+.38*fine+.30*grains);
              float snow=frost*(.065+.86*facing)*crystals*.83;
              rgb=lerp(rgb,float3(.73,.82,.9),snow);alpha=alpha*(1-snow)+snow;
              return half4(rgb,alpha);
            }
            ENDHLSL
        }
    }
}
