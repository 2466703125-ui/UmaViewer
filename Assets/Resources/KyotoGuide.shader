Shader "Course/KyotoGuide" {
SubShader {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
        ZWrite Off ZTest LEqual Cull Off Blend SrcAlpha OneMinusSrcAlpha
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
        #include "UnityCG.cginc"
        struct Output {float4 pos:SV_POSITION;float alpha:TEXCOORD0;};
        Output vert(float4 pos:POSITION) {
            Output o; o.pos=UnityObjectToClipPos(pos);
            float d=distance(mul(unity_ObjectToWorld,pos).xyz,_WorldSpaceCameraPos);
            o.alpha=.84*(1-smoothstep(60,110,d)); return o;
        }
        float4 frag(Output i):SV_Target{return float4(.95,.95,.55,i.alpha);}
        ENDCG
    }
}
}
