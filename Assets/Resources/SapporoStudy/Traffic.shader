Shader "Course/SapporoTraffic"
{
    Properties { _WriteDepth("Write depth",Float)=1 }
    SubShader
    {
        Tags { "Queue"="Geometry+16" "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            Cull Off ZWrite [_WriteDepth] ZTest LEqual
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "Cycle.hlsl"
            float4 _SapporoWeather;
            float4 _TrafficPose[128];  // XZ translation, XZ forward direction
            float4 _TrafficState[128]; // brake, wheel angle, altitude, wing phase
            struct Data
            {
                float4 pos:SV_POSITION;
                float3 w:TEXCOORD0;
                float3 uv:TEXCOORD1;
                float kind:TEXCOORD2;
                float3 tint:TEXCOORD3;
            };
            Data vert(appdata_full v)
            {
                Data o;
                int id=(int)round(v.color.a*255);
                float4 pose=_TrafficPose[id], state=_TrafficState[id];
                float2 f=pose.zw;
                float3 p=v.vertex.xyz;
                float kind=v.texcoord.x;
                if(kind==3)
                {
                    float outer=smoothstep(.09,.8,abs(p.x));
                    p.y+=outer*state.w*.41;
                    p.x*=1-.17*state.w*state.w*outer;
                }
                p.xz=pose.xy+p.z*f+p.x*float2(f.y,-f.x);
                p.y+=state.z;
                o.w=mul(unity_ObjectToWorld,float4(p,1)).xyz;
                o.uv=float3(v.normal.xy,state.x);
                o.kind=kind;
                o.tint=v.color.rgb;
                if(kind==2)
                    o.uv=float3(v.vertex.y-.31,v.vertex.z-v.texcoord.y,state.y);
                if(kind>=5)
                {
                    float3 eye=_WorldSpaceCameraPos-o.w;
                    float range=max(.01,length(eye));
                    float dusk=max(_SapporoTime.w,.31*_SapporoWeather.y+.22*_SapporoWeather.z);
                    float haze=.00142+dot(_SapporoWeather.xyz,float3(.00052,.00185,.00255));
                    float fade=exp2(-haze*range)*(1-smoothstep(655,1100,range));
                    if(kind<7)
                    {
                        bool front=kind==6;
                        float facing=dot(eye.xz,f)*(front?1:-1)/range;
                        float power=front?dusk:.53*dusk+.93*state.x;
                        float size=.36+min(2.4,.0043*range);
                        o.w+=size*(v.normal.x*UNITY_MATRIX_V[0].xyz+v.normal.y*UNITY_MATRIX_V[1].xyz);
                        o.tint*=fade*power*smoothstep(.03,.43,facing);
                    }
                    else o.tint*=fade*dusk*(.16+.085*_SapporoWeather.y);
                }
                o.pos=mul(UNITY_MATRIX_VP,float4(o.w,1));
                return o;
            }
            float4 frag(Data i):SV_Target
            {
                float kind=round(i.kind);
                float2 q=i.uv.xy;
                if(kind==4)
                {
                    float2 d=abs(q);
                    float shadow=1-smoothstep(.45,1,dot(d*d,d*d));
                    return float4(0,0,0,.56*shadow);
                }
                if(kind==7)
                {
                    q.x*=1.09-.37*q.y;
                    return float4(i.tint*pow(saturate(1-dot(q,q)),2),0);
                }
                if(kind>=5)
                {
                    float r=dot(q,q);
                    return float4(i.tint*(1.46*exp2(-34*r)+.28*exp2(-5*r)),0);
                }
                float3 n=normalize(cross(ddy(i.w),ddx(i.w)));
                float3 view=normalize(_WorldSpaceCameraPos-i.w);
                if(dot(n,view)<0) n=-n;
                float3 light=courseSun();
                float3 color=i.tint;
                if(kind==2)
                {
                    float spoke=cos((atan2(q.x,q.y)+i.uv.z)*6);
                    float spokeMask=smoothstep(.025,.062,length(q))*(1-smoothstep(.14,.172,length(q)));
                    color*=.93-.65*spokeMask*smoothstep(-.3,.28,spoke)*(1-smoothstep(.013,.069,length(fwidth(q))));
                }
                float3 ray=reflect(-view,n);
                float3 sky=lerp(float3(.242,.289,.298),float3(.565,.718,.845),smoothstep(-.21,.43,ray.y));
                float sun=saturate(dot(n,light));
                float wet=_SapporoWeather.y;
                float overcast=_SapporoWeather.x;
                float glint=pow(saturate(dot(ray,light)),51)*(1-.88*overcast);
                color*=lerp(float3(.587,.658,.733)+float3(.55,.484,.399)*sun,
                            float3(.727,.778,.803)+.13*sun,overcast);
                if(kind==1)
                {
                    float fresnel=pow(1-saturate(dot(n,view)),4);
                    color=lerp(color,sky,.27+.57*fresnel+.062*wet);
                    color+=.67*glint;
                }
                else if(kind!=3)
                {
                    color=lerp(color,sky,.046+.05*wet)+.35*glint;
                    color=lerp(color,float3(.84,.86,.88),_SapporoWeather.z*.61*smoothstep(.78,.98,n.y));
                }
                return float4(color,1);
            }
            ENDCG
        }
    }
}
