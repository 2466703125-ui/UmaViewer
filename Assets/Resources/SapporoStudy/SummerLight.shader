Shader "Course/SapporoSummerLight"
{
    Properties
    {
        _Sky ("Sky",2D)="white"{}
        _CloudNoise ("Cloud noise",3D)="white"{}
        _RayLight ("Sun and sky",2D)="white"{}
        _Indirect ("Diffuse bounce and window reflection",2D)="black"{}
    }
    SubShader
    {
        // This composite reads the opaque copy. Draw before the character's
        // transparent cloth and hair (3000) so it cannot paint over them.
        Tags { "Queue"="Transparent-1" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _CameraOpaqueTexture, _Sky, _RayLight, _Indirect;
            float4 _RayLight_TexelSize, _RayGrid;
            float _SapporoNatural,_Trace,_MistScale,_ExposureLighting;
            #include "WeatherSurface.hlsl"
            #include "ForecastSky.hlsl"
            #include "TrackLighting.hlsl"
            #include "WalkerProjection.hlsl"
            sampler2D _WalkerMask;
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float3 _Right,_Up,_Forward;
            struct Data {float4 pos:SV_POSITION; float4 screen:TEXCOORD0; float3 ray:TEXCOORD1;};
            Data vert(float4 p:POSITION)
            {
                Data o;
                o.pos=float4(p.xy,0,1);
                o.screen=ComputeScreenPos(o.pos);
                // Follow URP's jittered projection when reconstructing a TAA pixel.
                float2 ndc=p.xy+float2(UNITY_MATRIX_P._m02,UNITY_MATRIX_P._m12);
                o.ray=_Forward+ndc.x*_Right+ndc.y*_ProjectionParams.x*_Up;
                return o;
            }
            float3 sky(float3 dir)
            {
                float2 uv=float2(atan2(dir.x,dir.z)*.15915494+.5+(_SapporoNatural>.5?0:_Time.y*.00028),
                    asin(max(.001,dir.y))*.63661977);
                float3 clouds=tex2Dlod(_Sky,float4(uv,0,0)).rgb;
                if(_SapporoNatural>.5) clouds=forecastSky(dir,clouds,_WorldSpaceCameraPos);
                return clouds;
            }
            float depthAt(float2 uv)
            {
                return LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
            }
            float3 colorAt(float2 uv) {return tex2Dlod(_CameraOpaqueTexture,float4(uv,0,0)).rgb;}
            #include "PuddleReflection.hlsl"
            // Bilateral reconstruction keeps the reduced-resolution lighting off
            // foreground rails, leaf silhouettes and the skyline.
            float3 lighting(float2 uv, float distanceToEye, out float4 radiance)
            {
                radiance=0;
                if(_Trace<.5 || distanceToEye>1350) return 1;
                float3 value=0;
                float4 gathered=0;
                float weight=0;
                // Match the depth tap and temporal reprojection, including
                // partial tiles when the viewport is not a multiple of the stride.
                float2 pixel=(uv*_RayGrid.xy-_RayGrid.w)/_RayGrid.z;
                float2 cell=floor(pixel+.5);
                // At grazing angles adjacent samples on the same surface can
                // differ considerably in range. Reject silhouette derivatives.
                float2 slope=float2(ddx(distanceToEye)*sign(ddx(uv.x)),ddy(distanceToEye)*sign(ddy(uv.y)))*_RayGrid.z;
                slope*=1-smoothstep(.02,.065,abs(slope)/max(.1,distanceToEye));
                [unroll] for(int j=-1;j<=1;j++)
                [unroll] for(int i=-1;i<=1;i++)
                {
                    float2 tap=cell+float2(i,j);
                    float2 lookup=(tap+.5)*_RayLight_TexelSize.xy;
                    float4 q=tex2Dlod(_RayLight,float4(lookup,0,0));
                    float4 light=tex2Dlod(_Indirect,float4(lookup,0,0));
                    light.a=saturate(light.a);
                    float2 delta=tap-pixel;
                    float diff=abs(q.a-distanceToEye-dot(slope,delta))/(.018+distanceToEye*.009);
                    float w=exp2(-diff*diff-.86*dot(delta,delta));
                    value+=w*q.xyz;
                    gathered+=w*light;
                    weight+=w;
                }
                float strength=saturate(weight*4)*(1-smoothstep(940,1350,distanceToEye));
                radiance=gathered*(strength/max(.001,weight));
                return lerp(1,value/max(.001,weight),strength);
            }

            float3 natural(float3 base, float2 uv, float z, float range, float glare, float3 dir)
            {
                float4 radiance;
                float3 visibility=lighting(uv,range,radiance);
                float3 w=_WorldSpaceCameraPos.xyz+dir*range;
                float3 dx=ddx(w),dy=ddy(w);
                float3 normal=cross(dx,dy);
                normal*=rsqrt(max(1e-20,dot(normal,normal)));
                if(dot(normal,dir)>0) normal=-normal;
                float footprint=length(abs(dx.xz)+abs(dy.xz));
                float gateGlow=0;
                float water=courseWetness();
                [branch] if(water>.001)
                    base=puddleColor(base,w,dir,normal,z,footprint,gateGlow);
                float3 col=pow(max(0,base),2.2);
                float3 times=_SapporoTime.xyz;
                float night=times.z;
                // Existing surfaces include baked direct light. Keep a diffuse
                // sky floor under eaves, and vary its tint with sky visibility.
                float sun=visibility.x;
                float bounce=visibility.y*.65+visibility.z*.35;
                float3 fill=lerp(float3(.32,.37,.445),float3(.50,.58,.665),bounce);
                float3 direct=float3(.64,.50,.37)*sun;
                float3 light=(fill+direct)*lerp(.61,1,bounce);
                if(_Trace<.5) light=float3(1.09,1.035,.987);
                if(_Trace<.5 && _Oblique>.5) sun=shadowAt(w);
                light=changeSunlight(light,sun,bounce);
                float3 weather=_SapporoWeather.xyz;
                float3 diffuse=float3(.815,.865,.935)*lerp(.68,1,bounce);
                diffuse*=1-.289*weather.y+.075*weather.z;
                diffuse*=1-times.x*float3(.172,.245,.259)-times.y*float3(.391,.543,.576)-
                    night*float3(.953,.927,.862);
                light=lerp(light,diffuse,.91*weather.x);
                // Clouds attenuate daylight on the track and stand before
                // adding local emitters. Existing occlusion softens the effect.
                float shadow=cloudShadow(w,range);
                light*=1-shadow*(.054+.277*sun)*float3(1.10,1,.83);
                float mirror=smoothstep(.25,.88,radiance.a);
                // A still exposure separates sky light and local emitters at
                // each hit. Only the tour buffer needs the time tint here.
                float3 energy=skyEnergy(times);
                float3 indirect=_ExposureLighting>.5 ? radiance.rgb : energy*radiance.rgb;
                if(_SapporoTime.w>.001) light+=venueLight(w,dir,water)*_SapporoTime.w;
                float3 local=w-_WalkerOrigin.xyz;
                [branch] if(_WalkerOrigin.w>.5 && abs(local.y)<.38 && dot(local.xz,local.xz)<49)
                {
                    // Receiver and skinned caster use the same sun projection.
                    // Fade the contact component out on rises, steps and shoes.
                    float2 p=walkerUV(w);
                    float2 stepUV=float2(.0034,.0017);
                    float silhouette=.25*(tex2Dlod(_WalkerMask,float4(p+stepUV,0,0)).r+
                                          tex2Dlod(_WalkerMask,float4(p-stepUV,0,0)).r+
                                          tex2Dlod(_WalkerMask,float4(p+stepUV.yx*float2(-1,1),0,0)).r+
                                          tex2Dlod(_WalkerMask,float4(p-stepUV.yx*float2(-1,1),0,0)).r);
                    float ground=1-smoothstep(.09,.38,abs(local.y));
                    float contactShade=.38*exp2(-9*dot(local,local))*(1-smoothstep(1,1.35,_WalkerOrigin.w));
                    float caster=silhouette*(.56-.38*weather.x)*(1-.7*night)*lerp(.48,1,sun);
                    light*=1-ground*max(contactShade,caster);
                }
                col*=light+(1.14-.69*weather.x)*indirect*(1-mirror);
                float3 reflected=indirect*float3(.61,.76,.91)*(1-.32*weather.x);
                float paneAngle=1-saturate(abs(dot(dir,normal)));
                col=lerp(col,reflected/(1+.86*reflected),(.38+.32*paneAngle*paneAngle)*mirror);
                col+=gateGlow*float3(.61,.396,.193);
                float lum=dot(col,float3(.2126,.7152,.0722));
                col=lerp(lum.xxx,col,.93-.21*weather.x);
                float3 glint=0;
                float ao=0;
                // Count only surfaces above the local tangent plane. A depth
                // slope alone would shade an empty stretch of tilted pavement.
                float scale=min(.86,.14+.006*z);
                float3 viewRay=dir*(range/z);
                float2 pixelToView=float2(length(_Right),length(_Up))*2;
                float2 radius=min(.035,scale/(pixelToView*z));
                float reliability=(1-smoothstep(scale*.46,scale*1.4,max(length(dx),length(dy))))*
                                  (1-smoothstep(125,300,range));
                [unroll] for(int k=0;k<8;k++)
                {
                    float2 r=float2(cos(k*2.39996),sin(k*2.39996))*float2(_ScreenParams.y/_ScreenParams.x,1);
                    float2 offset=float2(cos(k*2.39996),sin(k*2.39996))*radius*(.14+.105*k);
                    float tapZ=depthAt(uv+offset);
                    float3 delta=viewRay*(tapZ-z)+2*tapZ*(_Right*offset.x+_Up*offset.y);
                    float dist2=dot(delta,delta);
                    float hemisphere=saturate((dot(normal,delta)-.0025)*rsqrt(max(dist2,1e-8))-.085);
                    ao+=hemisphere*saturate(1-dist2/(scale*scale));
                    float3 c=colorAt(uv+r*(.0015+.00165*k));
                    glint+=max(0,c-.775)*.125;
                }
                float contact=saturate(ao*lerp(.185,.137,_Trace)*reliability);
                col=col*(1-min(.49,contact))+glint*.116*energy;
                col=col*1.16+float3(.001,.002,.0035);
                // Oblique rays still travel through the lower atmosphere from
                // a high camera. Avoid extinguishing the hills with near fog.
                float path=range*lerp(_MistScale,1,1-smoothstep(.14,.79,abs(dir.y)));
                float density=lerp(.00020,.00050,smoothstep(55,640,path))+
                    dot(weather,float3(.00019,.00121,.00091));
                // Integrate along the actual segment above the valley floor
                // instead of fogging a high aerial ray like a trackside ray.
                float2 column=SegmentDensityIntegral(_WorldSpaceCameraPos.y,w.y,max(0,path-19));
                float haze=(1-exp2(-density*lerp(column.x,column.y,.58+.30*weather.x)))*(1-weather.y*.091);
                float3 fog=lerp(float3(.189,.317,.51),float3(.683,.81,.94),glare*.34+smoothstep(120,3580,path)*.57);
                float3 overcast=float3(.576,.661,.76)-weather.y*float3(.324,.318,.308)+.122*weather.z;
                fog=lerp(fog,overcast,weather.x);
                fog*=1-times.x*float3(-.209,.147,.293)-times.y*float3(.01,.564,.764)-
                    night*float3(.973,.952,.911);
                fog+=times.y*float3(.30,.089,.023)*glare*(1-.82*weather.x);
                col=lerp(col,fog,haze);
                col+=float3(1,.81,.53)*glare*.037*(1-weather.x)*energy;
                float2 q=uv-.5;
                return pow(saturate(col*(1-.22*dot(q,q))),1/2.2);
            }
            float4 frag(Data i):SV_Target
            {
                float2 uv=i.screen.xy;
                float raw=SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv);
                float3 dir=normalize(i.ray);
                float3 base=colorAt(uv);
                // Only clear depth is sky. Reconstructed far depth loses
                // precision with the 0.05 to 5000 metre course clip planes.
                #if defined(UNITY_REVERSED_Z)
                    const float clearDepth=0;
                #else
                    const float clearDepth=1;
                #endif
                if(raw==clearDepth)
                    return float4(lerp(base,sky(dir),smoothstep(-.15,0,dir.y)),1);
                float z=LinearEyeDepth(raw);
                float distanceToEye=length(i.ray)*z;
                float3 light=courseSun();
                float glare=pow(saturate(dot(dir,light)),6);
                if(_SapporoNatural>.5) return float4(natural(base,uv,z,distanceToEye,glare,dir),1);
                float lum=dot(base,float3(.26,.63,.11));
                float3 col=base;
                // Blue fill under eaves and warmer sunlit edges.
                float shade=1-smoothstep(.14,.65,lum);
                col=lerp(lum.xxx,col,1.075);
                col=col*lerp(float3(1.095,1.035,1.007),float3(.77,.99,1.22),shade);
                col+=float3(.031,.054,.098)*shade;
                float3 glow=0;
                float occ=0;
                float scatter=min(1.2,.24+z*.012);
                float2 aspect=float2(_ScreenParams.y/_ScreenParams.x,1);
                [unroll] for(int k=0;k<8;k++)
                {
                    float2 delta=float2(cos(k*2.39996),sin(k*2.39996))*aspect;
                    float2 tap=uv+delta*min(.025,scatter/max(.4,z))*(.14+k*.10);
                    float diff=z-depthAt(tap);
                    occ+=smoothstep(.028,.16,diff/scatter)*(1-smoothstep(.23,1.7,diff/scatter));
                    float3 c=colorAt(uv+delta*(.0016+.00165*k));
                    glow+=max(0,c-.735)*.125;
                }
                col*=1-occ*.052;
                col+=glow*.305;
                float path=distanceToEye*_MistScale;
                float mist=1-exp2(-.00355*max(0,path-19));
                float3 fog=lerp(float3(.449,.712,.964),float3(.94,.971,1),smoothstep(90,450,path)*.55+glare*.32);
                col=lerp(col,fog,mist*.84);
                col+=float3(1,.785,.436)*glare*.11;
                float2 q=uv-.5;
                col*=1-.145*dot(q,q);
                return float4(saturate(col),1);
            }
            ENDCG
        }
    }
}
