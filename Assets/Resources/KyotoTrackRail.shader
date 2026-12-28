Shader "Course/KyotoTrackRail" {
Properties { _Type("0 green, 1 cyan, 2 ivory",Float)=2 }
SubShader { Tags { "Queue"="Geometry" "RenderType"="Opaque" }
    Pass {
        Cull Back ZWrite On
        CGPROGRAM
        #pragma target 3.5
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        #include "SapporoStudy/Cycle.hlsl"
        #include "SapporoStudy/Wind.hlsl"
        float _Type;
        struct Input {
            float4 vertex:POSITION;
            float3 n:NORMAL;
            float4 profile:TEXCOORD0;
        };
        struct Output {
            float4 pos:SV_POSITION;
            float3 world:TEXCOORD0;
            float3 n:TEXCOORD1;
            float4 fit:TEXCOORD2;
        };
        Output vert(Input v)
        {
            Output o;
            float h=v.profile.z;
            // A soft, broad shoulder sits over the rectangular stock top.
            // The maximum stays fixed so the top used for walking agrees.
            v.vertex.y+=min(.048,max(0.,h)*.073)*(1.-saturate(h));
            o.pos=UnityObjectToClipPos(v.vertex);
            o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.n=UnityObjectToWorldNormal(v.n);
            o.fit=v.profile;
            return o;
        }
        float stripe(float coordinate,float width,float aa)
        {
            return 1.-smoothstep(width-aa,width+aa,abs(coordinate));
        }
        float rough(float3 x)
        {
            float3 p=frac(floor(x)*float3(.1031,.1030,.0973));
            p+=dot(p,p.yzx+33.33);
            return frac((p.x+p.y)*p.z)-.5;
        }
        float4 frag(Output i):SV_Target
        {
            float3 n=normalize(i.n);
            float3 ray=_WorldSpaceCameraPos-i.world;
            float dist=max(.0001,length(ray));
            float3 v=ray/dist;
            float3 sun=courseSun();
            float wet=courseWetness();
            float along=i.fit.w<0 ? 1. : min(i.fit.x,i.fit.y);
            float h=i.fit.z;
            float foot=max(.00035,max(fwidth(i.fit.x),fwidth(i.fit.y)));
            float aa=min(.017,.63*foot+.00045);
            float edge=clamp(.64*fwidth(h),.013,.48);
            float close=1.-smoothstep(19.,54.,dist);
            float detail=close*(1.-smoothstep(.003,.015,foot));
            float mid=close*(1.-smoothstep(.012,.04,foot));
            float3 ivory=float3(.94,.947,.92);
            float3 green=float3(.091,.376,.256);
            float3 upper=_Type<.5 ? float3(.071,.56,.284) :
                         _Type<1.5 ? float3(.247,.656,.770) : ivory;
            float3 lower=_Type<.5 ? float3(.045,.337,.186) :
                         _Type<1.5 ? float3(.096,.397,.485) : green;
            float3 paint=lerp(lower,upper,smoothstep(-.61-edge,-.61+edge,h));
            float sleeve=stripe(along,.075,aa)*mid;
            paint=lerp(paint,lerp(lower,ivory,.8),sleeve*.53);
            paint=lerp(paint,lower,stripe(along-.054,.0095,aa)*mid);
            float seal=stripe(along-.072,.002,aa);
            float seam=stripe(along,.002,aa);
            float2 boss=float2(along-.026,(h+.075)*abs(i.fit.w));
            float radius=length(boss);
            float washer=stripe(radius,.0085,aa)*detail;
            float bolt=stripe(radius,.0054,aa)*detail;
            paint*=1.-(.32*seal+.48*seam)*detail-.56*washer;
            paint=lerp(paint,float3(.765,.795,.774)+clamp(boss.y*51.,-.21,.18),bolt);
            float wear=rough(i.world*229.)*(1.-smoothstep(.002,.008,foot));
            float drip=rough(i.world*float3(37.,3.5,37.));
            paint*=1.+close*(.058*wear+.044*drip*mid*(1.-saturate(h)));
            float snow=smoothstep(.5,.94,n.y)*_SapporoWeather.z;
            paint=lerp(paint,float3(.94,.958,.99),snow);
            float sky=saturate(.5+.5*n.y);
            float cloud=_SapporoWeather.x;
            float grazing=pow(1.-saturate(dot(n,v)),4.);
            float spark=pow(saturate(dot(reflect(-v,n),sun)),lerp(26.,72.,wet));
            float3 tint=lerp(float3(.882,.933,.827),float3(.981,.992,1.),sky);
            float light=.739+.215*sky+.097*saturate(dot(n,sun))*(1.-cloud);
            float3 c=paint*tint*light*(1.-.064*wet);
            c+=(.038+.115*wet)*(spark*(1.-.89*cloud)*(1.-_SapporoTime.z)+.51*grazing)*(1.-snow);
            return float4(lerp(c,float3(.765,.841,.91),saturate((dist-84.)/1100.)*.29),1);
        }
        ENDCG
    }
}
}
