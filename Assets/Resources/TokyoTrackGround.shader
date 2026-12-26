Shader "Course/TokyoTrackGround" {
Properties {
    _Map("Albedo detail",2D)="gray"{}
    _Normal("Micro relief",2D)="bump"{}
    _Rough("Roughness",2D)="white"{}
    _TokyoLane("Metre field",2D)="black"{}
    _Dirt("Sand",Float)=0
}
SubShader {
    Tags { "Queue"="Geometry+9" "RenderType"="Opaque" }
    Pass {
        // Native UVs, baked stand shade and seasonal albedo stay on the
        // original surface. This factor is applied before the climate pass.
        Cull Off ZWrite Off ZTest LEqual Offset -1,-1 Blend DstColor Zero
        CGPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #include "TokyoTrackField.hlsl"
        sampler2D _Map, _Normal, _Rough;
        float _Dirt;
        float4x4 _TokyoSpace;
        float4 _TokyoJumps[8];

        float2 seeds(float2 p)
        {
            float3 v=frac(p.xyx*float3(.1031,.1137,.1099));
            v+=dot(v,v.yzx+33.33);
            return frac((v.xx+v.yz)*v.zy);
        }
        float fleck(float2 scaleUV, float pixelScale)
        {
            float2 rand=seeds(floor(scaleUV));
            float2 delta=frac(scaleUV)-.5+.38*(rand-.5);
            return (rand.x+rand.y-1)*(1.-smoothstep(.006,.095,dot(delta,delta)))
                   *(1.-smoothstep(.10,.53,pixelScale));
        }
        // Keep these four roots identical to TokyoTrackGrass.Jitter. The
        // floor underneath a clump darkens only while its fine layer exists.
        float tuftShade(float2 xz)
        {
            float2 p=xz*12.;
            int2 baseCell=(int2)floor(p-.5);
            float shade=0.;
            [unroll] for (int i=0;i<4;i++) {
                int2 cell=baseCell+int2(i&1,i>>1);
                uint2 id=asuint(cell);
                uint s=(id.x*1034215477u ^ id.y*1541534247u)+748133871u;
                s^=s>>16; s*=2246822519u; s^=s>>13;
                float2 shift=float2(s&65535u,s>>16)*(.72/65535.)+.14;
                float2 d=p-cell-shift;
                shade+=exp2(-12.5*dot(d,d));
            }
            return min(1.14,shade);
        }
        float imprint(float2 uv, float2 along, float pixel, float weight)
        {
            // Randomly offset an open horseshoe within each cell. Treat
            // compaction, the rim of loose material and the toe separately.
            float2 q=uv*1.38,r=seeds(floor(q)+23.),h=seeds(floor(q)+float2(1.,42.));
            float2 d=(frac(q)-.5-(r-.5)*.60)/1.38;
            float2 xy=float2(dot(d,float2(-along.y,along.x)),dot(d,along));
            xy+=float2(-xy.y,xy.x)*(h.x-.5)*.51;
            xy*=lerp(.90,1.14,r.x);
            float rad=length(xy*float2(1.11,1));
            float aa=clamp(.62*pixel,.001,.014);
            float back=smoothstep(-.052-aa,-.021+aa,xy.y+.26*abs(xy.x));
            float rim=1.-smoothstep(.002,.009+aa,abs(rad-.074));
            float rut=1.-smoothstep(.004,.013+aa,abs(rad-.057));
            float inside=1.-smoothstep(.036,.06+aa,rad);
            float amount=saturate((.20+.48*weight-h.y)*5.);
            return (.126*rim-.239*rut-.085*inside)*back*amount*(1.-smoothstep(.006,.028,pixel));
        }

        struct Output {
            float4 pos:SV_POSITION;
            float3 world:TEXCOORD0;
            float2 xz:TEXCOORD1;
        };
        Output vert(appdata_base v)
        {
            Output o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.xz=mul(_TokyoSpace,float4(o.world,1)).xz;
            return o;
        }

        float4 frag(Output i):SV_Target
        {
            float2 p=i.xz,dx=ddx(p),dy=ddy(p);
            float pixel=max(length(dx),length(dy));
            float3 ray=_WorldSpaceCameraPos-i.world;
            float dist=length(ray);
            float3 view=ray/max(.001,dist);
            TokyoLane lane=TokyoRead(p);
            float2 normal2=float2(-lane.along.y,lane.along.x);
            float across=max(abs(dot(normal2,dx)),abs(dot(normal2,dy)));
            float wet=courseWetness();
            float cover=1.-.68*saturate(_SapporoWeather.z);
            float sunlight=(1.-.66*_SapporoWeather.x)*(1.-_SapporoTime.z);
            float detail=(1.-smoothstep(31.,105.,dist))*(1.-smoothstep(.11,.53,pixel));
            float medium=(1.-smoothstep(180.,465.,dist))*(1.-smoothstep(.74,3.5,pixel));
            // Two non-parallel scales break up tiling. Do not rotate either
            // texture's origin at each bend; only directional grooves and
            // traffic marks need the local Frenet frame.
            float2 a=float2(dot(p,float2(.934,-.357)),dot(p,float2(.357,.934)));
            float2 b=float2(dot(p,float2(.654,.756)),dot(p,float2(-.756,.654)));
            float2 uv=a*lerp(1.16,1.02,_Dirt);
            float3 weights=float3(.27,.55,.18);
            float source=dot(tex2D(_Map,uv).rgb,weights);
            float other=dot(tex2D(_Map,b*.619+.27).rgb,weights);
            float rough=saturate(tex2D(_Rough,uv).r);
            float2 bump=tex2D(_Normal,uv).rg*2.-1.;
            float2 tilt=float2(dot(bump,float2(.934,.357)),dot(bump,float2(-.357,.934)));
            float relief=clamp(1.64*(source-other)+dot(tilt,courseSun().xz)*(.42+.16*sunlight),-.45,.44);
            float wide=SimplexNoise(p*.074);
            float small=SimplexNoise(b*.83+float2(1.3,5.7));
            float mottle=.048*wide+.032*small*(1.-smoothstep(.27,.81,pixel));
            float spec=wet*(1.-rough)*saturate(.37-view.y)*(.41+.07*_TokyoFinish.x);
            float3 col;
            [branch] if(_Dirt<.5) {
                float strips=lerp(clamp(lane.nap*4.,-1.,1.),lane.nap,smoothstep(.11,.65,across));
                float sheen=.064+.044*dot(view.xz,lane.along)*sunlight;
                float trim=strips*sheen*lane.coverage*(1.-smoothstep(.91,3.26,across));
                float traffic=lane.wear*saturate(.51+.68*wide+.41*small);
                float blades=0;
                [branch] if(pixel<.008 && detail>.001)
                    blades=.33*fleck(a*float2(92.,29.),pixel*92.)+
                           .22*fleck(b*float2(43.,113.),pixel*113.);
                col=float3(.928,.997,1.072)+cover*lane.jump*float3(.13,-.042,-.109);
                col+=cover*medium*(traffic*float3(.163,-.057,-.104)+wide*float3(.039,.009,-.019));
                [branch] if(lane.jump>.5 && dist<148.) {
                    float press=0.,dark=0.;
                    [unroll] for(int j=0;j<8;j++) {
                        float4 obstacle=_TokyoJumps[j];
                        float2 shift=p-obstacle.xy;
                        float station=dot(shift,obstacle.zw);
                        float side=abs(dot(shift,float2(-obstacle.w,obstacle.z)));
                        float band=(1.-smoothstep(8.2,9.6,side))*step(.5,dot(obstacle.zw,obstacle.zw));
                        float departure=j==0 && station>0.?5.45:3.72;
                        dark=max(dark,band*(1.-smoothstep(.73,1.51,abs(station))));
                        press=max(press,band*(1.-smoothstep(.39,2.42,abs(abs(station)-departure))));
                    }
                    col*=1.-.213*dark;
                    col+=cover*press*saturate(.91+.67*small)*float3(.144,-.087,-.031);
                }
                col*=1.+cover*((blades+relief+spec)*detail+(mottle+trim)*medium);
                [branch] if(dist<7.8 && pixel<.047) {
                    float contact=(1.-smoothstep(4.,7.8,dist))*(1.-smoothstep(.011,.047,pixel));
                    col*=1.-cover*contact*tuftShade(p)*float3(.29,.24,.25);
                }
            } else {
                // Sand is groomed parallel to the actual inner running rail.
                // Cross-track footprint governs filtering for the rake teeth.
                float phase=lane.offset+.017*wide+.004*small;
                float sweep=sin(phase*2.99199); // 2.10 m pass
                float tooth=sin(phase*92.3998); // 68 mm artistic harrow pitch
                float rake=(tooth*.051+.015*(2.*tooth*tooth-1.)*(1.-smoothstep(.005,.014,across)))*
                           (1.-smoothstep(.012,.031,across));
                float compact=lane.wear*saturate(.65+.43*wide+.23*small);
                float grains=0;
                [branch] if(pixel<.035 && detail>.001) {
                    grains=.61*fleck(a*534.,pixel*534.)+.34*fleck(b*93.,pixel*93.)+
                           .22*fleck(a*21.,pixel*21.);
                    grains+=imprint(p,lane.along,pixel,lane.wear)*lane.coverage*(.90+.26*wet);
                }
                float lines=lane.coverage*(sweep*.029*(1.-smoothstep(.28,.91,across))
                                      +rake*(.91-.36*compact)*(1.-.33*wet));
                col=float3(.991,.973,.959)-cover*compact*medium*float3(.054,.068,.077);
                col+=cover*medium*wide*float3(.022,.011,-.021);
                col*=1.+cover*((grains+relief+spec)*detail+(mottle+lines)*medium);
                col*=1.-wet*(.063+.047*compact*medium);
                col=lerp(col,1.,.21*_TokyoFinish.y);
            }
            return float4(clamp(col,.33,1.62),1);
        }
        ENDCG
    }
}
}
