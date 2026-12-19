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
                float gap=tex2Dlod(_Shade,float4(p,0,0)).r-w.y;
                float stride=1+1.6*smoothstep(.25,4,gap);
                [unroll] for(int i=-1;i<=1;i++)
                [unroll] for(int j=-1;j<=1;j++)
                {
                    float h=tex2Dlod(_Shade,float4(p+float2(i,j)*stride*_Shade_TexelSize.xy,0,0)).r;
                    occ+=smoothstep(.026,.095,h-w.y);
                }
                return 1-occ/9;
            }
            float noise2(float2 q)
            {
                float3 r=frac(q.xyx*float3(.1031,.1030,.0973));
                r+=dot(r,r.yzx+33.33);
                return frac((r.x+r.y)*r.z);
            }
            // Paired bricks in alternating directions with a recessed mortar line.
            float3 paving(float2 pos,inout float3 n)
            {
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
                    n=normalize(n+float3(grit.x,0,grit.y)*.31*saturate(1-px));
                    float joints=1-smoothstep(.005,.019+.46*px,joint);
                    seam=joints/(1+px*11);
                    clay*=lerp(float3(.86,.84,.82),float3(1.04,1.08,1.12),hue);
                    clay*=.98+.061*(noise2(block)-.5);
                    grain=1+clamp(1.12*weather+1.76*fine,-.24,.24);
                }
                return grain*lerp(.94,lerp(clay,float3(.57,.60,.61),seam),saturate(1-px*1.65));
            }
            float4 frag(Data i):SV_Target
            {
                float3 V=normalize(_WorldSpaceCameraPos-i.w);
                float3 L=normalize(float3(-.62,1,-.44));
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
                        color=lerp(color,float3(.47,.64,.72),.16+.48*saturate(ray.y*1.9));
                        color*=.81+.19*smoothstep(-.02,.06,ray.y);
                        rough=.32;
                    }
                    else if(color.r>color.b*1.29 && color.r>color.g*1.12)
                        color*=.49+1.25*tex.g;
                    else color*=.94+.16*tex.g;
                }
                if(_Kind==9 || _Kind==11)
                {
                    color*=paving(i.w.xz,N);
                    if(_Kind==11)
                    {
                        float2 edge=_Center.zw-abs(i.w.xz-_Center.xy);
                        opacity=smoothstep(.02,2,min(edge.x,edge.y));
                    }
                }
                if(_Kind==10)
                    color*=1+clamp((tex2D(_Albedo,(i.w.xz+i.w.y)*1.6).g-.39)*.9,-.17,.17);
                if(_SapporoNatural>.5 && _Kind==8)
                {
                    // The tubes and slats use metre-scale UVs. Fade grain before it shimmers.
                    float2 uv=i.uv;
                    float pixel=length(fwidth(uv));
                    float powder=(noise2(floor(uv*228))-.5)*saturate(1-pixel*135);
                    if(_Summer>.5)
                    {
                        float foot=1-smoothstep(0,.36,i.w.y);
                        float wear=(noise2(floor(uv*39))-.5)*saturate(1-pixel*26);
                        color*=lerp(1,.855,saturate(color.g))*(1+.07*powder+.045*wear-.21*foot);
                        rough=clamp(rough+.12*powder+.13*foot,.32,.7);
                    }
                    else if(rough>.7 && color.r>1.2*color.g && color.g>1.3*color.b)
                    {
                        float phase=uv.y*352+1.47*sin(uv.x*6+uv.y*15);
                        float ring=sin(phase)*saturate(1-pixel*62);
                        color*=float3(.88,.89,.93)*(1+.097*ring+.087*powder);
                    }
                }
                float sun=shade(i.w)*_Sun;
                float nl=saturate(dot(N,L));
                if(_Kind==5 || _Kind==6 || (_Kind==13 && i.col.a<.999)) nl=.47+.53*abs(dot(N,L));
                if(_SapporoNatural>.5 && _Kind==5)
                {
                    // Soft transmission in the flower beds and less clipping on white petals.
                    nl=.27+.58*abs(dot(N,L))+.12*pow(saturate(dot(-V,L)),3);
                    color*=lerp(float3(.94,.91,.87),float3(.78,.86,.84),saturate(4*(color.g-color.r)));
                }
                float3 H=normalize(V+L);
                float nv=max(.03,dot(N,V)), nh=saturate(dot(N,H));
                float r2=pow(rough,4), d=nh*nh*(r2-1)+1;
                float k=(rough+1)*(rough+1)/8;
                float F=.04+.96*pow(1-saturate(dot(V,H)),5);
                float spec=F*r2/(4*d*d*(nv*(1-k)+k)*(nl*(1-k)+k));
                float3 sky=lerp(float3(.19,.159,.116),float3(.247,.278,.334),.5+.5*N.y);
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
                if(_Kind>=12) rgb+=color*color*float3(.21,.215,.19);
                if(_Summer>.5 && _Kind==8)
                {
                    float y=reflect(-V,N).y;
                    float3 env=lerp(float3(.071,.153,.076),float3(.259,.49,.84),smoothstep(-.18,.14,y));
                    if(_SapporoNatural>.5)
                    {
                        float silk=.044+(.91-.74*rough)*pow(1-saturate(nv),5);
                        env+=.43*exp(-abs(y)*(11-10*rough));
                        rgb=lerp(rgb,env*(.58+.42*sun),silk);
                    }
                    else
                    {
                        env+=.36*exp(-abs(y)*9);
                        rgb+=env*(.044+.24*pow(1-saturate(nv),3))*(.34+.66*sun);
                    }
                }
                float haze=.39*smoothstep(76,750,length(_WorldSpaceCameraPos-i.w));
                return float4(lerp(sqrt(saturate(rgb)),float3(.65,.76,.84),haze),opacity);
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
