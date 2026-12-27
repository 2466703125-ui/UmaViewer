Shader "Course/ChukyoHedgeSprays"
{
    SubShader {
        Tags { "Queue"="Geometry+5" "RenderType"="Opaque" }
        Pass {
            Cull Off ZWrite On
            CGPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma geometry geom
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SapporoStudy/Cycle.hlsl"
            #include "SapporoStudy/Wind.hlsl"
            struct Input {float4 p:POSITION;float3 normal:NORMAL;float4 col:COLOR;};
            struct Root {float4 w:POSITION;float3 n:NORMAL;float4 col:COLOR;};
            struct Inter {float4 pos:SV_POSITION;float3 colour:COLOR;float2 uv:TEXCOORD0;};
            Root vert(Input a){
                Root o;
                o.w=mul(unity_ObjectToWorld,a.p);
                o.n=UnityObjectToWorldNormal(a.normal);
                o.col=a.col;
                return o;
            }
            float3 seed(float3 x){
                float3 v=frac(x*float3(.1313,.3037,.2479));
                v+=dot(v,v.yzx+31.72);
                return frac((v.xxy+v.yxx)*v.zyx);
            }
            Inter Emit(float3 p,float3 col,float k,float s){
                Inter o;
                o.pos=UnityWorldToClipPos(p);
                o.colour=col;o.uv=float2(k,s);
                return o;
            }
            // A whorl of six folded blades around a thin supporting twig.
            // Width and length retract independently, without alpha stippling.
            [maxvertexcount(76)]
            void geom(point Root input[1],inout TriangleStream<Inter> stream){
                float3 P=input[0].w.xyz;
                float3 eye=_WorldSpaceCameraPos-P;
                float d=length(eye);
                if(d>17.)return;
                float3 rand=seed(P*7.11);
                bool bloom=input[0].col.a>.510&&input[0].col.a<.55;
                bool tree=input[0].col.a>.55;
                float limit=(tree?17.:14.)*(.80+.20*rand.x);
                if(d>=limit)return;
                float fade=1.-smoothstep(limit*.52,limit,d);
                float3 N=normalize(input[0].n);
                float3 V=eye/max(d,.001);
                if(!tree&&dot(N,V)<-.21)return;
                float3 X=normalize(cross(N,abs(N.y)>.91?float3(0,0,1):float3(0,1,0)));
                float3 B=cross(N,X);
                float3 sun=courseSun();
                float wet=courseWetness();
                float snow=_SapporoWeather.z;
                float3 tint=input[0].col.rgb*(.83+.31*rand.y);
                float size=(tree?.149:.071)*(.72+.53*rand.z)*fade;
                float clock=_SapporoWeather.w;
                float flutter=.61*sin(dot(P.xz,float2(.67,.92))-clock*2.2)+.39*sin(rand.y*5.7-clock*4.8);
                float2 w=courseWindDirection()*flutter*_SapporoWind.z*(1-.5*snow);
                float3 tilt=N+float3(w.x,.21,w.y)*.27+(rand.x-.5)*X*.56+(rand.z-.5)*B*.46;
                if(bloom){
                    float3 bud=P+tilt*(size*.38);
                    float3 core=float3(.965,.69,.138);
                    [unroll] for(int petal=0;petal<6;petal++){
                        float angle=rand.y*6.28+petal*1.0472;
                        float sn,cs;sincos(angle,sn,cs);
                        float3 front=X*cs+B*sn;
                        float3 across=B*cs-X*sn;
                        float3 centre=bud+front*(size*.32);
                        float3 reach=centre+front*(size*.26)+N*size*.18;
                        float3 width=across*size*.25;
                        float3 c=tint*(1.-.17*wet);
                        stream.Append(Emit(P+N*size*.11,core*.61,0,0));
                        stream.Append(Emit(centre-width,c*.81,.44,-1));
                        stream.Append(Emit(centre+width,c*.95,.44,1));
                        stream.Append(Emit(reach-width*.51,c*1.18,1,-.53));
                        stream.Append(Emit(reach+width*.51,c*1.16,1,.53));
                        stream.RestartStrip();
                    }
                    float3 a=X*size*.17,b=B*size*.17;
                    stream.Append(Emit(bud-a,core*.72,0,1));
                    stream.Append(Emit(bud-b,core*.84,0,1));
                    stream.Append(Emit(bud+b,core,0,1));
                    stream.Append(Emit(bud+a,core,0,1));
                    stream.RestartStrip();
                    return;
                }
                float3 woody=tint*float3(.79,.493,.53);
                float3 foot=P-N*size*.20;
                float3 tip=foot+tilt*size*.91;
                stream.Append(Emit(foot-X*size*.025,woody,0,1));
                stream.Append(Emit(foot+X*size*.025,woody,0,1));
                stream.Append(Emit(tip-X*size*.012,woody,0,1));
                stream.Append(Emit(tip+X*size*.012,woody,0,1));
                stream.RestartStrip();
                [loop]for(int k=0;k<6;k++){
                    float a=rand.y*6.28318+k*2.39996;
                    float ct,st;sincos(a,st,ct);
                    float3 radial=X*ct+B*st;
                    float3 side=B*ct-X*st;
                    float f=frac(rand.x+k*.413);
                    float3 base=lerp(foot,tip,.22+.148*k);
                    float3 axis=radial*(.91-.17*f)+tilt*(.44+.17*rand.y)+float3(0,.18*(f-.27)-.12*wet,0);
                    float reach=size*(.72+.33*f);
                    float3 mid=base+axis*reach*.47+N*size*.116;
                    float3 end=base+axis*reach;
                    float3 width=(side+N*(.67*f-.35))*reach*(.233+.05*rand.z);
                    float3 leafNormal=normalize(cross(radial,side+N*(.62*f-.25)));
                    float diffuse=abs(dot(leafNormal,sun));
                    float gloss=pow(abs(dot(leafNormal,normalize(V+sun))),19.);
                    float bright=.84+.32*f+.24*diffuse+.03*k;
                    float3 c=tint*float3(.98+.19*f,1.0,.98-.12*f)*bright*(1-.18*wet);
                    c+=float3(.026,.032,.023)*gloss*(.5+wet);
                    c=lerp(c,float3(.82,.86,.86),saturate(leafNormal.y+.1)*snow*.72);
                    float3 low=lerp(base,mid,.49);
                    float3 high=lerp(mid,end,.52);
                    float3 vein=mid+N*size*.053;
                    [unroll]for(int j=0;j<2;j++){
                        float dir=j==0?-1:1;
                        float3 sideTint=c*(.88+.055*dir);
                        stream.Append(Emit(base,c*.50,0,0));
                        stream.Append(Emit(low+dir*width*.79,sideTint*.86,.23,dir));
                        stream.Append(Emit(vein,c,.46,0));
                        stream.Append(Emit(mid+dir*width,sideTint,.46,dir));
                        stream.Append(Emit(end,c*1.09,1,0));
                        stream.Append(Emit(high+dir*width*.65,sideTint*1.07,.74,dir));
                        stream.RestartStrip();
                    }
                }
            }
            half4 frag(Inter i):SV_Target{
                float rib=(1-smoothstep(.025,.145,abs(i.uv.y)))*(1-smoothstep(.22,.94,fwidth(i.uv.y)));
                float filaments=1.-smoothstep(.05,.17,abs(frac(i.uv.x*6.5-abs(i.uv.y)*.52)-.5));
                filaments*=1.-smoothstep(.02,.11,fwidth(i.uv.x));
                return half4(i.colour*(1.+.094*rib+.028*filaments),1);
            }
            ENDCG
        }
    }
}
