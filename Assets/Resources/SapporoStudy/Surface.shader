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
            #include "BuildingFinish.hlsl"
            struct Data {float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float2 uv:TEXCOORD2; float4 col:COLOR;};
            Data vert(appdata_full v)
            {
                Data o;
                o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.pos=UnityObjectToClipPos(v.vertex);
                if(_SapporoNatural>.5 && (_Kind==5 || _Kind==6 || (_Kind==13 && v.color.a<.999)))
                {
                    // Preserve trunks and stone borders. Only individual leaf meshes
                    // encode a tip distance, while distant crowns bend as one unit.
                    o.w+=leafSway(o.w,_Kind==5?v.texcoord.y:0);
                    o.pos=mul(UNITY_MATRIX_VP,float4(o.w,1));
                }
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
            // Only the two pads from PlantPlaza. The noon depth atlas sees
            // tree crowns and cannot resolve the contact under their wells.
            float plazaContact(float2 p)
            {
                bool east=p.x>116;
                float tree;
                if(east)
                    tree=min(distance(p,float2(124,137)),min(distance(p,float2(131,136)),distance(p,float2(137,136))));
                else
                    tree=min(min(distance(p,float2(92,135)),distance(p,float2(101,138))),
                             min(distance(p,float2(104,131)),distance(p,float2(110,136))));
                float2 delta=p-(east?float2(130,140.55):float2(98.6,128));
                float stepX=east?6.5:7.6;
                delta.x-=clamp(round(delta.x/stepX),-1,1)*stepX;
                float bed=length(max(0,abs(delta)-float2(2.99,.99)));
                float seat=east?clamp(round((p.x-122)/8),0,2)*8+122:(p.x<99?92:106);
                float leg=length(max(0,float2(abs(abs(p.x-seat)-.96)-.073,abs(p.y-138.76)-.26)));
                float lamp=east?121+8*clamp(round((p.x-121)/8),0,2):88+7.6*clamp(round((p.x-88)/7.6),0,3);
                float post=distance(p,float2(lamp,east?134.44:126.45));
                float d=min(min(tree-1.08,bed),min(leg,post-.16));
                return .64+.23*smoothstep(0,.104,d)+.13*smoothstep(0,.47,d);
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
                float3 grout=float3(.57,.60,.61);
                float detail=saturate(1-px*1.65);
                if(_SapporoNatural>.5)
                {
                    // Preserve bevels up close and filter the mortar at grazing angles.
                    float2 grit=tex2D(_Bump,pos*1.43).xy*2-1;
                    float2 tilt=float2(hue-.5,noise2(block)-.5)*.038;
                    n=normalize(n+float3(grit.x,0,grit.y)*.31*saturate(1-px)+float3(tilt.x,0,tilt.y)*saturate(1-px*2));
                    float2 pixel=fwidth(p);
                    if(flip) pixel=pixel.yx;
                    float2 sides=float2(trimStrip(d.x,.011,pixel.x+.008),trimStrip(d.y,.011,pixel.y+.008));
                    seam=max(sides.x,sides.y);
                    channel=saturate(.78*seam+.26*(.5-hue)-1.42*fine)*saturate(1-px);
                    clay*=lerp(float3(.86,.84,.82),float3(1.04,1.08,1.12),hue);
                    float border=(1-smoothstep(.012,.058,joint))*(1-smoothstep(.04,.21,px));
                    float polish=border*smoothstep(-.03,.12,fine);
                    clay*=.983+.069*(noise2(block)-.5)-.13*border+.26*polish;
                    grain=1+clamp(1.12*weather+1.76*fine,-.24,.24);
                    grout=float3(.457,.446,.418)*(1+.28*weather+.39*fine);
                    detail=1-smoothstep(.23,.68,px);
                }
                return grain*lerp(.94,lerp(clay,grout,seam),detail);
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
                    if(_SapporoNatural>.5)
                        rough=clamp(rough-.154+.27*channel+.42*(color.g-.62),.58,.97);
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
                        // Tube UVs run around the plinth and up from its base.
                        bool plinth=_Paint.a>.98;
                        float2 plane=abs(N.y)>.69?i.w.xz:(plinth?i.uv:abs(N.x)>.69?i.w.zy:i.w.xy);
                        float grit=tex2D(_Albedo,plane*3.8).g-.39;
                        float stain=softNoise(plane*float2(8,1.5));
                        float foot=1-smoothstep(.0,.214,i.w.y-(plinth?.51:.02)+.092*(stain-.5));
                        float skirt=1-smoothstep(.005,.07,abs(i.w.y-1.3));
                        color*=1+clamp(grit*1.27,-.14,.16)+.092*(stain-.5)-.236*foot-(plinth?.109*skirt:0);
                        rough=clamp(.77+grit+.14*foot,.6,.94);
                    }
                }
                float metal=0;
                bool glazed=false;
                if(_SapporoNatural>.5 && _Kind==8)
                {
                    // The tubes and slats use metre-scale UVs. Fade grain before it shimmers.
                    float2 uv=i.uv;
                    float pixel=length(fwidth(uv));
                    float powder=(noise2(floor(uv*228))-.5)*saturate(1-pixel*135);
                    if(_Summer>.5)
                    {
                        // White coping, enamel braces and bare fasteners share one draw.
                        float white=smoothstep(.90,.95,color.r);
                        metal=(1-white)*smoothstep(.28,.48,color.r);
                        // Tube caps have a constant UV. Project their finish in
                        // world space so bolt heads still receive the grain.
                        float2 cap=abs(N.y)>.69?i.w.xz:(abs(N.x)>.69?i.w.zy:i.w.xy);
                        if(pixel<.00001) uv=cap;
                        float2 footprint=fwidth(uv);
                        pixel=length(footprint);
                        float brush=brushedAlloy(uv,footprint);
                        float wear=(softNoise(uv*float2(17,5))-.5)*(1-smoothstep(.016,.055,pixel));
                        float grit=softNoise(uv*float2(196,21));
                        float scratch=smoothstep(.78,.935,grit)*(1-smoothstep(.001,.006,pixel));
                        // Two offset sets of facets suggest zinc crystals on
                        // the collars without adding sparkle to the enamel.
                        float2 zinc=float2(uv.x+.38*uv.y,uv.y-.38*uv.x)*116;
                        float fleck=noise2(floor(zinc))+.53*noise2(floor(zinc.yx*1.76+2))-.765;
                        fleck*=metal*(1-smoothstep(.001,.007,pixel));
                        float scuff=white*smoothstep(.64,.97,N.y)*smoothstep(.14,.39,wear);
                        float foot=1-smoothstep(.018,.37,i.w.y+.078*wear);
                        float dust=foot*(.23+.17*wear)+.061*white*saturate(-N.y);
                        color*=lerp(.947,.837,white)*(1+.052*powder+.111*wear-.18*scratch-.083*scuff);
                        color*=1+.21*fleck+.128*metal*brush;
                        color=lerp(color,float3(.265,.213,.135),dust);
                        rough=clamp(rough-.08*white-.14*metal+.086*brush+.155*fleck+.121*wear+.14*scratch+dust,.24,.76);
                        // Soften distant highlights when the cylinder spans only a few pixels.
                        float3 dn=fwidth(N);
                        rough=lerp(rough,.64,smoothstep(.018,.094,pixel));
                        rough=max(rough,sqrt(saturate(.85*length(dn))));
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
                            glazed=true;
                            bool rear=i.w.x<108;
                            float height=rear?3.37:(abs(N.z)>.7?1.64:1.87);
                            float aboveSill=clamp(2*(uv.y-.04),0,height);
                            float2 slope=-(abs(N.z)>.7?V.xy:V.zy)/max(.12,abs(dot(V,N)));
                            float2 bay=float2(-48.81,11.17);
                            if(!rear)
                            {
                                if(abs(N.z)<.7) bay=float2(146.38-1.735,3.47);
                                else if(i.w.x<135) bay=float2(116.57,15.42/4);
                                else if(i.w.x<172) bay=float2(141.96,24.35/6);
                                else bay=float2(195.95,8.52/3);
                            }
                            float3 room=roomBehindGlass(face,slope,aboveSill,height,bay,color);
                            float3 drops=0;
                            if(_SapporoWeather.y>0)
                            {
                                drops=glassDrops(face)*_SapporoWeather.y;
                                N=normalize(N+(abs(N.z)>.7?float3(drops.xy,0):float3(0,drops.yx)));
                            }
                            float3 ray=reflect(-V,N);
                            float rim=pow(1-saturate(dot(N,V)),5);
                            float3 skyline=lerp(float3(.215,.29,.281),surfaceSky(ray,_SapporoWeather.x),
                                                smoothstep(-.26,.14,ray.y));
                            float top=smoothstep(.63,1,aboveSill/height);
                            color=sqrt(lerp(room*room,skyline*skyline,.37+.56*rim))*(1-.24*top);
                            color+=drops.z*float3(.55,.64,.69)-drops.y;
                            rough=.23;
                        }
                        else if(color.r>.55 && abs(color.b-color.r)<.11)
                        {
                            float2 scale=float2(3.12,1.97);
                            float2 d=(frac(face/scale+.5)-.5)*scale;
                            float2 sz=fwidth(face);
                            float gap=max(trimStrip(d.x,.015,sz.x+.01),trimStrip(d.y,.012,sz.y+.01));
                            float lip=trimStrip(d.y+.026,.009,sz.y+.012);
                            float panel=noise2(floor(face/scale))-.5;
                            float stain=softNoise(face*float2(4,.63));
                            float run=smoothstep(.55,.91,stain)*smoothstep(.37,0.97,abs(d.y));
                            float foot=1-smoothstep(.06,.86,i.w.y+.17*(stain-.5));
                            color*=1-.31*gap+.112*lip+.046*powder+.078*panel-.121*run-.236*foot;
                            rough=.815+.121*(stain-.5);
                        }
                    }
                    else if(i.w.z>140 && N.y>.93 && rough>.61 && color.r>.54 && abs(color.r-color.b)<.11)
                    {
                        // Folded metal decking, and expansion joints in the
                        // pedestrian apron behind the last bank of windows.
                        bool apron=i.w.y<.15;
                        float2 span=apron?float2(1.117,1.08):float2(2.234,5.8);
                        float2 p=i.w.xz+float2(48.81,-144.65);
                        float2 dist=(frac(p/span+.5)-.5)*span;
                        float2 sz=fwidth(p);
                        float joint=max(trimStrip(dist.x,.012,sz.x+.012),trimStrip(dist.y,.009,sz.y+.01));
                        float panel=noise2(floor(p/span))-.5;
                        float stain=softNoise(p*float2(.93,.29))-.5;
                        color*=.985+.074*panel+.098*stain-.245*joint;
                        if(apron)
                        {
                            float bay=floor(p.x/11.17);
                            float2 bed=abs(float2((frac(p.x/11.17)-.5)*11.17,i.w.z-203.7))-float2(3.295,.855);
                            if(bay!=3 && bay!=10) color*=.72+.28*smoothstep(0,.61,max(bed.x,bed.y));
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
                if(_Kind==9 && _SapporoNatural>.5 && _Center.x>0)
                    color*=plazaContact(i.w.xz);
                else if(_Kind==9)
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
                // Transmitted light and sky reflection do not depend on sun
                // visibility at the wall. Retain the local specular highlight.
                if(glazed) rgb=color*color*.9+min(.65,spec)*nl*sun*.43;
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
                        float silk=lerp(.065+.39*metal,1-.59*rough,pow(1-saturate(nv),5));
                        float sheen=exp2(-abs(y)*(17-12*rough));
                        float glint=exp2(-abs(y-.26)*(51-38*rough))*(1-rough);
                        env+=(.42*sheen+.89*glint)*(1-.77*_SapporoTime.z)*(1-.63*weather.x);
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
                    if(weather.y>0 && !glazed)
                    {
                        float wet=opening*(foliage?.68:.92)*saturate(.76+.34*up+.18*patch);
                        float pool=0;
                        if(pavingStone)
                        {
                            float basin=stoneBasin(i.w.xz,footprint)+.18*channel;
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
