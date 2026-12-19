Shader "Course/SapporoSummerTrim"
{
    Properties { _Sky("Sky",2D)="white"{} _Style ("Style",Float)=0 }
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
                    float s=p.x*3.4-_Time.y*4.6+p.y;
                    p.z+=o.uv.x*(sin(s)*.18+sin(1.48*s)*.054);
                    p.y+=o.uv.x*(.068*sin(s*.97)-.22);
                }
                if(_Style==2)
                {
                    float a=SimplexNoise(p.xz*.34-_Time.y*float2(.51,.18));
                    // Evaluate canopy structure before deflection so the colour follows the leaves.
                    if(_SapporoNatural>.5)
                    {
                        o.canopy=SimplexNoise(p.xz*.69+float2(.42,-.31)*p.y);
                        p.y+=.017*o.uv.y*sin(p.x*4.65+p.z*7.3+_Time.y*3.28);
                    }
                    p.xz+=float2(.092,.044)*(a+.18*sin(dot(p,float3(3,7,4))+_Time.y*3))*saturate(.15*p.y);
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
            float3 structure(Data i,float3 n,float3 v,float3 sun)
            {
                float3 base=i.tint;
                float3 axis=abs(n);
                float2 plane=axis.y>.72?i.world.xz:axis.x>.72?i.world.zy:i.world.xy;
                float size=length(fwidth(plane));
                float rough=.9;
                if(_Style==4)
                {
                    // Board joints with sub-pixel filtering, aggregate and faint
                    // vertical water staining on the precast cantilevers.
                    float coarse=SimplexNoise(plane*1.6);
                    float stain=SimplexNoise(plane*float2(5.2,.58));
                    float pores=aggregate(floor(plane*92))*saturate(1-62*size);
                    float seam=abs(frac((plane.x+48.81)*.80573+.5)-.5);
                    float joint=(1-smoothstep(.002,.009+size*.5,seam))*saturate(1-5*size);
                    base*=.98+.043*coarse+.034*stain+.22*pores-.18*joint;
                }
                if(_Style==5)
                {
                    rough=.29;
                    float3 refl=reflect(-v,n);
                    float3 env=lerp(float3(.29,.35,.24),float3(.79,.88,.99),smoothstep(-.18,.31,refl.y));
                    float rim=pow(1-saturate(dot(n,v)),4);
                    base=lerp(base,env,.074+.39*rim);
                }
                if(_Style==6) rough=.49;
                float diffuse=saturate(dot(n,sun));
                float spec=pow(saturate(dot(n,normalize(sun+v))),lerp(145,6,rough));
                float3 fill=lerp(float3(.43,.445,.45),float3(.73,.79,.86),n.y*.5+.5);
                float opening=saturate((166-i.world.z)*.085);
                float3 lit=fill*lerp(.72,1,opening)+float3(.31,.28,.23)*diffuse;
                return base*lit+.42*spec*(1-rough);
            }
            float4 frag(Data i):SV_Target
            {
                float3 l=normalize(float3(-.62,1,-.44));
                float3 v=normalize(_WorldSpaceCameraPos-i.world);
                float3 n=normalize(i.n);
                if(dot(v,n)<0)n=-n;
                float3 col=i.tint;
                if(_Style>=4) return float4(structure(i,n,v,l),1);
                if(_Style==0)
                {
                    if(_SapporoNatural>.5)
                    {
                        // Small changes of slope from pane to pane break up the sky reflection.
                        float2 bow=(i.uv-.5)*.031;
                        bow+=float2(.14,-.062)*(i.tint.g-.27);
                        n=normalize(n+float3(bow,0));
                    }
                    float3 ray=reflect(-v,n);
                    float2 uv=float2(atan2(ray.x,ray.z)*.15915494+.5+(_SapporoNatural>.5?0:_Time.y*.00028),asin(saturate(ray.y))*.63662);
                    float3 clouds=tex2Dlod(_Sky,float4(uv,0,0)).rgb;
                    float fresnel=1-saturate(dot(n,v));
                    if(_SapporoNatural>.5)
                    {
                        float3 reflected=lerp(float3(.255,.343,.226),clouds,smoothstep(-.09,.065,ray.y));
                        float2 edge=min(i.uv,1-i.uv);
                        float seal=smoothstep(.003,.034,min(edge.x,edge.y));
                        float overhang=smoothstep(.68,.99,i.uv.y);
                        float3 inside=i.tint*float3(1.25,.87,.72)*(1-.49*overhang);
                        // Blue solar-control glass reflects bright sky even under the canopy.
                        reflected*=float3(.795,.989,1.133);
                        float f=.364+.636*pow(fresnel,5);
                        float slat=frac(i.world.y*4.3);
                        float blind=(1-smoothstep(.06,.21,slat))*saturate(1-4.3*fwidth(i.world.y));
                        inside+=float3(.22,.19,.125)*blind*smoothstep(.203,.34,i.tint.g);
                        col=sqrt(lerp(inside*inside,reflected*reflected,f));
                        col*=lerp(.64,1,seal)*(1-.19*overhang);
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
                        col*=.69+.34*abs(dot(fold,l));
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
