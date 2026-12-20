Shader "Course/SapporoGround"
{
    Properties
    {
        _Albedo ("Grass",2D)="white"{}
        _Bump ("Grass detail",2D)="bump"{}
        _Soil ("Sand",2D)="white"{}
        _SoilBump ("Sand detail",2D)="bump"{}
        _Grade ("Elevation",2D)="black"{}
        _Near ("Near sun",2D)="black"{}
        _Shade ("Far sun",2D)="black"{}
        _Sun ("Sun",Float)=1
        _Summer ("Summer",Float)=0
        _DxrSun ("Traced sunlight",Float)=0
        _Fill ("Short blades",Float)=0
        _BladeLimits ("Blade fade heights",Vector)=(28,14,0,0)
        _Eye ("Shadow centre",Vector)=(0,0,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry+6" }
        Cull Off
        CGINCLUDE
        #include "UnityCG.cginc"
        float2 mapUV(float2 p){return (p+float2(60,32))/float2(1024,576)+.5;}
        ENDCG
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            sampler2D _Albedo,_Soil,_Grade,_Bump,_SoilBump,_Shade,_Near;
            #include "../../ThirdParty/Sapporo/SimplexNoise2D.hlsl"
            float _Sun,_Summer,_Fill,_SapporoNatural,_DxrSun;
            #include "WeatherSurface.hlsl"
            float hash(float2 p)
            {
                float3 q=frac(p.xyx*float3(.1031,.103,.0973));
                q+=dot(q,q.yzx+33.33);
                return frac((q.x+q.y)*q.z)-.5;
            }
            float breeze(float2 p)
            {
                float2 uv=_SapporoNatural>.5?gustCoordinates(p):p*float2(.155,.306)-float2(.62,.13)*courseSeconds();
                return SimplexNoise(uv);
            }
            // Match the mower's direction on both the straights and the bends.
            float2 courseOffset(float2 p)
            {
                return p-float2(clamp(p.x,-201,116),-80);
            }
            float nap(float across)
            {
                return clamp(2.1*sin(across*1.12),-1,1);
            }
            // Small clods on the sand. Jitter each centre inside its own cell, including
            // room for its shadow and filter radius, so no neighbour search is needed.
            float looseSand(float2 p,float pixel,float2 lightDir)
            {
                float2 cell=p*24;
                float3 seed=dropSeed(floor(cell));
                float2 local=frac(cell)-.5-.365*(seed.xy-.5);
                float radius=.045+.092*seed.z;
                float aa=.016+10*pixel;
                float pebble=1-smoothstep(radius-aa,radius+aa,length(local));
                float shade=1-smoothstep(radius-aa,radius+aa,length(local+.061*lightDir));
                float facet=dot(local,lightDir)/radius;
                return ((.097+.31*seed.x+.37*facet)*pebble-.216*shade)*(1-smoothstep(.003,.011,pixel));
            }
            float4 _Eye,_Plaza,_East,_BladeLimits;
            struct Data {float4 pos:SV_POSITION; float3 world:TEXCOORD0; float kind:TEXCOORD1; float3 tint:COLOR; float verge:TEXCOORD2;};
            Data vert(appdata_full v)
            {
                Data o;
                float3 p=v.vertex.xyz;
                o.kind=v.texcoord.x;
                o.verge=v.texcoord.y;
                o.tint=v.color.rgb;
                if(o.kind==8)
                {
                    // Wrap a whole blade at its root, including triangles on texture boundaries.
                    // Spread the short layer a little farther into the sparse outer layer.
                    bool natural=_Summer>.5 && _SapporoNatural>.5;
                    float period=lerp(32,natural?13.6:11,_Fill);
                    float2 delta=period*(frac(v.normal.xz/32-_WorldSpaceCameraPos.xz/period+.5)-.5);
                    float2 anchor=_WorldSpaceCameraPos.xz+delta;
                    p.xz+=anchor-v.normal.xz;
                    float grade=tex2Dlod(_Grade,float4(mapUV(anchor),0,0)).r;
                    float height=abs(grade)-2;
                    float distanceXZ=length(delta);
                    float fade=1-smoothstep(natural?.19:.25,.478125,distanceXZ/period);
                    float ceiling=max(1,lerp(_BladeLimits.x,_BladeLimits.y,_Fill));
                    fade*=1-smoothstep(ceiling*.68,ceiling,_WorldSpaceCameraPos.y);
                    if(_Summer>.5)
                    {
                        // Match the two paved areas at the stand entrances.
                        float2 apron=abs(anchor-_Plaza.xy)-_Plaza.zw-.15;
                        float2 east=abs(anchor-_East.xy)-_East.zw-.15;
                        if(min(max(apron.x,apron.y),max(east.x,east.y))<0) height=-2;
                        // Every vertex of the ribbon has the same anchor. Cull the entire
                        // blade before evaluating wind and colour outside the planted area.
                        [branch] if(natural && (height< -1 || fade<=0))
                        {
                            o.world=float3(anchor.x,-9,anchor.y);
                            o.pos=float4(0,0,-2,1);
                            return o;
                        }
                        float wave=breeze(anchor);
                        float2 drift=natural ? courseDrift()*2.16 : float2(courseSeconds()*1.41,.19);
                        float3 wind=SimplexNoiseGrad(anchor*.914-drift);
                        float gust=.283+.4*wave+.127*wind.z;
                        float t=saturate(p.y*17);
                        if(natural)
                        {
                            // Sample at the root so the knee and tip bend together.
                            t=o.verge;
                            float seed=hash(v.normal.xz*43.71);
                            float vigour=tex2Dlod(_Albedo,float4(anchor*.141,0,4)).g-.378;
                            float2 radial=courseOffset(anchor);
                            float across=length(radial);
                            float cut=nap(across);
                            float2 along=float2(-radial.y,radial.x)/max(.1,across);
                            float2 lean=p.xz-anchor;
                            float3 weather=courseWeather();
                            float weight=1-.17*weather.y-.48*weather.z;
                            // A gust bends the whole tuft. The shorter leaves stay stiffer,
                            // and the random flex and crosswind are fixed at the root.
                            float2 axis=courseWindDirection();
                            float2 windLean=axis*clamp(.35+.36*wave+.09*wind.z,.024,.69);
                            windLean+=float2(-axis.y,axis.x)*(.106*wind.z+.024*dot(wind.xy,axis));
                            windLean*=_SapporoWind.z;
                            float flex=(.93+.53*seed-.27*_Fill)*weight;
                            float mid=smoothstep(2,8,distanceXZ);
                            p.xz+=lean*(.12+.18*(1-t)+.23*mid+.18*seed);
                            p.xz+=p.y*(along*cut*.236+windLean*flex*t);
                            p.y*=(1-.25*_Fill+.25*seed)*clamp(1+vigour*2.3,.81,1.16);
                            p.y*=1-.16*dot(windLean,windLean)*flex*t;
                            float age=saturate(.32+seed+v.color.r-.54-2.1*vigour);
                            float3 tip=lerp(float3(.328,.593,.219),float3(.724,.704,.337),age);
                            tip*=.975+(.07*wave+.053*wind.z)*_SapporoWind.z-.059*_Fill+.054*cut;
                            // The exposed tip catches skylight. Soften dark roots as the
                            // geometry thins out, matching the colour of the mown surface.
                            float3 root=lerp(float3(.112,.216,.079),float3(.191,.32,.119),mid);
                            float3 field=lerp(float3(.229,.396,.152),float3(.423,.538,.216),age);
                            o.tint=lerp(field,lerp(root,tip,t*(1.29-.29*t)),fade*(1-.26*mid));
                            o.verge=t*fade;
                            if(weather.z>0)
                            {
                                // Grass in the cleared raceway pokes through a much thinner crust.
                                float crust=grade<0?.16:.82;
                                p.y*=1-weather.z*(.11+.54*crust);
                                o.tint=lerp(o.tint,o.tint*float3(1.24,.88,.96),weather.z);
                                o.tint=snowLayer(o.tint,crust*(.58+.51*t)+.19*seed,seed,.48+.43*t);
                            }
                            o.tint*=1-weather.y*(.22-.109*t);
                        }
                        else
                        {
                            p.xz+=p.y*float2(gust,.043*wind.y);
                            p.xz+=(p.xz-anchor)*.52;
                            p.y*=1.135-.39*_Fill;
                            o.tint=lerp(float3(.135,.371,.228),float3(.632,.815,.311),t)*(.9+.119*wave+.144*wind.z-.038*_Fill);
                        }
                    }
                    p.y=height-.003+p.y*fade;
                    if(height< -1 || fade<=0) p.y=-9;
                }
                else p.y+=.0025;
                o.world=p;
                o.pos=UnityObjectToClipPos(float4(p,1));
                return o;
            }
            float visibility(float3 w,float fade)
            {
                float2 q=w.xz+w.y*float2(.62,.44);
                float2 uv=(q-_Eye.xy)/96;
                float blend=smoothstep(.34,.49,max(abs(uv.x),abs(uv.y)));
                float gap=tex2Dlod(_Shade,float4((q+float2(60,32))/1024+.5,0,0)).r-w.y;
                float farOcc=smoothstep(.19,.48,gap)*(1-fade*smoothstep(.19,1.2,gap));
                float occ=0;
                if(blend<1)
                {
                    [unroll] for(int a=-1;a<=1;a++)
                    [unroll] for(int b=-1;b<=1;b++)
                    {
                        float h=tex2Dlod(_Near,float4(.5+uv+float2(a,b)/2048,0,0)).r;
                        occ+=smoothstep(.047,.155,h-w.y)*(1-fade*smoothstep(.096,.72,h-w.y));
                    }
                }
                return 1-lerp(occ/9,farOcc,blend)*.55*_Sun;
            }
            float4 frag(Data i):SV_Target
            {
                float2 p=i.world.xz;
                // Perspective interpolation can leave an integer ID one ULP off.
                float k=round(i.kind);
                float dist=length(_WorldSpaceCameraPos-i.world);
                float3 sun=courseSun();
                float lit=visibility(i.world,retireNoonShadow(sun));
                float3 weather=courseWeather();
                // The shadow atlas still supplies contact detail under grass,
                // but the DXR pass already shades the direct sun.
                lit=lerp(lit,1,.73*_DxrSun*(1-smoothstep(940,1350,dist)));
                lit=lerp(lit,1,.59*weather.x);
                float3 light=lerp(float3(.72,.81,.91),float3(1.02,1,.97),_Sun)*lit;
                if(k>7.5)
                {
                    clip(i.world.y+1);
                    if(_Summer>.5 && _SapporoNatural>.5)
                    {
                        // The mesh stores its anchor in NORMAL. Recover the bent ribbon's
                        // actual two-sided normal here, only on visible grass fragments.
                        float3 face=cross(ddx(i.world),ddy(i.world));
                        face*=rsqrt(max(1e-18,dot(face,face)));
                        float3 view=(_WorldSpaceCameraPos-i.world)/max(.01,dist);
                        float facing=abs(dot(face,sun));
                        float back=saturate(dot(view,-sun)+.36*sun.y);
                        float thin=smoothstep(.06,.92,i.verge);
                        float direct=_Sun*(1-.83*weather.x)*(1-_SapporoTime.z);
                        float transmit=thin*back*back*(.42+.94*facing);
                        float rim=thin*(1-abs(dot(face,view)));
                        float closeUp=1-smoothstep(3,10,dist);
                        i.tint*=1+direct*closeUp*(facing-.43)*.235;
                        i.tint+=float3(.052,.051,.018)*thin*thin*(1-.58*weather.z);
                        i.tint+=direct*(transmit*float3(.204,.154,.045)+.055*rim*closeUp);
                        i.tint+=weather.y*rim*rim*float3(.078,.091,.109)*closeUp;
                    }
                    return float4(i.tint*light,1);
                }
                float3 col=0;
                float alpha=.75;
                float2 link=courseOffset(p);
                float across=length(link);
                float2 q=p*.033;
                float n=tex2D(_Albedo,q).g-.41;
                float2 uv=p*.54;
                float3 bump=tex2D(_Bump,uv).xyz*2-1;
                float3 turf=tex2D(_Albedo,uv).rgb;
                float3 soil=tex2D(_Soil,p*.35).rgb;
                float grass=turf.g-.41;
                float sand=soil.g-.39;
                float pixel=length(fwidth(p));
                float2 wetSlope=0;
                float rutDepth=0;
                if(k==1 || k==3 || k==6 && i.verge>0)
                {
                    float axis=k==1?across:dot(p,float2(.874,.486));
                    float edge=saturate(1-24*pixel);
                    float bands=clamp(2.1*sin(axis*1.12+.26*n),-1,1);
                    float detail=hash(floor(p*float2(130,220)))*.30*edge;
                    float grain=grass*1.58+dot(bump.xy,float2(.14,.09))+detail;
                    col=lerp(float3(.274,.441,.124),float3(.34,.49,.189),saturate(.5+n*3.8));
                    col*=max(.18,1+grain+1.31*n+bands*(k==1?.068:.044));
                    if(k==1) col*=float3(.92,1.02,.96);
                    alpha=.89;
                    if(_Summer>.5)
                    {
                        float gust=breeze(p);
                        float variation=SimplexNoise(p*.027)+.31*SimplexNoise(p*.17)+.14*SimplexNoise(p*.97);
                        if(_SapporoNatural>.5)
                        {
                            // Break up repeats of the scanned sward with a second, rotated sample.
                            float2 rotated=float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y);
                            float3 clumps=tex2D(_Albedo,rotated*.141).rgb;
                            float density=tex2D(_Albedo,p*.141).g-.378;
                            // Opposite passes lean in opposite directions. The stripes reverse
                            // as the viewer moves to the other end of the straight.
                            float2 along=k==1?float2(-link.y,link.x)/max(.1,across):float2(-.486,.874);
                            float2 view=(_WorldSpaceCameraPos.xz-p)/max(.01,dist);
                            float cut=nap(axis+.055*variation+.27*density);
                            float stripe=cut*(k==1?1:.41)*(1-smoothstep(.39,1.61,fwidth(axis)));
                            float mow=stripe*(.043+.154*dot(view,along));

                            // Broad tufts bridge individual ribbons and the continuous lawn.
                            // Inverse-rotate the filtered normal into the XZ plane. The grass
                            // moves by changing the lay of the leaves, never sliding the UVs.
                            float2 tuftUV=rotated*.057+float2(.2,.73);
                            float2 tuft=tex2D(_Bump,tuftUV).xy*2-1;
                            tuft=float2(.8*tuft.x+.6*tuft.y,.8*tuft.y-.6*tuft.x);
                            float cluster=tex2D(_Albedo,tuftUV).g-.378;
                            float straw=saturate(.30+.238*variation+2.4*(clumps.r-clumps.g-.053)-2.1*density-1.72*cluster);
                            col=lerp(float3(.172,.365,.145),float3(.503,.594,.249),straw);
                            gust*=_SapporoWind.z;
                            float2 lay=.13*stripe*along+.143*courseWindDirection()*gust*(1-.49*weather.z);
                            float2 slope=.58*bump.xy+.57*tuft-lay;
                            float3 relief=normalize(float3(slope.x,max(.49,bump.z),slope.y));
                            wetSlope=relief.xz;
                            float diffuse=dot(relief,sun)-sun.y;
                            float3 mottling=.97*(turf-float3(.431,.378,.243))+.73*(clumps-.38);
                            float pile=tex2D(_Bump,rotated*1.62).x-.5;
                            float back=pow(saturate(dot(-view,sun.xz)),4);
                            float sheen=dot(view,view)*(.021+.067*pile)+back*(.093+.053*stripe)*(1-weather.x)*(1-_SapporoTime.z);
                            float fibre=1.67*cluster+.19*dot(tuft,view)+.63*pile;
                            // Keep the average brightness independent of solar elevation.
                            // Only the surface relief and the direction of the nap respond here.
                            col*=max(.4,1+mottling+fibre+.47*diffuse+mow+.041*gust+sheen);
                            col*=lerp(.855,1,smoothstep(2,10,dist));
                        }
                        else
                        {
                            float bright=saturate(.52+variation*.178+.062*gust+bands*.087);
                            float3 green=lerp(float3(.113,.454,.294),float3(.614,.781,.169),bright);
                            col=green*max(.46,1+grain*.81+n*.59+.023*gust);
                            col+=float3(.036,.023,.004)*smoothstep(.33,.95,gust);
                        }
                        alpha=.977;
                    }
                    if(k==6) alpha*=smoothstep(.16,.31,i.verge);
                }
                else if(k==2)
                {
                    float2 normal=tex2D(_SoilBump,p*.35).xy*2-1;
                    float comb=sin(across*72+1.67*n)*saturate(1-16*pixel);
                    float wheel=saturate(1-abs(frac(across*.48)-.5)*13);
                    col=float3(.62,.526,.407)*max(.27,1+sand*2.67+dot(normal,float2(.24,.2))+
                        comb*.08+.48*n-wheel*.064*saturate(1-pixel*2));
                    alpha=.90;
                    if(_Summer>.5 && _SapporoNatural>.5)
                    {
                        float3 layer=tex2D(_Soil,float2(-p.y,p.x)*.093).rgb;
                        // Two tracks per maintenance pass, with a compressed bed and
                        // displaced sand on each shoulder. All dimensions are in metres.
                        float drift=SimplexNoise(p*.072);
                        float bed=layer.g-.388;
                        float lane=across+.088*drift+.23*bed+.079*sand;
                        float width=max(.0001,fwidth(across));
                        float pair=(frac(lane/3.83+.5)-.5)*3.83;
                        float tyre=abs(pair)-.84;
                        float d=abs(tyre);
                        float wear=saturate(.62+5.8*bed+.41*drift);
                        float tracks=wear*(1-smoothstep(.056,.31,width));
                        float rut=tracks*(1-smoothstep(.051,.154+.38*width,d));
                        float lip=tracks*(1-smoothstep(.012,.063+.31*width,abs(d-.149)));
                        float slope=sign(pair*tyre)*tracks*(smoothstep(.055,.121,d)-smoothstep(.121,.166,d));
                        // Interrupted rake grooves and two raised shoulders. Filter the
                        // grooves across the lane so they stay legible on a long straight.
                        float phase=lane*72+1.12*n;
                        float teeth=(1-smoothstep(.009,.042,width))*(1-rut)*saturate(.74+6*bed-3*sand);
                        float groove=sin(phase);
                        float2 radial=link/max(across,.1);
                        // Keep grain relief local and filter it through the normal map's mip chain.
                        float2 grainUV=float2(.8*p.x-.6*p.y,.6*p.x+.8*p.y)*1.28+float2(.29,.47);
                        float2 grit=tex2D(_SoilBump,grainUV).xy*2-1;
                        grit=float2(.8*grit.x+.6*grit.y,.8*grit.y-.6*grit.x);
                        float grain=tex2D(_Soil,grainUV).g-.388;
                        float loose=1+.39*lip-.65*rut;
                        float2 tilt=(normal+.76*grit)*loose-radial*(.432*slope+.19*cos(phase)*teeth);
                        float3 relief=normalize(float3(tilt.x,1,tilt.y));
                        wetSlope=relief.xz;
                        rutDepth=rut;
                        float diffuse=dot(relief,sun)-sun.y;
                        float clods=0;
                        [branch] if(pixel<.011) clods=looseSand(p,pixel,sun.xz);
                        float3 earth=lerp(soil,layer,.32)*float3(1.31,1.245,1.176);
                        earth*=1+.105*lip-.197*rut+.061*groove*teeth;
                        // Fine sand in the wheel beds retains water before puddles form.
                        float damp=saturate(.28+.6*rut-.34*drift-4*bed-.19*lip);
                        earth*=1-weather.y*damp*float3(.26,.22,.16);
                        col=earth*max(.31,1+.86*diffuse+(1.87*grain+clods)*loose+.111*drift+.69*bed);
                        alpha=.97;
                    }
                    else if(_Summer>.5) col=lerp(col,col*float3(1.15,1.038,.94),.86);
                }
                else if(k==4)
                {
                    float2 grid=p*2.74;
                    float2 block=floor(grid),f=frac(grid);
                    if(frac(.5*(block.x+block.y))>.1) f=f.yx;
                    float tone=hash(block+float2(.41*floor(2*f.y),0));
                    f.y=frac(f.y*2);
                    float2 rim=min(f,1-f)*float2(1,.5);
                    float joint=(1-smoothstep(.003,.023+pixel,min(rim.x,rim.y)))*saturate(1-pixel*5);
                    col=float3(.655,.501,.384)*(1+.33*tone*saturate(1-3*pixel)+sand*1.64-joint*.35);
                    alpha=.79;
                }
                else if(k==5)
                {
                    col=float3(.63,.538,.429)*(1+sand*1.94+n*.32);
                    alpha=.52;
                }
                else
                {
                    // Preserve painted lines, emblems, ground cover and access lanes.
                    col=float3(.51,.495,.448)*(1+sand*1.95);
                    alpha=k==7?.07:.19;
                }
                // Course colours are replaced here, never added to the stock snow atlas.
                // Keep the painted finish apron and the original access markings visible.
                if((weather.y>0 || weather.z>0) && k!=7 && (k!=6 || i.verge>0))
                {
                    bool lawn=k==1 || k==3 || k==6;
                    float patch=SimplexNoise(p*.172)+.41*SimplexNoise(p*1.63)*(1-smoothstep(.12,.43,pixel));
                    float open=skyOpening(i.world);
                    float3 view=(_WorldSpaceCameraPos-i.world)/max(.01,dist);
                    if(weather.y>0)
                    {
                        float basin=.34*patch-2.4*sand+.53*rutDepth;
                        float pool=lawn?0:smoothstep(.12,.43,basin)*open;
                        float3 normal=normalize(float3(wetSlope.x,1,wetSlope.y));
                        col=rainFilm(col,normal,view,open*(lawn?.79:1),pool,p);
                    }
                    if(weather.z>0)
                    {
                        // The plough leaves low ridges between passes. Preserve the dirt and
                        // turf colour in the swept lanes and pack the grass beside the rail.
                        float ridge=abs(frac((across+.09*patch)/3.83)-.5);
                        float bank=(1-smoothstep(.026,.092+.07*pixel,ridge))*(1-smoothstep(.29,.92,pixel));
                        float grain=lawn?grass:sand;
                        // Wind lays broad streaks along each cleared strip.
                        // Retain the smaller depressions as the camera approaches.
                        float drift=SimplexNoise(float2(.043*dot(p,float2(.91,.41)),across*.429)+patch*.137);
                        float powder=SimplexNoise(p*float2(.085,.041))*.21+patch*.115+grain*2.7;
                        float cover=lawn?.91+.36*powder:.415+.46*powder;
                        if(k==1 || k==2)
                        {
                            float sweeping=powder+.24*drift+.073*sin(across*3.28+patch*.39);
                            cover=(.32+.32*sweeping+.21*bank)*(1-.73*rutDepth);
                        }
                        if(lawn) col=lerp(col,col*float3(1.24,.88,.96),weather.z);
                        col=snowLayer(col,cover*open,powder,.92);
                    }
                }
                return float4(saturate(col*light),alpha);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="CourseGrade" }
            ZTest Always ZWrite Off
            CGPROGRAM
            #pragma vertex gradeVert
            #pragma fragment gradeFrag
            struct Out {float4 pos:SV_POSITION;float h:TEXCOORD0; float margin:TEXCOORD1;};
            Out gradeVert(float4 vertex:POSITION,float2 t:TEXCOORD0)
            {
                Out o;
                o.pos=float4(mapUV(vertex.xz)*2-1,.5,1);
                #if UNITY_UV_STARTS_AT_TOP
                o.pos.y=-o.pos.y;
                #endif
                o.margin=t.x==6?t.y:1;
                // The signed RHalf atlas stores the raceway flag in the sign of
                // the biased grade. The same atlas survives weather changes.
                o.h=t.x==1 ? -(vertex.y+2) : t.x==3 || t.x==6 ? vertex.y+2:0;
                return o;
            }
            float gradeFrag(Out i):SV_Target{return i.margin>.31?i.h:0;}
            ENDCG
        }
    }
}
