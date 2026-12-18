Shader "Course/SapporoLawn"
{
    SubShader
    {
        Tags { "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend DstColor SrcColor
            ColorMask RGB
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct Output { float4 pos : SV_POSITION; float2 p : TEXCOORD0; half grass : TEXCOORD1; };
            Output vert(float4 p : POSITION, half4 tag : COLOR)
            {
                Output o;
                o.pos = UnityObjectToClipPos(p);
                o.p = p.xz;
                o.grass = tag.r;
                return o;
            }
            float hash(float2 p)
            {
                float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
                q += dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z)-.5;
            }
            float field(float2 p)
            {
                float2 a=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),f.x),
                    lerp(hash(a+float2(0,1)),hash(a+1),f.x),f.y);
            }
            half4 frag(Output i) : SV_Target
            {
                // Modulate the rendered turf, retaining its baked shadow and weather.
                float2 p=i.p;
                float2 border=min(p+float2(172,90),float2(16,36)-p);
                float fade=smoothstep(0,14,min(border.x,border.y));
                float2 footprint=fwidth(p);
                float px=length(footprint);
                if(i.grass<.5)
                {
                    // Basket-weave blocks. Fade the narrow joints before they alias.
                    float2 cell=p*2.4;
                    float2 block=floor(cell);
                    float2 local=frac(cell);
                    if(frac(dot(block,float2(.5,.5)))>.1) local=local.yx;
                    float value=hash(block+float2(0,step(.5,local.y)*.41));
                    local.y=frac(2*local.y);
                    float2 rim=min(local,1-local)*float2(1,.5);
                    float d=min(rim.x,rim.y);
                    float joint=1-smoothstep(.005,.025+min(.032,px),d);
                    float bevel=1-smoothstep(.026,.05,d);
                    float relief=(.095*bevel-.40*joint)*saturate(1-12*px);
                    float3 tone=value*float3(.28,.30,.34)*saturate(1-3*px);
                    return half4(.5*(1+fade*(relief+tone)),1);
                }
                float2 q=float2(p.x*.946+p.y*.324,p.y*.946-p.x*.324);
                float drift=field(q*.19);
                float cut=clamp(sin(.73*q.y+.14*drift)*4,-1,1);
                float grain=field(q*float2(10,30))*saturate(1-7*px)
                          + field(q*float2(6,2.5))*.52*saturate(1-3*px);
                float light=.049*cut + .108*drift + .38*grain;
                return half4(.5*(1+fade*(float3(-.039,.022,.087)+light)),1);
            }
            ENDCG
        }
    }
}
