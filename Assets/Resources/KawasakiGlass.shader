Shader "Course/KawasakiGlass"
{
 Properties
 {
    _Sky("Venue sky",2D)="white"{}
    _CloudNoise("Weather clouds",3D)="white"{}
    _WeatherSky("Use venue sky",Float)=0
 }
 SubShader
 {
    // The 2999 atmosphere replaces colour with a graded copy of the opaque
    // scene. Composite these closed panes afterwards, before precipitation.
    Tags {"Queue"="Transparent" "RenderType"="Transparent"}
    Pass
    {
        ZWrite Off ZTest LEqual Cull Back Blend SrcAlpha OneMinusSrcAlpha
        CGPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        #include "SapporoStudy/Wind.hlsl"
        #include "SapporoStudy/ForecastSky.hlsl"
        sampler2D _Sky;
        float _WeatherSky;
        float3 dropSeed(float2 cell)
        {
            float3 p=frac(cell.xyx*float3(.1031,.103,.0973));
            p+=dot(p,p.yxz+33.33);
            return frac((p.xxy+p.yzz)*p.zyx);
        }
        #include "SapporoStudy/BuildingFinish.hlsl"

        struct Out { float4 pos:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; };
        Out vert(appdata_base v)
        {
            Out o;
            o.pos=UnityObjectToClipPos(v.vertex);
            o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.n=UnityObjectToWorldNormal(v.normal);
            return o;
        }

        // Match the planes of the apron and overhead lights in KawasakiStands.
        // The reflected ray moves across them as the spectator walks past.
        float3 reflectedHall(float3 w,float3 ray,float h,float outside,float rear)
        {
            float night=_SapporoTime.z;
            float3 sky=float3(.64,.78,.89);
            if(_WeatherSky>.5)
            {
                float3 up=normalize(float3(ray.x,max(.03,ray.y),ray.z));
                float2 uv=float2(atan2(up.x,up.z)*.15915494+.5,asin(saturate(up.y))*.63661977);
                sky=forecastSky(up,tex2Dlod(_Sky,float4(uv,0,0)).rgb,w);
            }
            float3 low=lerp(float3(.14,.30,.34),float3(.055,.115,.17),night);
            float3 field=lerp(low,sky,smoothstep(-.09,.055,ray.y));
            float soffit=smoothstep(.14,.34,ray.y);
            float3 ceiling=lerp(float3(.29,.43,.48),float3(.26,.32,.39),night);
            float3 reflected=lerp(lerp(low,ceiling,smoothstep(-.25,.1,ray.y)),
                lerp(field,ceiling,soffit*(1.-.86*rear)),outside);

            float dist=(4.55-h)/max(.035,ray.y);
            float2 light=w.xz+dist*ray.xz;
            float d=light.y-130.15-.132*min(0.,light.x+158.5);
            float row=min(abs(d-14.),min(abs(d-18.98),min(abs(d-21.02),abs(d-33.87))));
            float stand2=step(-88.,w.x);
            float pitch=lerp(5.525,62./11.,stand2);
            float x=(light.x+lerp(99.2,26.,stand2))/pitch;
            float lamp=trimStrip(row,.115,fwidth(d)+.16)*trimStrip(frac(x)-.5,1.76/pitch,fwidth(x)+.025);
            lamp*=smoothstep(.03,.13,ray.y)*(1.-smoothstep(20.,39.,dist))*(1.-outside);
            return reflected+lamp*float3(.68,.74,.76);
        }

        float4 frag(Out i):SV_Target
        {
            float3 view=normalize(_WorldSpaceCameraPos-i.w);
            float3 n=normalize(i.n);
            float incidence=saturate(dot(view,n));
            float fresnel=pow(1.-incidence,3.);
            float d=i.w.z-130.15-.132*min(0.,i.w.x+158.5);
            float rear=step(23.,d);
            float outside=step(0.,n.z*(2.*rear-1.));
            float2 p=float2(-i.w.x-158.5,i.w.y-.034);
            float h=frac(p.y/5.04)*5.04;
            float2 pixel=fwidth(p);
            float3 wet=glassDrops(p)*courseWetness()*rear;
            float3 ray=reflect(-view,normalize(n+float3(wet.xy,0.)));
            float3 env=reflectedHall(i.w,ray,h,outside,rear);
            float3 tint=lerp(float3(.31,.56,.61),float3(.135,.31,.38),_SapporoTime.z);
            float3 colour=lerp(tint,env,.51+.37*fresnel)+wet.z*.57;
            float alpha=.235+.49*fresnel+.035*_SapporoWeather.y;

            // Two fine etched rules with interrupted lozenges at hand height.
            // Apply only to the vertical pane faces. Doorways have no K03 mesh.
            float y=h-1.17;
            float rules=trimStrip(abs(y)-.049,.006,pixel.y);
            float x=frac((p.x-y*.55)/.22)-.5;
            float bars=trimStrip(y,.025,pixel.y)*trimStrip(x,.29,(pixel.x+.55*pixel.y)/.22);
            float mark=saturate(.67*rules+.84*bars)*step(.95,abs(n.z));
            float edge=trimStrip(h-.114,.043,pixel.y)+trimStrip(h-4.65,.043,pixel.y);
            colour=lerp(colour,float3(.82,.93,.94),mark);
            alpha=lerp(alpha,.89,mark);
            return float4(saturate(colour),saturate(alpha+edge*.11));
        }
        ENDCG
    }
 }
}
