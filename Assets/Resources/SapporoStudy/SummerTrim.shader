Shader "Course/SapporoSummerTrim"
{
    Properties { _Sky("Sky",2D)="white"{} _Style ("Style",Float)=0 _CloudNoise("Cloud noise",3D)="white"{} }
    SubShader
    {
        Tags { "Queue"="Geometry+10" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.5
            #include "UnityCG.cginc"
            #include "../../ThirdParty/Sapporo/SimplexNoise2D.hlsl"
            sampler2D _Sky;
            float _Style,_SapporoNatural;
            #include "WeatherSurface.hlsl"
            #include "BuildingFinish.hlsl"
            #include "ForecastSky.hlsl"
            struct Data {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float2 uv:TEXCOORD1;float3 n:TEXCOORD2;float canopy:TEXCOORD3;float3 tint:COLOR;};
            Data vert(appdata_full v)
            {
                Data o;
                o.uv=v.texcoord.xy;
                o.canopy=0;
                float3 p=v.vertex.xyz;
                o.n=v.normal;
                if(_Style==1)
                {
                    if(_SapporoNatural>.5)
                    {
                        // Pennants are modelled along +X. Recover each fixed hoist
                        // before rotating the free cloth towards the local wind.
                        float u=o.uv.x,span=3.42*u;
                        float2 pole=p.xz-float2(span,0);
                        float2 axis=courseWindDirection();
                        float2 side=float2(-axis.y,axis.x);
                        float gust=courseGust(pole);
                        float pull=saturate(_SapporoWind.z*(1.05+.68*gust));
                        float slack=1-pull;
                        float phase=span*3.21+.73*o.uv.y+pole.x*.24-courseSeconds()*5.27;
                        float ripple=sin(phase)+.37*sin(phase*1.96+o.uv.y*1.42);
                        float curl=.16*sin(phase*.49+.16*pole.x)+.23*gust;
                        float stretch=.94-.32*slack*slack-.047*ripple*ripple*u;
                        p.xz=pole+axis*(span*stretch)+side*u*(curl+.236*ripple*(.43+.57*pull));
                        p.y+=u*(.117*sin(phase+.69)+.065*gust-.14-.98*slack*slack-.12*courseWetness());
                    }
                    else
                    {
                        float s=p.x*3.4-courseSeconds()*4.6+p.y;
                        p.z+=o.uv.x*(sin(s)*.18+sin(1.48*s)*.054);
                        p.y+=o.uv.x*(.068*sin(s*.97)-.22);
                    }
                }
                if(_Style==2)
                {
                    // Evaluate canopy structure before deflection so the colour follows the leaves.
                    if(_SapporoNatural>.5)
                    {
                        o.canopy=SimplexNoise(p.xz*.69+float2(.42,-.31)*p.y);
                        p+=leafSway(p,o.uv.y);
                    }
                    else
                    {
                        float a=SimplexNoise(p.xz*.34-courseSeconds()*float2(.51,.18));
                        p.xz+=float2(.092,.044)*(a+.18*sin(dot(p,float3(3,7,4))+courseSeconds()*3))*saturate(.15*p.y);
                    }
                }
                o.world=p;
                o.pos=UnityObjectToClipPos(float4(p,1));
                // Collapse the new structure and extra glazing in the previous
                // summer treatment, including its depth contribution.
                if(_SapporoNatural<.5 && (_Style>=4 || (_Style==0 && v.color.a<.5)))
                    o.pos=float4(0,0,-1,1);
                o.tint=v.color.rgb;
                return o;
            }
            float aggregate(float2 p)
            {
                float3 q=frac(float3(p.x,p.y,p.x)*float3(.1031,.11369,.13787));
                q+=dot(q,q.yzx+19.19);
                return frac((q.x+q.y)*q.z)-.5;
            }
            // GGX with Schlick Fresnel and a wider lobe on unresolved edges.
            float sunHighlight(float3 n,float3 v,float3 light,float rough,float f0)
            {
                float3 h=(v+light)*rsqrt(max(.000001,dot(v+light,v+light)));
                float nl=saturate(dot(n,light)),nv=saturate(dot(n,v)),nh=saturate(dot(n,h));
                float alpha=rough*rough;
                float3 delta=fwidth(n);
                float a2=min(1,alpha*alpha+.24*dot(delta,delta));
                float d=1+nh*nh*(a2-1);
                float k=(rough+1)*(rough+1)*.125;
                float fresnel=lerp(f0,1,pow(1-saturate(dot(h,v)),5));
                float g=lerp(k,1,nl)*lerp(k,1,nv);
                return min(.72,fresnel*nl*a2/max(.000001,12.566*d*d*g));
            }
            float3 structure(Data i,float3 n,float3 v,float3 sun)
            {
                float3 base=i.tint;
                float3 axis=abs(n);
                float2 plane=axis.y>.72?i.world.xz:axis.x>.72?i.world.zy:i.world.xy;
                float size=length(fwidth(plane));
                float rough=.9;
                float3 weather=courseWeather();
                if(_Style==4)
                {
                    // Board joints with sub-pixel filtering, aggregate and faint
                    // vertical water staining on the precast cantilevers.
                    float coarse=SimplexNoise(plane*1.6);
                    float stain=SimplexNoise(plane*float2(5.2,.58));
                    float2 grain=SimplexNoiseGrad(plane*14.2).xy*(1-smoothstep(.009,.057,size));
                    float pores=aggregate(floor(plane*92))*saturate(1-62*size);
                    // Nine formwork panels in each 11.17 m bay. Recessed edges
                    // pick up the low sun on one side and shade the other.
                    float u=frac((plane.x+48.81)*(9/11.17)+.5)-.5;
                    float seam=abs(u);
                    float joint=trimStrip(seam,.009,fwidth(plane.x)*(9/11.17)+.008);
                    float lip=sign(u)*(1-smoothstep(.008,.029,seam))*saturate(1-size*23);
                    float3 across=axis.x>.72?float3(0,0,1):float3(1,0,0);
                    float3 along=axis.y>.72?float3(0,0,1):float3(0,1,0);
                    n=normalize(n-across*lip*.23+.012*(across*grain.x+along*grain.y));
                    float2 tie=float2(seam-.136,frac(plane.y*1.35)-.5);
                    float recess=(1-smoothstep(.011,.02+.35*size,length(tie)))*saturate(1-size*23);
                    // Slab UVs start at .04, with two metres per UV. Dirt accumulates
                    // at the base of risers while exposed nosings wear pale.
                    float edge=2*(i.uv.y-.04);
                    float foot=(1-smoothstep(0,.15,edge))*(1-axis.y);
                    float nose=trimStrip(edge,.026,fwidth(edge)+.017)*saturate(n.y);
                    float runoff=smoothstep(.15,.79,stain+.18*coarse)*(1-axis.y);
                    float board=aggregate(float2(floor((plane.x+48.81)*(9/11.17)),floor(i.world.y/6+.5)));
                    base*=.992+.069*coarse+.074*board+.24*pores-.37*joint-.31*recess*(1-axis.y)+.108*nose;
                    base*=1-float3(.105,.117,.128)*runoff-.209*foot;
                    rough=clamp(.83+.095*coarse+.08*pores-.13*nose+.089*joint,.63,.96);
                }
                if(_Style==5)
                {
                    // Vertical extrusions have a different grain direction
                    // from the sill flashing. Preserve the dark rubber reveals.
                    float bay=abs(frac((i.world.x+48.81)/2.234+.5)-.5)*2.234;
                    bool upright=bay<.098 && axis.y<.25;
                    float brush=brushedAlloy(upright?plane:plane.yx,upright?fwidth(plane):fwidth(plane.yx));
                    float bright=smoothstep(.29,.72,base.g);
                    float edge=trimStrip(2*(i.uv.y-.04),.009,2*fwidth(i.uv.y)+.008);
                    float bevel=trimStrip(bay-.027,.007,fwidth(i.world.x)+.008);
                    float wear=bright*(upright?bevel:edge);
                    rough=clamp(.43-.13*bright+.119*brush-.068*wear,.22,.52);
                    float3 refl=reflect(-v,n);
                    float3 env=lerp(float3(.25,.319,.23),surfaceSky(refl,weather.x),smoothstep(-.16,.23,refl.y));
                    env+=.22*exp2(-abs(refl.y)*11)*(1-.73*_SapporoTime.z);
                    float rim=pow(1-saturate(dot(n,v)),4);
                    base=lerp(base*(1+.15*brush),env,.073+.23*bright+.37*rim);
                    base+=wear*(.19+.34*rim)*(1-.59*weather.x);
                }
                if(_Style==6) rough=.49;
                float diffuse=saturate(dot(n,sun));
                float spec=sunHighlight(n,v,sun,rough,_Style==5?.26:.04);
                float3 fill=lerp(float3(.43,.445,.45),float3(.73,.79,.86),n.y*.5+.5);
                float opening=saturate((166-i.world.z)*.085);
                float3 lit=fill*lerp(.72,1,opening)+float3(.31,.28,.23)*diffuse;
                lit=lerp(lit,fill*(1+.11*opening),weather.x*.64);
                float3 col=base*lit+.59*spec*(1-.83*weather.x)*(1-.77*_SapporoTime.z);
                if(weather.y>0 || weather.z>0)
                {
                    float exposure=skyOpening(i.world);
                    if(weather.y>0)
                        col=rainFilm(col,n,v,.78*exposure,0,i.world.xz);
                    if(weather.z>0)
                    {
                        float drift=SimplexNoise(plane*2.98);
                        float cap=smoothstep(.29,.88,n.y+.19*drift);
                        col=snowLayer(col,.79*cap*exposure,drift,.68+.32*opening);
                    }
                }
                return col;
            }
            float4 frag(Data i):SV_Target
            {
                float3 l=courseSun();
                float3 v=normalize(_WorldSpaceCameraPos-i.world);
                float3 n=normalize(i.n);
                if(dot(v,n)<0)n=-n;
                float3 col=i.tint;
                float3 weather=courseWeather();
                if(_Style>=4) return float4(structure(i,n,v,l),1);
                if(_Style==0)
                {
                    float3 drops=0;
                    if(_SapporoNatural>.5)
                    {
                        // Small changes of slope from pane to pane break up the sky reflection.
                        float2 bow=(i.uv-.5)*.034;
                        bow+=float2(.14,-.062)*(i.tint.g-.27);
                        bow.x+=.0036*sin(i.world.y*3.2+i.tint.g*58);
                        n=normalize(n+float3(bow,0));
                        if(_SapporoWeather.y>0)
                        {
                            drops=glassDrops(i.world.xy)*_SapporoWeather.y*(.47+.53*skyOpening(i.world));
                            n=normalize(n+float3(drops.xy,0));
                        }
                    }
                    float3 ray=reflect(-v,n);
                    float2 uv=float2(atan2(ray.x,ray.z)*.15915494+.5+(_SapporoNatural>.5?0:_Time.y*.00028),asin(saturate(ray.y))*.63662);
                    float3 clouds=tex2Dlod(_Sky,float4(uv,0,0)).rgb;
                    float fresnel=1-saturate(dot(n,v));
                    if(_SapporoNatural>.5)
                    {
                        clouds=forecastSky(ray,clouds,i.world);
                        float3 reflected=lerp(float3(.255,.343,.226),clouds,smoothstep(-.09,.065,ray.y));
                        float2 edge=min(i.uv,1-i.uv);
                        float perimeter=min(edge.x,edge.y);
                        float width=length(fwidth(i.uv));
                        float seal=smoothstep(.004,.021+width*.22,perimeter);
                        float spacer=(1-smoothstep(.001,.005+width*.34,abs(perimeter-.018)))/(1+width*89);
                        float overhang=smoothstep(.68,.99,i.uv.y);
                        // The entrance and office panes have different heights.
                        // Recover metres per unit UV on each planar quad.
                        float height=fwidth(i.world.y)/max(1e-6,fwidth(i.uv.y));
                        float2 slope=-v.xy/max(.12,abs(v.z));
                        float2 bay=float2(-48.81,11.17);
                        if(i.world.y<6 && i.world.x>85 && i.world.z<161) bay=float2(86.22,7.18);
                        if(abs(i.world.z-154.29)<.1) bay=float2(85.23,6.89);
                        float3 inside=roomBehindGlass(i.world.xy,slope,i.uv.y*height,height,bay,
                            i.tint*float3(1.39,1.04,.9))*(1-.39*overhang);
                        // Blue solar-control glass reflects bright sky even under the canopy.
                        reflected*=float3(.795,.989,1.133);
                        float f=lerp(.368+.072*weather.y+.83*(i.tint.g-.27),1,pow(fresnel,5));
                        col=sqrt(lerp(inside*inside,reflected*reflected,f));
                        col+=sunHighlight(n,v,l,.124,.05)*(1-.96*weather.x)*(1-.88*_SapporoTime.z);
                        col*=lerp(.48,1,seal)*(1-.22*overhang);
                        col+=float3(.132,.159,.168)*spacer;
                        col+=drops.z*float3(.55,.64,.69)-drops.y;
                        if(weather.z>0)
                        {
                            float drift=SimplexNoise(i.world.xy*3.2);
                            float frost=1-smoothstep(.003,.036+.017*drift,i.uv.y);
                            col=snowLayer(col,frost*.44,drift,.64);
                        }
                    }
                    else
                    {
                        float3 mirror=lerp(float3(.102,.245,.264),clouds*float3(.7,.94,1),smoothstep(-.045,.06,ray.y));
                        col=lerp(i.tint,mirror,.39+.49*fresnel);
                        col+=.073*smoothstep(.64,.71,frac(i.world.x*.074-i.world.y*.121));
                    }
                }
                if(_Style==1)
                {
                    float2 uv=i.uv;
                    float a=abs(uv.y-.5);
                    float t=abs(uv.x-.54+uv.y*.185);
                    float shape=min(abs(t-.089),abs(t-.185));
                    float pattern=max(1-smoothstep(.015,.022,shape),smoothstep(.442,.462,a));
                    col=lerp(i.tint,float3(1,.975,.83),pattern);
                    if(_SapporoNatural>.5)
                    {
                        float3 fold=normalize(cross(ddy(i.world),ddx(i.world)));
                        col*=lerp(.69+.34*abs(dot(fold,l)),.827,weather.x)*(1-.16*weather.y);
                    }
                    else col*=.86+.18*sin(i.world.x*3.4-_Time.y*4.6+i.world.y);
                }
                if(_Style==2)
                {
                    if(_SapporoNatural>.5)
                    {
                        // Keep front lighting independent of camera pitch. Thin leaves transmit sun.
                        float face=dot(normalize(i.n),l);
                        float openSky=saturate(.19+.68*smoothstep(3.5,9.5,i.world.y)+.32*i.canopy);
                        float sun=openSky*(.18+.82*saturate(face));
                        float back=pow(saturate(dot(-v,l)),3)*openSky*(.4+.6*saturate(-face));
                        sun=lerp(sun,.51*openSky,weather.x*.69);
                        back*=1-.72*weather.x;
                        // Preserve the leaf-local signed width and root-to-tip
                        // coordinates. Fade the vein detail before it aliases.
                        float width=abs(i.uv.x);
                        float pixel=length(fwidth(i.uv));
                        float midrib=1-smoothstep(.014,.04+pixel,width);
                        float side=abs(frac(8*(i.uv.y-.26*width)+.5)-.5);
                        float vein=(midrib+.42*(1-smoothstep(.03,.09+pixel*3,side)))*saturate(1-5*pixel);
                        float thin=saturate(.25+i.uv.y*.61+width*.33);
                        float3 shaded=i.tint*float3(.405,.595,.635);
                        float3 lit=i.tint*float3(1.075,1,.712);
                        col=lerp(shaded,lit,sun)*(.83+.23*thin);
                        col+=i.tint*float3(.52,.368,.064)*back*thin;
                        col+=float3(.128,.105,.045)*vein*(.4+.6*openSky);
                        col+=.065*sun*pow(saturate(dot(n,normalize(v+l))),16);
                        if(weather.y>0)
                            col=rainFilm(col,n,v,.34+.46*openSky,0,i.world.xz);
                        if(weather.z>0)
                        {
                            // Canopy follows each branch before wind deformation.
                            float cap=smoothstep(.17,.87,normalize(i.n).y+.31*i.canopy);
                            float cover=cap*(.24+.59*openSky)*(.78+.22*thin);
                            col*=lerp(1,float3(1.14,.83,.89),weather.z);
                            col=snowLayer(col,cover,i.canopy,.32+.64*openSky);
                        }
                    }
                    else
                    {
                        float f=dot(n,l);
                        float height=smoothstep(2,10,i.world.y);
                        float lit=.26+.25*height+.49*smoothstep(-.49,.62,f);
                        col*=lerp(float3(.31,.64,.85),float3(1.3,1.14,.71),lit);
                        col+=float3(.183,.24,.038)*height*saturate(dot(l,-v));
                    }
                }
                return float4(col,1);
            }
            ENDCG
        }
    }
}
