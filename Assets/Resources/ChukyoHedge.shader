Shader "Course/ChukyoHedge"
{
    Properties { _MainTex("Folded leaves",2D)="gray"{} }
    SubShader {
        Tags { "Queue"="Geometry+3" "RenderType"="Opaque" }
        Pass {
            Cull Off ZWrite On
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "SapporoStudy/Cycle.hlsl"
            #include "SapporoStudy/Wind.hlsl"
            sampler2D _MainTex;
            struct Input { float4 p:POSITION; float3 normal:NORMAL; float4 col:COLOR; };
            struct Inter { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 col:COLOR; };
            Inter vert(Input a) {
                Inter o;
                o.pos=UnityObjectToClipPos(a.p);
                o.w=mul(unity_ObjectToWorld,a.p).xyz;
                o.n=UnityObjectToWorldNormal(a.normal);
                o.col=a.col;
                return o;
            }
            // Use world metres for both faces and the shoulder, so a twenty
            // metre span has the same leaf scale as a short, curved end.
            float4 patchAt(float3 p,float3 n){
                float3 w=n*n;
                w*=w; w/=max(1.e-6,w.x+w.y+w.z);
                float4 wall=tex2D(_MainTex,p.zy+float2(.51,.18));
                float4 top=tex2D(_MainTex,p.xz);
                float4 side=tex2D(_MainTex,p.xy+float2(.08,.65));
                return wall*w.x+top*w.y+side*w.z;
            }
            half4 frag(Inter i):SV_Target{
                float3 n=normalize(i.n);
                // Radial leaf fans project outwards across the canopy normal.
                // Use the fan plane for texture density, the soft crown for light.
                float3 area=cross(ddx(i.w),ddy(i.w));
                float sq=dot(area,area);
                float3 facet=sq>1.e-16?area*rsqrt(max(sq,1.e-16)):n;
                float3 projection=i.col.a>.51?facet:n;
                float3 sun=courseSun();
                float3 eye=_WorldSpaceCameraPos-i.w;
                float d=length(eye);float3 v=eye/max(.001,d);
                float wet=courseWetness();
                float sky=saturate(.5+.5*n.y);
                float3 c=i.col.rgb;
                [branch]if(i.col.a<.04){
                    // Split bark with vertical fissures and cool moss pools.
                    float2 uv=float2(dot(i.w.xz,float2(.57,.82)),i.w.y);
                    float patch=tex2D(_MainTex,uv*.69).b;
                    uv.x+=.054*patch+.018*sin(uv.y*3.8);
                    float4 crease=tex2D(_MainTex,uv*float2(4.9,.25));
                    float split=1-smoothstep(.19,.39,crease.b);
                    c*=.70+.35*crease.r+.31*crease.b-.18*split;
                    c*=.79+.18*sky+.17*saturate(dot(sun,n));
                    c=lerp(c,c.g*float3(.83,1.04,.61),.48*smoothstep(.61,.91,patch));
                    c*=1-.25*wet;
                }else if(i.col.a<.064){
                    // Eight radial flower beds. Preserve the surveyed dial's
                    // sloping rim and its original red / gold sector order.
                    float2 q=(i.col.rg*255.-128.)/1.86;
                    float2 root=i.w.xz;
                    float4 bloom=tex2D(_MainTex,root*.68);
                    float4 detail=tex2D(_MainTex,root.yx*1.412);
                    float radius=length(q);
                    float sector=-4*q.x*q.y*(q.y*q.y-q.x*q.x)/max(1.,pow(radius,4.));
                    float isRed=smoothstep(-.044,.044,sector+.14*(bloom.b-.5));
                    float3 rim=float3(.246,.367,.141)*(.55+.87*bloom.r+.17*detail.a);
                    float3 petal=lerp(float3(.846,.581,.148),float3(.605,.114,.143),isRed);
                    petal*=.51+.47*bloom.r+.29*detail.r+.084*detail.b;
                    c=lerp(petal,rim,smoothstep(51.5,53.,radius+1.93*(bloom.b-.5)));
                    c*=1.-.21*wet;
                    c=lerp(c,float3(.77,.83,.85),_SapporoWeather.z*smoothstep(.52,.89,bloom.g));
                }else{
                    bool tree=i.col.a>.51;
                    float h=tree?saturate((i.col.a-.56)*2.33):saturate((i.col.a-.078)*2.55);
                    float2 uv=i.w.xz+float2(.37,-.73)*i.w.y;
                    float4 broad=patchAt(i.w*(tree?.080:.125),projection);
                    float group=tex2D(_MainTex,uv*.32).b;
                    float3 p=i.w*(tree?.558:.874)+.061*broad.b;
                    float4 leaves=patchAt(p,projection);
                    float4 understory=tree?patchAt(p*1.46+.427,facet):
                        tex2D(_MainTex,float2(p.x-p.z,p.y+p.z*.643)*1.46);
                    leaves.r=max(leaves.r,.65*understory.r);
                    if(i.col.a>.48&&i.col.a<.50&&n.z>.1){
                        // Replant the light central rectangle and its dark
                        // surround on the sloping bed below the flagpoles.
                        float across=i.w.x+4.53+(i.w.z+54.3)*.0448;
                        float border=max(abs(across)-11.94,1.56*(abs(i.w.y-1.57)-.934));
                        c*=.78+.22*smoothstep(.29,.51,border);
                        c=lerp(c,float3(.402,.566,.185),1-smoothstep(-.024,.044,border));
                    }
                    float hue=(leaves.g-.54)*.38+(broad.b-.5)*.39;
                    c*=float3(1+hue,1+hue*.19,1-hue*.57);
                    float canopy=(.75+.42*broad.b)*(.84+.32*group);
                    float light=saturate(dot(n,sun)*.63+.37);
                    float lit=(.78+.11*sky+.20*light);
                    float relief=.41+.89*leaves.r+.14*leaves.a;
                    float close=1-smoothstep(17.,44.,d);
                    c*=canopy*lit*lerp(.98,relief,close);
                    c*=lerp(.87+.23*understory.b,1.,close);
                    // Ground contact and sparse sunlight through the top leaves.
                    float base=tree?.92+.09*h:.48+.52*smoothstep(0.,.22,h);
                    c*=base*(1-.18*wet);
                    float rim=pow(saturate(dot(-v,sun)),4.)*(1-_SapporoWeather.x)*(1-_SapporoTime.z);
                    c+=float3(.035,.048,.012)*rim*leaves.g*h;
                    float gloss=pow(saturate(dot(n,normalize(v+sun))),14.);
                    c+=float3(.035,.046,.029)*gloss*(.25+wet)*leaves.r;
                    float dust=saturate(n.y+.16)*smoothstep(.31,.79,leaves.a+.25*group);
                    c=lerp(c,float3(.78,.83,.84),dust*_SapporoWeather.z*.88);
                    // Interrupted tree edges. Hedges remain opaque right to
                    // the native face and never display the old atlas.
                    if(tree){
                        float edge=1.-abs(dot(n,v));
                        float fringe=saturate((i.col.a*255.-241.)/14.);
                        float pattern=tex2D(_MainTex,uv*.086).b;
                        float density=.52*leaves.a+.21*leaves.b+.16*group+.11*understory.a;
                        density+=.32*(pattern-.5)*smoothstep(12.,75.,d);
                        float cut=.261+.33*edge*edge+.067*(1.-close);
                        if(i.col.a>.943)cut=.286+.393*fringe;
                        clip(density-cut);
                        c*=.855+.24*group+.22*(leaves.b-.5)+.28*(pattern-.5);
                    }
                }
                float mist=.23*smoothstep(40.,250.,d);
                return half4(lerp(c,float3(.53,.61,.62),mist),1);
            }
            ENDCG
        }
    }
}
