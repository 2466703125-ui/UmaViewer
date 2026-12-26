Shader "Course/HanshinVision" {
 Properties { _MainTex("Local circuit and legends",2D)="black"{} }
 SubShader { Tags {"Queue"="Geometry+7" "RenderType"="Opaque"} Pass {
  Cull Back ZWrite On
  CGPROGRAM
  #pragma target 3.5
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  float4 _Run,_Event,_Splits;
  struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
  V vert(float4 v:POSITION,float2 uv:TEXCOORD0){
    V o;o.p=UnityObjectToClipPos(v);o.uv=float2(uv.x,1-uv.y);return o;
  }
  float3 ink(float2 p,float lod){
    return tex2Dlod(_MainTex,float4(p.x/2048,1-p.y/1024,0,lod)).rgb;
  }
  float digit(float2 p,float2 origin,float pitch,float value,float cells,float lod){
    p=(p-origin)/pitch;
    if(abs(p.y)>.69 || p.x<0 || p.x>=cells)return 0;
    float d=value<0?10:fmod(floor(value/pow(10,cells-floor(p.x)-1)),10.);
    float2 glyph=float2((d+frac(p.x))*96,888+p.y*96);
    return saturate((ink(glyph,lod+log2(96/pitch)).r-.04)*1.05);
  }
  float decimalReadout(float2 p,float2 centre,float pitch,float raw,float lod){
    float v=(raw<0||raw>99.94)?-1:round(raw*10);
    float whole=v<0?-1:floor(v*.1);
    float a=digit(p,centre-float2(pitch*1.70,0),pitch,whole,2,lod);
    float b=digit(p,centre+float2(pitch*.68,0),pitch,v,1,lod);
    float dotRadius=length((p-centre)/pitch-float2(.49,.33));
    return max(max(a,b),1-smoothstep(.07,.118,dotRadius));
  }
  // Coverage and cabinet seam filtering adapted from llcheesell,
  // LEDScreenCore.hlsl (MIT). See HANSHIN_LED_LICENSE.txt.
  float pixelMask(float2 uv){
    float2 led=uv*float2(2900,700);
    float coverage=max(length(ddx(led)),length(ddy(led)));
    float fade=smoothstep(.23,.75,coverage);
    float lamp=1-smoothstep(.33,.5,length(frac(led)-.5));
    float2 cell=uv*float2(58,14);
    float2 edgeDistance=min(frac(cell),1-frac(cell));
    float2 seamAA=max(fwidth(cell)*1.5,1e-4);
    float2 seamMask=1-smoothstep(.002,.002+seamAA,edgeDistance);
    float seam=max(seamMask.x,seamMask.y)*(1-smoothstep(.017,.128,max(seamAA.x,seamAA.y)));
    float h=frac(sin(dot(floor(cell),float2(127.1,311.7)))*43758.5453);
    return lerp(.28+1.23*lamp,1,fade)*(1-seam*.21)*(.984+.032*h);
  }
  float4 frag(V i):SV_Target{
    float2 p=i.uv*float2(2048,496);
    float lod=clamp(log2(max(length(ddx(p)),length(ddy(p)))),0,5);
    float3 c=ink(p,lod);
    float3 gold=float3(1,.82,.29),white=float3(.92,.99,.94);
    if(p.x>1056){
        float val=0;
        if(p.y<82){
            val=digit(p,float2(1735,42),56,_Run.z,2,lod)+digit(p,float2(1876,42),56,_Run.w,2,lod);
            val+=1-smoothstep(4,6,length(float2(p.x-1861,abs(p.y-42)-11)));
        }else if(p.y<240){
            val=digit(p,float2(1197,166),54,min(99999,floor(_Run.x)),5,lod);
            val+=decimalReadout(p,float2(1767,166),60,_Run.y,lod);
            white=gold;
        }else if(p.y<409 && p.x>1339){
            int col=clamp(int((p.x-1340)/225),0,2);
            val=decimalReadout(p,float2(1448+225*col,345),54,_Splits[col],lod);
            if(col==0)white=gold;
        }else if(p.y>426){
            val=digit(p,float2(1476,459),47,_Event.x,4,lod);
            if(abs(p.x-1954)<53)c=max(c,ink(float2(64+128*_Event.z,584)+(p-float2(1954,459))*1.29,lod+.35));
            if(abs(p.x-1375)<87)c=max(c,ink(float2(128+256*_Event.y,720)+(p-float2(1375,459))*1.35,lod+.43));
        }
        c=lerp(c,white,saturate(val));
    }
    return float4(c*pixelMask(i.uv),1);
  }
  ENDCG
 } }
}
