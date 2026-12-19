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
        _Summer ("Summer metal",Float)=0
        _Span ("World span",Float)=40
        _Center ("Plot",Vector)=(0,0,0,0)
        _Depth ("Write depth",Float)=1
    }
    SubShader
    {
        Tags { "Queue"="Geometry+8" }
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        float4 _Center;
        float _Span;
        float2 project(float3 w) {return (w.xz + w.y*float2(.62,.44)-_Center.xy)/_Span+.5;}
        ENDCG
        Pass
        {
            ZWrite [_Depth]
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            sampler2D _Albedo,_Bump,_Rough,_Shade;
            float4 _Paint,_Shade_TexelSize;
            float _Kind,_Sun,_Summer,_SapporoNatural;
            #include "WeatherSurface.hlsl"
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
            float shade(float3 w,float fade)
            {
                float2 p=project(w);
                float occ=0;
                float gap=tex2Dlod(_Shade,float4(p,0,0)).r-w.y;
                float stride=1+1.6*smoothstep(.25,4,gap);
                [unroll] for(int i=-1;i<=1;i++)
                [unroll] for(int j=-1;j<=1;j++)
                {
                    float h=tex2Dlod(_Shade,float4(p+float2(i,j)*stride*_Shade_TexelSize.xy,0,0)).r;
                    occ+=smoothstep(.026,.095,h-w.y);
                }
                return 1-occ/9*(1-fade*smoothstep(.09,.85,gap));
            }
            float noise2(float2 q)
            {
                float3 r=frac(q.xyx*float3(.1031,.1030,.0973));
                r+=dot(r,r.yzx+33.33);
                return frac((r.x+r.y)*r.z);
            }
            float softNoise(float2 p)
            {
                float2 k=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(noise2(k),noise2(k+float2(1,0)),f.x),
                            lerp(noise2(k+float2(0,1)),noise2(k+1),f.x),f.y);
            }
            // Leaf UVs run up the raised midrib from 0 to 1, with signed width.
            // Filter side veins independently of the broader central vein.
            float veins(float2 uv)
            {
                float x=abs(uv.x);
                float rib=1-smoothstep(.013,.042+.46*fwidth(uv.x),x);
                float lane=8*(uv.y-.198*x-.05*x*x);
                float lateral=1-smoothstep(.017,.062+.44*fwidth(lane),abs(frac(lane+.5)-.5));
                float mid=rib*(1-smoothstep(.025,.15,fwidth(uv.x)));
                float side=lateral*(1-smoothstep(.11,.45,fwidth(lane)))*(1-x);
                return (.14*mid+.078*side)*smoothstep(.01,.14,uv.y)*(1-smoothstep(.72,1,uv.y));
            }
            // Paired bricks in alternating directions with a recessed mortar line.
            float3 paving(float2 pos,inout float3 n,out float channel)
            {
                channel=0;
                float2 p=pos*2.74;
                float px=max(.001,length(fwidth(p)));
                float weather=tex2D(_Albedo,pos*.36).g-.39;
                float fine=tex2D(_Albedo,pos*1.43).g-.39;
                p+=.023*float2(weather,fine);
                float2 block=floor(p),uv=frac(p);
                bool flip=frac(.5*(block.x+block.y))>.1;
                if(flip) uv=uv.yx;
                float hue=noise2(block+.41*floor(uv.y*2));
                uv.y=frac(uv.y*2);
                float2 d=min(uv,1-uv)*float2(1,.5);
                float joint=min(d.x,d.y);
                float2 lip=sign(uv-.5)*(1-smoothstep(.003,.031,d));
                if(flip) lip=lip.yx;
                n=normalize(n+float3(lip.x,0,lip.y)*.34*saturate(1-px*8));
                float seam=(1-smoothstep(.001,.013+min(.065,px*.5),joint))/(1+px*19);
                float3 clay=lerp(float3(.78,.78,.74),float3(1.14,1.12,1.13),hue);
                clay+=float3(.04,-.021,-.068)*(noise2(block*.66)-.5);
                float grain=1+clamp(1.55*weather+1.35*fine,-.28,.27);
                if(_SapporoNatural>.5)
                {
                    // Preserve bevels up close and filter the mortar at grazing angles.
                    float2 grit=tex2D(_Bump,pos*1.43).xy*2-1;
                    float2 tilt=float2(hue-.5,noise2(block)-.5)*.038;
                    n=normalize(n+float3(grit.x,0,grit.y)*.31*saturate(1-px)+float3(tilt.x,0,tilt.y)*saturate(1-px*2));
                    float joints=1-smoothstep(.005,.019+.46*px,joint);
                    seam=joints/(1+px*11);
                    channel=saturate(.78*seam+.26*(.5-hue)-1.42*fine)*saturate(1-px);
                    clay*=lerp(float3(.86,.84,.82),float3(1.04,1.08,1.12),hue);
                    clay*=.98+.061*(noise2(block)-.5)-.083*seam;
                    grain=1+clamp(1.12*weather+1.76*fine,-.24,.24);
                }
                return grain*lerp(.94,lerp(clay,float3(.57,.60,.61),seam),saturate(1-px*1.65));
            }
            float4 frag(Data i):SV_Target
            {
                float3 V=normalize(_WorldSpaceCameraPos-i.w);
                float3 L=courseSun();
                float3 N=normalize(i.n);
                if(_Kind>=12) N=normalize(cross(ddy(i.w),ddx(i.w)));
                if(dot(N,V)<0) N=-N;
                float3 color=_Paint.rgb;
                float rough=_Paint.a,opacity=1;
                // 1 wood, 2 bark, 3 lawn, 4 dirt, 5 leaves, 6 blades.
                if((_Kind>=1 && _Kind<=4) || _Kind==7)
                {
                    float2 uv=i.uv;
                    if(_Kind==1 || _Kind==7) uv=uv.yx;
                    float3 c=tex2D(_Albedo,uv).rgb;
                    float3 bump=tex2D(_Bump,uv).xyz*2-1;
                    rough=clamp(rough*tex2D(_Rough,uv).r,.24,1);
                    float3 x=ddx(i.w),y=ddy(i.w);
                    float2 a=ddx(uv),b=ddy(uv);
                    float parity=sign(a.x*b.y-a.y*b.x);
                    float3 t=normalize(x*b.y-y*a.y)*parity;
                    float3 s=normalize(y*a.x-x*b.x)*parity;
                    N=normalize(N+bump.x*t*.76+bump.y*s*.76);
                    if(_Kind==1 || _Kind==7) color*=.32+1.58*c.g;
                    if(_Kind==2)
                    {
                        color*=c*1.22*i.col.rgb;
                        if(_SapporoNatural>.5)
                        {
                            float cracks=tex2D(_Albedo,uv*float2(2,1.5)).g-.52;
                            color*=float3(1.06,1.16,1.22)*(1+.85*cracks);
                        }
                    }
                    if(_Kind==3 || _Kind==4)
                    {
                        float2 edge=_Center.zw-abs(i.w.xz-_Center.xy);
                        opacity=smoothstep(.04,2.45,min(edge.x,edge.y)+.27*(c.g-.5));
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
                if(_Kind>=12)
                {
                    float3 axis=abs(N);
                    float2 face=axis.y>max(axis.x,axis.z)?i.w.xz:(axis.x>axis.z?i.w.zy:i.w.xy);
                    float3 tex=tex2D(_Albedo,face*.67).rgb;
                    if(_Kind==13)
                    {
                        if(i.col.a<.999)
                        {
                            float t=noise2(floor(face*28))-.5;
                            color*=1+.27*t*saturate(1-length(fwidth(face))*10)+.54*(tex.g-.39);
                        }
                        else color*=.52+tex.rgb;
                    }
                    else if(color.b>color.r*1.12 && color.g>color.r && axis.y<.2)
                    {
                        float3 ray=reflect(-V,N);
                        float3 glass=_SapporoNatural>.5?surfaceSky(ray,_SapporoWeather.x):float3(.47,.64,.72);
                        color=lerp(color,glass,.16+.48*saturate(ray.y*1.9));
                        color*=.81+.19*smoothstep(-.02,.06,ray.y);
                        rough=.32;
                    }
                    else if(color.r>color.b*1.29 && color.r>color.g*1.12)
                        color*=.49+1.25*tex.g;
                    else color*=.94+.16*tex.g;
                }
                float channel=0;
                if(_Kind==9 || _Kind==11)
                {
                    color*=paving(i.w.xz,N,channel);
                    if(_Kind==11)
                    {
                        float2 edge=_Center.zw-abs(i.w.xz-_Center.xy);
                        opacity=smoothstep(.02,2,min(edge.x,edge.y));
                    }
                }
                if(_Kind==10)
                {
                    color*=1+clamp((tex2D(_Albedo,(i.w.xz+i.w.y)*1.6).g-.39)*.9,-.17,.17);
                    if(_SapporoNatural>.5)
                    {
                        float2 plane=abs(N.y)>.69?i.w.xz:(abs(N.x)>.69?i.w.zy:i.w.xy);
                        float grit=tex2D(_Albedo,plane*3.8).g-.39;
                        color*=1+clamp(grit*1.27,-.14,.16);
                        rough=clamp(.77+grit,.6,.94);
                    }
                }
                float metal=0;
                if(_SapporoNatural>.5 && _Kind==8)
                {
                    // The tubes and slats use metre-scale UVs. Fade grain before it shimmers.
                    float2 uv=i.uv;
                    float pixel=length(fwidth(uv));
                    float powder=(noise2(floor(uv*228))-.5)*saturate(1-pixel*135);
                    if(_Summer>.5)
                    {
                        // White coping, enamel braces and bare fasteners share one draw.
                        float white=smoothstep(.83,.96,color.r);
                        metal=(1-white)*smoothstep(.35,.61,color.r);
                        float wear=(softNoise(uv*float2(17,5))-.5)*(1-smoothstep(.016,.055,pixel));
                        float grit=softNoise(uv*float2(196,21));
                        float scratch=smoothstep(.78,.935,grit)*(1-smoothstep(.001,.006,pixel));
                        float foot=1-smoothstep(.018,.37,i.w.y+.078*wear);
                        float dust=foot*(.23+.17*wear)+.043*white*saturate(-N.y);
                        color*=lerp(.947,.849,white)*(1+.052*powder+.076*wear-.13*scratch);
                        color=lerp(color,float3(.265,.213,.135),dust);
                        rough=clamp(rough+.032*white-.123*metal+.074*powder+.082*wear+.14*scratch+dust,.29,.76);
                        // Soften distant highlights when the cylinder spans only a few pixels.
                        rough=lerp(rough,.64,smoothstep(.018,.094,pixel));
                    }
                    else if(rough>.7 && color.r>1.2*color.g && color.g>1.3*color.b)
                    {
                        float phase=uv.y*352+1.47*sin(uv.x*6+uv.y*15);
                        float ring=sin(phase)*saturate(1-pixel*62);
                        color*=float3(.88,.89,.93)*(1+.097*ring+.087*powder);
                    }
                    else if(i.w.z>140 && abs(N.y)<.25 && rough>.61)
                    {
                        // Annex walls and their inset blue panes are batched together.
                        float2 face=abs(N.z)>.7?i.w.xy:i.w.zy;
                        if(color.b>1.52*color.r && color.b>color.g && color.r>.22)
                        {
                            float3 ray=reflect(-V,N);
                            float rim=pow(1-saturate(dot(N,V)),5);
                            float3 skyline=lerp(float3(.18,.235,.25),surfaceSky(ray,_SapporoWeather.x),
                                                smoothstep(-.09,.14,ray.y));
                            color=lerp(color,skyline,.44+.42*rim);
                            rough=.23;
                        }
                        else if(color.r>.55 && abs(color.b-color.r)<.11)
                        {
                            float2 d=abs(frac(face/float2(3.12,1.97)+.5)-.5)*float2(3.12,1.97);
                            float size=length(fwidth(face));
                            float gap=(1-smoothstep(.007,.018+.41*size,min(d.x,d.y)))/(1+size*22);
                            color*=1-.21*gap+.046*powder+.056*(softNoise(face*float2(4,.63))-.5);
                            rough=.84;
                        }
                    }
                }
                float exposure=shade(i.w,retireNoonShadow(L));
                float sun=exposure*_Sun;
                float nl=saturate(dot(N,L));
                if(_Kind==5 || _Kind==6 || (_Kind==13 && i.col.a<.999)) nl=.47+.53*abs(dot(N,L));
                float3 transmitted=0;
                if(_SapporoNatural>.5 && (_Kind==5 || (_Kind==13 && i.col.a<.999)))
                {
                    // Use the camera-facing side for reflection and the other side for
                    // transmission. The distant crown is thicker than an individual leaf.
                    float leaf=saturate(6*(color.g-max(color.r,color.b)));
                    // Blend the two sides at grazing angles to avoid popping as a leaf turns.
                    float side=smoothstep(.01,.14,dot(N,V));
                    float incidence=dot(N,L);
                    float front=.5*(abs(incidence)+incidence*side);
                    float back=(abs(incidence)-front)*(.47+.53*pow(saturate(dot(-V,L)),4));
                    float thinness=_Kind==5?1:.64;
                    nl=.225+.665*front+.105*abs(incidence);
                    float vein=_Kind==5?veins(i.uv)*leaf:0;
                    color*=lerp(float3(.961,.927,.903),float3(.79,.852,.826),leaf);
                    if(_Kind==13)
                    {
                        // These outer branch clusters already contain a baked shade
                        // gradient. Transmitted light should reach the tips as well.
                        float tip=smoothstep(.18,.55,i.col.g);
                        float dapple=softNoise(i.w.xz*6.2+i.w.y*float2(1.93,.68));
                        color*=float3(1.35,1.23,1.03)*(.89+.22*dapple+.16*tip);
                        sun=lerp(sun,1,.27+.18*tip);
                    }
                    color*=1+vein;
                    transmitted=lerp(float3(.48,.39,.36),float3(1.25,.91,.32),leaf)
                                *back*thinness*(1-2.6*vein);
                    rough=lerp(1,lerp(.76,.56,leaf),thinness);
                }
                float3 weather=courseWeather();
                float opening=1;
                if(weather.y>0 || weather.z>0)
                {
                    opening=skyOpening(i.w);
                    rough=lerp(rough,max(.26,rough*(.68-.36*channel)),opening*weather.y);
                }
                float3 H=(V+L)*rsqrt(max(.000001,dot(V+L,V+L)));
                float nv=max(.03,dot(N,V)), nh=saturate(dot(N,H));
                float r2=pow(rough,4), d=nh*nh*(r2-1)+1;
                float k=(rough+1)*(rough+1)/8;
                float F=lerp(.04+.32*metal,1,pow(1-saturate(dot(V,H)),5));
                float spec=F*r2/(4*d*d*(nv*(1-k)+k)*(nl*(1-k)+k));
                float3 sky=lerp(float3(.19,.159,.116),float3(.247,.278,.334),.5+.5*N.y);
                // Move light from the directional lobe to the whole sky under cloud.
                sun*=1-.55*weather.x;
                sky+=float3(.134,.154,.168)*weather.x*saturate(.72+.35*N.y);
                if(_Kind==3 && _Center.x<0)
                {
                    float2 p=i.w.xz;
                    float root=min(distance(p,float2(-95.9,-12.78)),min(distance(p,float2(-88.23,-19.77)),distance(p,float2(-90.2,-20.9))));
                    float post=length(max(0,abs(abs(p-float2(-92.15,-15.51))-float2(1.7,1.95))-.19));
                    color*=.53+.47*smoothstep(0,1,min(root-.19,post*2));
                }
                if(_Kind==9)
                {
                    float2 p=abs(i.w.xz-float2(-34.45,35));
                    float2 table=float2(abs(frac(p.x/3.5+.5)-.5)*3.5,abs(p.y-1.43));
                    float2 post=float2(abs(frac(p.x/4.64)-.5)*4.64,abs(p.y-3.1));
                    float2 foot=abs(abs(table-float2(.366,.668))-float2(.205,.193));
                    float ao=min(length(table),length(post));
                    color*=.51+.49*smoothstep(.24,1.36,ao);
                    color*=.61+.39*smoothstep(.005,.19,length(foot));
                    color*=.74+.26*smoothstep(0,.47,abs(i.w.z-40.46));
                }
                float3 rgb=color*color*(sky+float3(1.09,1.01,.87)*nl*sun)+min(.65,spec)*nl*sun*.43;
                rgb+=color*color*transmitted*sun;
                if(_Kind>=12) rgb+=color*color*float3(.21,.215,.19);
                if(_Summer>.5 && _Kind==8)
                {
                    float y=reflect(-V,N).y;
                    float3 env=lerp(float3(.071,.153,.076),float3(.259,.49,.84),smoothstep(-.18,.14,y));
                    if(_SapporoNatural>.5)
                    {
                        float3 reflected=surfaceSky(reflect(-V,N),weather.x);
                        env=lerp(float3(.071,.153,.076),reflected*reflected,smoothstep(-.18,.14,y));
                        float silk=lerp(.042+.28*metal,1-.59*rough,pow(1-saturate(nv),5));
                        env+=.31*exp(-abs(y)*(13-10*rough))*(1-.77*_SapporoTime.z);
                        rgb=lerp(rgb,env*(.58+.42*sun),silk);
                    }
                    else
                    {
                        env+=.36*exp(-abs(y)*9);
                        rgb+=env*(.044+.24*pow(1-saturate(nv),3))*(.34+.66*sun);
                    }
                }
                float3 display=sqrt(saturate(rgb));
                if(weather.y>0 || weather.z>0)
                {
                    bool foliage=_Kind==5 || _Kind==6 || (_Kind==13 && i.col.a<.999);
                    bool pavingStone=_Kind==4 || _Kind==9 || _Kind==10 || _Kind==11;
                    // On thin leaves the top remains the top even when seen from below.
                    float up=_Kind>=12?N.y:normalize(i.n).y;
                    float2 p=i.w.xz+float2(.47,.31)*i.w.y;
                    float footprint=length(fwidth(p));
                    float patch=(softNoise(p*2.63)-.5)*(1-smoothstep(.09,.29,footprint));
                    if(weather.y>0)
                    {
                        float wet=opening*(foliage?.68:.92)*saturate(.76+.34*up+.18*patch);
                        float pool=0;
                        if(pavingStone)
                        {
                            float basin=softNoise(p*.66)+.41*patch+.26*channel;
                            pool=smoothstep(.43,.79,basin)*smoothstep(.88,1,up)*opening;
                        }
                        display=rainFilm(display,N,V,wet,pool,i.w.xz);
                    }
                    if(weather.z>0)
                    {
                        float powder=softNoise(p*11.2)-.5;
                        float drift=patch+.54*powder*(1-smoothstep(.024,.12,footprint));
                        float cap=smoothstep(.24,.84,up+.42*drift);
                        float weight=foliage?.69:(pavingStone?.48:.85);
                        if(foliage)
                        {
                            // Let small patches of green show through on the top of a hedge.
                            weight*=saturate(.81+.45*drift+.27*exposure);
                            display*=lerp(1,float3(1.14,.83,.89),weather.z);
                        }
                        float cover=cap*weight*opening*(.78+.22*exposure);
                        display=snowLayer(display,cover,drift,.39+.37*exposure+.24*up);
                    }
                }
                float haze=.39*smoothstep(76,750,length(_WorldSpaceCameraPos-i.w));
                return float4(lerp(display,float3(.65,.76,.84),haze),opacity);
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
            float2 _SunSlope;
            struct ShadowVertex { float4 pos:SV_POSITION; float h:TEXCOORD0; };
            ShadowVertex depthVert(float4 vertex:POSITION)
            {
                ShadowVertex o;
                float3 w=mul(unity_ObjectToWorld,vertex).xyz;
                o.pos=float4((project(w)+_SunSlope*w.y/_Span)*2-1,.5,1);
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
