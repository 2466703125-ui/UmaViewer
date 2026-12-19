Shader "Course/SapporoHighlands"
{
    SubShader
    {
        Tags {"Queue"="Geometry+20"}
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Cycle.hlsl"
            #include "../../ThirdParty/Sapporo/SimplexNoise2D.hlsl"
            float4 _SapporoWeather;
            struct Data {float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;};
            Data vert(float4 p:POSITION,float3 n:NORMAL)
            {
                Data i;
                i.pos=UnityObjectToClipPos(p);
                i.p=p.xyz;
                i.n=n;
                return i;
            }
            float4 frag(Data i):SV_Target
            {
                float3 n=normalize(i.n);
                float2 xy=i.p.xz+float2(42,80);
                float h=i.p.y;
                float r=length(xy);
                float cover=_SapporoWeather.x;
                float snow=_SapporoWeather.z;
                float2 p=xy*.005;
                float groves=.42*SimplexNoise(p)+.24*SimplexNoise(p*4.5)+.15*SimplexNoise(p*15.1);
                float treeline=smoothstep(340,510,h+groves*74);
                float steep=1-smoothstep(.46,.92,n.y);
                float3 grove=lerp(float3(.107,.205,.194),float3(.30,.402,.237),saturate(.41+groves));
                float rock=saturate(treeline*.42+steep*.81+.24*groves);
                float3 highland=lerp(grove,float3(.353,.357,.355),rock);
                float3 ground=lerp(float3(.404,.455,.317)+groves*.11,highland,
                    smoothstep(1190,1710,r+groves*124));
                float cap=smoothstep(.48,.93,n.y+groves*.11);
                float powder=lerp(.36+.53*cap,.65+.35*cap,treeline);
                ground=lerp(ground,float3(.75,.8,.84)+groves*.09,snow*powder);
                float light=saturate(dot(n,courseSun()));
                ground*=lerp(.56+light*.62,1,cover*.72);
                ground.b+=.07*(1-light);
                // Cloud strips over the uplands separate the three distant ridges.
                float banks=smoothstep(1580,2240,r)*(1-smoothstep(55,239,h+groves*81));
                ground=lerp(ground,float3(.63,.734,.821),banks*(.30+cover*.21));
                return float4(saturate(ground),1);
            }
            ENDCG
        }
    }
}
