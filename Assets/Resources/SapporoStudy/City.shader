Shader "Course/SapporoCity"
{
    Properties { _Shade("Static city shade",2D)="black"{} }
    SubShader
    {
        Tags { "Queue"="Geometry+14" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Cycle.hlsl"
            #include "Wind.hlsl"
            sampler2D _Shade;
            struct Data {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float2 kind:TEXCOORD1;float3 tint:COLOR;};
            Data vert(appdata_full v)
            {
                Data o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
                if(v.texcoord.x==5)
                {
                    o.w+=leafSway(o.w,0);
                    o.pos=mul(UNITY_MATRIX_VP,float4(o.w,1));
                }
                o.kind=v.texcoord.xy;
                o.tint=v.color.rgb;
                return o;
            }

            float blockNoise(float2 q)
            {
                float3 r=frac(q.xyx*float3(.1031,.1030,.0973));
                r+=dot(r,r.yzx+33.33);
                return frac((r.x+r.y)*r.z);
            }
            float streets(float2 p,float px,out float stripe,out float paving)
            {
                float2 q=p+float2(560,318);
                float2 span=float2(88,93);
                float2 d=abs(frac(q/span+.5)-.5)*span;
                float2 ring=abs(q-.5*span*float2(11,6))-.5*span*float2(11,6);
                // Don't let the grid run through the track or club buildings.
                if(max(ring.x,ring.y)<0) d=-ring;
                float2 width=lerp(3.1,5.8,step(abs(ring),7));
                float2 edge=d-width;
                float run=d.x<d.y?p.y:p.x;
                float nearRoad=min(edge.x,edge.y);
                float lane=1-smoothstep(.06,.17+px,min(d.x,d.y));
                float crossing=(1-smoothstep(1.33,1.68+px,abs(max(edge.x,edge.y)-3.4)))*
                    (1-smoothstep(.20,.26+px,abs(frac(run*.95)-.5)))*saturate(1-1.3*px);
                stripe=max(crossing,lane*step(.41,frac(run*.111))*step(5,max(edge.x,edge.y))/(1+px*2));
                paving=1-smoothstep(1.1,1.6+px,nearRoad);
                return 1-smoothstep(-.2,.16+px,nearRoad);
            }

            float4 frag(Data i):SV_Target
            {
                float3 weather=saturate(_SapporoWeather.xyz);
                weather.y=courseWetness();
                float2 p=i.w.xz;
                float2 origin=p+float2(42,80);
                float3 dpdx=ddx(i.w),dpdy=ddy(i.w);
                float footprint=max(length(dpdx),length(dpdy));
                float3 n=normalize(cross(dpdy,dpdx));
                if(dot(n,_WorldSpaceCameraPos-i.w)<0) n=-n;
                float kind=round(i.kind.x);
                float3 col=i.tint;
                if(kind==0)
                {
                    float stripe,paving;
                    float asphalt=streets(p,min(3,footprint),stripe,paving);
                    float2 grid=p+float2(560,318);
                    float2 verge=abs(grid-float2(484,279))-float2(484,279);
                    float lot=blockNoise(floor(grid/float2(88,93)));
                    float grain=sin(p.x*.014+p.y*.027)+.43*sin(p.x*.093-p.y*.042);
                    float3 meadow=float3(.404,.455,.318)*(1+.055*grain);
                    float3 lawn=lerp(float3(.328,.408,.29),float3(.574,.56,.514),lot);
                    lawn*=.911+.092*blockNoise(floor(p/18))+.029*grain;
                    lawn=lerp(meadow,lawn,smoothstep(-37,2,max(verge.x,verge.y)));
                    col=lerp(lawn,float3(.56,.533,.498),paving);
                    col=lerp(col,float3(.293,.318,.326)+stripe*.35,asphalt);
                    float shade=tex2Dlod(_Shade,float4(origin/2688+.5,0,0)).r;
                    float shadeAmount=smoothstep(.1,4,shade);
                    col*=1-weather.y*(.108+.105*asphalt);
                    float3 powder=float3(.761,.796,.816);
                    col=lerp(col,powder,weather.z*(.94-.48*asphalt));
                    float edge=smoothstep(1030,1400,length(origin)+38*grain);
                    col=lerp(col,lerp(meadow,powder,weather.z),edge);
                    // The static atlas was projected at noon. Soften it as
                    // the key light falls towards either horizon.
                    float daylight=smoothstep(.06,.76,courseSun().y)*(1-_SapporoTime.z);
                    col*=1-shadeAmount*(.42-.31*weather.x)*daylight;
                }
                else if(kind==6)
                {
                    col*=1-.18*weather.y;
                    col=lerp(col,float3(.761,.796,.816),.54*weather.z);
                }
                else
                {
                    if(kind==1 || kind==2)
                    {
                        // Filter individual windows to a continuous value once
                        // each floor spans only a couple of screen pixels.
                        float plane=abs(n.x)>.5?p.y:p.x;
                        float2 uv=float2(plane/(kind==1?3.06:2.18),i.kind.y/3.12);
                        float2 q=abs(frac(uv)-.5);
                        float2 panel=kind==1?float2(.266,.223):float2(.434,.312);
                        float2 glass=1-smoothstep(panel-.03,panel+.012,q);
                        float pane=glass.x*glass.y;
                        float clear=1-smoothstep(.32,2.3,footprint);
                        float tint=blockNoise(floor(uv));
                        float3 reflection=lerp(float3(.221,.279,.319),float3(.408,.512,.563),tint);
                        float3 windows=lerp(float3(.324,.387,.433),reflection,clear);
                        col=lerp(col,windows,lerp(4*panel.x*panel.y,pane,clear));
                    }
                    if(kind==5)
                    {
                        n=normalize(lerp(n,float3(0,1,0),.39));
                        float bush=blockNoise(floor(i.w.xz*2.77+i.w.y));
                        col*=1+(bush-.48)*.37*(1-smoothstep(.4,1.39,footprint));
                    }
                    col*=1-weather.y*.102;
                    float snow=(kind==5?.47:1)*saturate(n.y*1.37-.28);
                    col=lerp(col,float3(.81,.844,.864),snow*weather.z);
                    float sun=saturate(dot(n,courseSun()));
                    col*=lerp(float3(.659,.731,.804)+float3(.466,.377,.284)*sun,
                              float3(.798,.823,.846)+.082*sun,weather.x);
                }
                return float4(col,1);
            }
            ENDCG
        }
    }
}
