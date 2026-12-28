Shader "Course/ChukyoHouse" {
    SubShader {
        Tags { "Queue"="Geometry+5" "RenderType"="Opaque" }
        Pass {
            ZWrite On ZTest LEqual Cull Off
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SapporoStudy/Cycle.hlsl"
            #include "SapporoStudy/Wind.hlsl"

            float4 _HouseOrigin;
            float4 _Building; // wall axis XZ, soffit height, lodge
            struct Input { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
            struct Varying { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR; };
            Varying vert(Input i){
                Varying o;
                o.w=mul(unity_ObjectToWorld,i.p).xyz;
                o.p=UnityObjectToClipPos(i.p);
                o.n=UnityObjectToWorldNormal(i.n);
                o.c=i.c;
                return o;
            }
            float seed(float2 q){
                float3 a=frac(q.xyx*float3(.1031,.1123,.1136));
                a+=dot(a,a.yzx+31.32);
                return frac((a.x+a.y)*a.z);
            }
            float noise2(float2 p){
                float2 i=floor(p),u=frac(p);
                u=u*u*(3.-2.*u);
                return lerp(lerp(seed(i),seed(i+float2(1,0)),u.x),
                            lerp(seed(i+float2(0,1)),seed(i+1),u.x),u.y);
            }
            float joint(float d,float blur,float r){
                return 1-smoothstep(r,r+blur,.5-abs(frac(d)-.5));
            }
            float4 frag(Varying i):SV_Target {
                float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w);
                if(dot(n,v)<0)n=-n;
                float3 sun=courseSun();
                float2 x=_Building.xy,z=float2(-x.y,x.x);
                float2 plan=float2(dot(x,i.w.xz),dot(z,i.w.xz));
                float along=abs(dot(n.xz,x))>.68?plan.y:plan.x;
                float2 q=abs(n.y)>.72?plan:float2(along,i.w.y);
                float footprint=max(.00015,max(length(ddx(q)),length(ddy(q))));
                float close=1-smoothstep(.024,.13,footprint);
                float fine=1-smoothstep(.002,.019,footprint);
                float kind=round(i.c.a*255.);
                float wet=courseWetness(),cloud=_SapporoWeather.x,night=_SapporoTime.z;
                float rain=wet*saturate(.17+max(0,n.y)*.83);
                float3 c=i.c.rgb;
                float3 H=normalize(sun+v);
                float facing=saturate(dot(n,v)),nh=saturate(dot(n,H));
                float macro=noise2(q*1.173)-.5;
                float grain=(seed(floor(q*198))-.5)*fine;
                float eave=saturate((_Building.z-i.w.y)*1.51);
                float wall=(1-smoothstep(.47,.94,abs(n.y)))*step(i.w.y,_Building.z+.001);
                float ao=lerp(1,.69+.31*smoothstep(0,1,eave),wall);
                ao*=.68+.32*smoothstep(.05,.70,i.w.y);
                float expSun=1-.45*cloud;
                float lit=.74+.205*saturate(dot(n,sun))*expSun+.108*max(0,n.y);
                lit*=lerp(1,.69,saturate(-n.y));
                float3 spec=0;
                if(kind==1||kind==7){
                    // Lime render and sand-cast footings. Damp marks and
                    // fine aggregate use separate spatial frequencies.
                    float runoff=noise2(q*float2(11.9,.64))-.5;
                    float pores=noise2(q*41.)-.5;
                    float stains=runoff*(1-smoothstep(0,1.24,i.w.y))+.47*macro;
                    c*=1+.054*macro+.07*stains+.12*grain+.086*pores*close;
                    if(kind==7){
                        c*=.97+.088*stains+.17*grain;
                        c*=1-.19*joint(q.x*.86,footprint*.82,.002)*close;
                    }
                    c*=1-.08*rain;
                }else if(kind==2){
                    float flex=noise2(q*float2(3.81,1.84));
                    float w=sin(q.x*77+flex*4.9);
                    float vein=noise2(q*float2(80.,7.6)+flex*2.1);
                    c*=1+.092*macro+close*(.044*w+.188*(vein-.5))+.08*grain;
                    spec=.046*pow(nh,16.);
                }else if(kind==3||kind==4||kind==9){
                    float rib=close*joint(q.x*5.86,footprint*5.1,.032);
                    float edge=close*joint(q.x*5.86+.062,footprint*5.1,.022);
                    if(kind==9)c*=1-.195*rib+.088*edge+.062*macro;
                    if(kind==4){
                        float patina=noise2(q*float2(17.21,.75))-.5;
                        c*=1+.092*macro+close*(.075*patina+.05*grain);
                        if(_Building.w>.5&&abs(n.y)<.89){
                            float seam=joint(q.x*2.34+.5*floor((q.y-3.1)/.174),footprint*2.17,.011);
                            c*=1-.22*seam*close;
                        }
                    }
                    float edgeLight=pow(1-facing,3.2);
                    spec=(.108+.132*wet)*pow(nh,kind==3?44.:26.)*expSun;
                    spec+=float3(.076,.1,.11)*edgeLight;
                    c*=1-.095*rain+.045*grain;
                }else if(kind==5){
                    // The tint comes from a second layer behind the pane.
                    // Its parallax opposes the reflected treeline.
                    float2 uv=i.c.rg;
                    float variation=i.c.b;
                    float2 tangent=abs(dot(n.xz,x))>.68?z:x;
                    float2 eye=float2(dot(v.xz,tangent),v.y)/max(facing,.37);
                    float2 fabric=uv-eye*float2(.134,.16);
                    float folds=sin(fabric.x*49.+variation*9.+fabric.y*.78);
                    float edge=.105+.23*variation+.023*sin(fabric.y*3.7+variation*5.);
                    float drape=smoothstep(.47-edge,.52-edge,abs(fabric.x-.5));
                    float blinds=smoothstep(.92-.55*variation,.95-.55*variation,fabric.y);
                    float louvers=.5+.5*sin(fabric.y*94.);
                    float3 lining=lerp(float3(.165,.258,.301),float3(.419,.459,.433),
                                      drape*(.77+.21*folds));
                    lining=lerp(lining,float3(.435,.502,.518),blinds*(.5+.23*louvers*close));
                    float2 rimDist=min(uv,1.-uv);
                    float gasket=smoothstep(.012,.118,min(rimDist.x,rimDist.y));
                    float3 r=reflect(-v,n);
                    float2 skyline=q+float2(dot(r.xz,tangent),r.y)*13./max(.29,abs(dot(r,n)));
                    float2 skyPos=r.xz/(.58+abs(r.y));
                    float clouds=noise2(skyPos*5.21+courseDrift()*.002);
                    float grove=noise2(float2(skyline.x*.31,5.347));
                    float leaf=noise2(skyline*float2(2.67,3.03));
                    float treeLine=-.46+grove*3.14+.55*(leaf-.5);
                    float horizon=smoothstep(treeLine-.27,treeLine+.32,skyline.y);
                    float3 skyColour=lerp(float3(.747,.834,.855),float3(.368,.633,.827),
                                          saturate(.29+r.y*1.37+.47*(clouds-.5)));
                    skyColour=lerp(skyColour,float3(.584,.647,.679),cloud*.75);
                    float3 foliage=lerp(float3(.12,.214,.246),float3(.311,.432,.359),.59*grove+.41*leaf);
                    float3 reflection=lerp(foliage,skyColour,horizon);
                    float glint=1-smoothstep(.025,.107,abs(r.y+.11*dot(r.xz,tangent)-.081));
                    c=lerp(lining,reflection,.42+.4*pow(1-facing,2.13));
                    c=lerp(c,float3(.955,.746,.479),night*(.28+.38*variation));
                    c*=.77+.23*gasket;
                    c+=.052*glint*expSun;
                    float streak=noise2(q*float2(63.,7.)+float2(0,_SapporoWeather.w*.39));
                    c+=wet*.134*smoothstep(.72,.91,streak)*close;
                    spec=.39*pow(nh,82.)*expSun;
                    lit=.97;
                }else if(kind==6){
                    float2 b=q*float2(3.26,7.12);
                    b.x+=floor(b.y)*.5;
                    float grout=max(joint(b.x,footprint*3.26,.013),joint(b.y,footprint*7.12,.022));
                    c*=1+(.17*(seed(floor(b))-.5)-.25*grout)*close+.156*grain;
                }else if(kind==8){
                    c*=.86+night*.62;
                    lit=1;
                }else if(kind==10){
                    c*=1-.42*joint(q.y*10.1,footprint*8.93,.123)*close;
                }
                float2 localPlan=plan-float2(dot(x,_HouseOrigin.xy),dot(z,_HouseOrigin.xy));
                if(kind==11){
                    float2 d=localPlan*float2(.25,1./3.95);
                    float grid=max(joint(d.x,.25*footprint,.0015),joint(d.y,.26*footprint,.0015));
                    float rut=abs(abs(localPlan.y)-1.19);
                    float tracks=1-smoothstep(.047,.21,rut);
                    c*=1+.059*macro+.099*grain-.19*grid*close-.095*tracks;
                    float lane=abs(abs(localPlan.y)-2.49);
                    float marker=1-smoothstep(.051,.06+footprint,lane);
                    float bay=(1-smoothstep(.028,.037+footprint,abs(frac(localPlan.y/7.9)-.5)*7.9))*smoothstep(5.3,5.38,localPlan.x);
                    c=lerp(c,float3(.901,.72,.313),max(marker,bay)*(.81+.102*macro));
                    spec=.047*pow(nh,9.);
                }
                if(_Building.z>7.5&&kind!=8&&i.w.y<7.92){
                    float inside=smoothstep(-16.,-9.,localPlan.x)*(1-smoothstep(15.59,15.891,localPlan.x))*
                                 (1-smoothstep(35.34,35.56,abs(localPlan.y)));
                    float2 d=float2(abs(localPlan.x)-6.83,(frac(localPlan.y/7.852+.5)-.5)*7.852);
                    float pool=exp(-.077*dot(d,d))*(.14+.22*night);
                    c*=lerp(1.,.72+pool,inside);
                    lit=lerp(lit,.981,inside);
                }
                c=(c*lit+spec)*ao;
                float snow=_SapporoWeather.z*smoothstep(.55,.86,n.y);
                c=lerp(c,float3(.84,.88,.925),snow*(.87+.15*macro));
                c=lerp(c,float3(.58,.66,.70),.175*smoothstep(180.,2400.,distance(i.w,_WorldSpaceCameraPos)));
                return float4(c,1);
            }
            ENDCG
        }
    }
}
