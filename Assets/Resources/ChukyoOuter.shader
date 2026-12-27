Shader "Course/ChukyoOuter"
{
 SubShader {
  Tags { "Queue"="Geometry+6" "RenderType"="Opaque" }
  Pass {
   Cull Off ZWrite On ZTest LEqual
   CGPROGRAM
   #pragma target 3.5
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   #include "SapporoStudy/Cycle.hlsl"
   #include "SapporoStudy/Wind.hlsl"
   struct Input { float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; };
   struct Pixel { float4 p:SV_POSITION; float3 w:TEXCOORD0; float3 n:TEXCOORD1; float4 c:COLOR; };
   Pixel vert(Input i){
    Pixel o;o.p=UnityObjectToClipPos(i.p);
    o.w=mul(unity_ObjectToWorld,i.p).xyz;o.n=UnityObjectToWorldNormal(i.n);o.c=i.c;return o;
   }
   float seed(float2 a) {
    float3 q=frac(a.xyx*float3(.11369,.10789,.10181));
    q+=dot(q,q.yzx+18.61);return frac((q.x+q.z)*q.y);
   }
   float grain(float2 a){
    float2 i=floor(a),f=frac(a); f=f*f*(3.-2.*f);
    return lerp(lerp(seed(i),seed(i+float2(1,0)),f.x),
        lerp(seed(i+float2(0,1)),seed(i+1),f.x),f.y)-.5;
   }
   // Coverage of a pressed joint, in metres. Fade below pixel size.
   float joint(float x,float pitch,float width,float px) {
    float d=abs(frac(x/pitch+.5)-.5)*pitch;
    return (1-smoothstep(width,width+px,d))*saturate(1.25-px*4./pitch);
   }
   float4 frag(Pixel i):SV_Target {
    float3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w),c=i.c.rgb;
    float k=round(i.c.a*255.);
    float2 uv=abs(n.y)>.72 ? i.w.xz : float2(dot(i.w.xz,float2(n.z,-n.x)),i.w.y);
    float2 diff=max(fwidth(uv),.0004);
    float px=max(diff.x,diff.y);
    float closeDetail=1.-smoothstep(.012,.13,px);
    float wet=courseWetness(),overcast=_SapporoWeather.x;
    float3 sun=courseSun(); float glint=pow(saturate(dot(n,normalize(sun+v))),32.);
    float diffuse=.735+.225*saturate(dot(n,sun))+.045*n.y;
    float3 lit=0;
    if(k==1 || k==2 || k==3) {
      // Fibre cement panels, bright cast concrete and glazed brick.
      float2 q=uv;
      if(k==3)q.x+=floor(q.y/.126)*.128;
      float p=k==3?.256:(k==1?1.08:1.82);
      float h=k==3?.126:(k==1?2.12:.92);
      float a=joint(q.x,p,.004,diff.x);
      float b=joint(q.y,h,.003,diff.y);
      float bevel=joint(q.x-.014,p,.005,diff.x)+joint(q.y+.011,h,.003,diff.y);
      float fleck=(seed(floor(uv*158.))-.5)*(1.-smoothstep(.004,.021,px));
      c*=1.-max(a,b)*.28+.09*bevel+.13*fleck+.07*grain(uv*float2(5.1,.82));
      c*=1.+(.065*(seed(floor(q/float2(p,h)))-.5))*(1.-smoothstep(.07,.28,px));
      c*=.85+.15*smoothstep(.03,.72,i.w.y);
    } else if(k==4 || k==5 || k==6) {
      // Green pressed sheets, rolling shutters and folded standing-seam roofs.
      float u=k==5 ? uv.y:uv.x;
      float stepSize=k==5?.092:(k==6?.465:.168);
      float f=k==5?diff.y:diff.x;
      float ridge=joint(u,stepSize,.009,f);
      float lip=joint(u-.017,stepSize,.006,f);
      float rib=joint(u+.021,stepSize,.012,f);
      c*=1.+.06*grain(uv*float2(4.,.41))-.24*ridge+.17*lip-.085*rib;
      if(k==4)c*=1.-.105*joint(uv.y,2.,.006,diff.y)-.13*joint(u,1.344,.008,diff.x);
      c+=glint*(.08+lip*.19)*(1.-.61*overcast);
    } else if(k==7) {
      // A soft, view-dependent tree line on the glass. The clipped blinds
      // are separate faces and receive the same reflected sky as clear panes.
      float3 r=reflect(-v,n);
      float2 angle=float2(dot(r.xz,float2(n.z,-n.x)),r.y);
      float cloud=grain(angle*float2(6.,11.)+.014*i.w.xz)+.43*grain(angle*float2(22.,31.));
      float tree=.025+.16*grain(float2(angle.x*18.,1.2))+.061*grain(float2(angle.x*72.,4.1));
      float horizon=smoothstep(tree-.015,tree+.035,angle.y);
      float3 sky=lerp(float3(.153,.279,.242)+.15*cloud,float3(.51,.70,.85)+cloud*.32,horizon);
      float edge=pow(1.-saturate(abs(dot(n,v))),3.);
      float curtain=joint(uv.y+.17*v.y,.105,.008,diff.y)*smoothstep(.59,.66,i.c.g);
      c=lerp(c*(1.-.19*curtain),sky,.32+edge*.46);
      c+=glint*.25+.055*(1.-smoothstep(.0,.07,abs(angle.y-.21+.25*angle.x)));
      diffuse=.96;
      lit=float3(.40,.32,.19)*_SapporoTime.z*smoothstep(.31,.76,seed(floor(uv*float2(.26,.22))));
    } else if(k==8) {
      c*=.975+.07*grain(uv*9.)*closeDetail;
      c+=glint*(.18+.11*wet)*(1.-.58*overcast);
    } else if(k==9) {
      lit=float3(.59,.48,.29)*_SapporoTime.w;
    } else if(k==10) {
      c*=1.+.23*grain(uv*float2(39.,2.1))*closeDetail+.14*grain(uv*float2(9.2,.6));
      if(abs(n.y)<.3)c*=1.-.38*joint(uv.x,.104,.002,diff.x);
      else c*=1.-.25*joint(uv.x,.102,.002,diff.x);
    } else if(k==11) {
      c*=1.+.10*grain(uv*float2(83.,96.))*closeDetail;
      c+=glint*.09;
    }
    c*=diffuse*(1.-.09*wet-.085*overcast);
    c=lerp(c,float3(.85,.89,.93),_SapporoWeather.z*smoothstep(.60,.97,n.y)*.77);
    float haze=smoothstep(145.,1300.,distance(i.w,_WorldSpaceCameraPos))*.24;
    return float4(lerp(c, float3(.6,.68,.74),haze)+lit,1);
   }
   ENDCG
  }
 }
}
