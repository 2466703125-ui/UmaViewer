// U along the home straight, N into the stand. Height gating prevents
// the apron lighting from projecting onto the decks or the roof.
sampler2D _ApronLight;
float3 apronFinish(float3 c,float3 w,float hall,float up,float pixel,float salt,float grain){
 float2 p=float2(dot(w.xz,float2(.95246,-.30465)),hall);
 float2 coord=(p-float2(-4,154))/float2(352,88);
 if(any(coord<0)||any(coord>1))return c;
 float4 light=tex2Dlod(_ApronLight,float4(coord,0,0));
 float delta=w.y-(light.b*10-4);
 float match=light.a*(1-smoothstep(.079,.45,abs(delta)));
 float fade=saturate(min(min(coord.x,1-coord.x),min(coord.y,1-coord.y))*38);
 float daylight=(1-_Day.z)*(1-_Day.x)*(1-_Day.y)*(1-.92*_Climate.x)*(1-_Trace);
 float ambient=saturate(1.8*light.r);
 float contact=fade*match*lerp(.56,1,up);
 c*=1-contact*(ambient*.48+.30*daylight*light.g);
 float green=smoothstep(.03,.13,c.g-max(c.r,c.b));
 if(hall>181&&hall<237&&w.y<3.9){
   // Fine aggregate and joints on the existing sunken paths, in metres.
   float ground=contact*up*(1-green);
   float nearView=1-smoothstep(.033,.11,pixel);
   float grit=hash(floor(p*102))-.5;
   float2 joints=p/float2(1.5,1.0);
   float2 m=abs(frac(joints+.5)-.5);
   float seam=1-smoothstep(.002,.008+pixel,min(m.x,m.y));
   float scuff=hash(floor(joints))-.5;
   float panel=smoothstep(205,209,hall)*(1-smoothstep(151,163,abs(p.x-171)));
   float wear=1+nearView*(grit*.15+panel*(scuff*.08-.14*seam));
   c=lerp(c,c*float3(1.055,1.026,.992)*(wear+.11*(salt-.5)+.084*(grain-.5)),ground);
 }
 if(hall>175&&hall<191&&w.y<1.57){
    float hedge=green*smoothstep(.05,.55,delta);
    float leaf=noise(float2(p.x+p.y*.31,p.y+w.y)*18.8)-.5;
    float lobes=noise(float2(p.x*.82,p.y+w.y)*1.46)-.5;
    c*=lerp(1,float3(.94,.91,1.015)*(.96+.29*lobes+.21*leaf*(1-smoothstep(.036,.14,pixel))+.13*(up-.5)),hedge);
 }
 return c;
}
float3 apronPool(float2 p,float height,float up){
 float z=abs(p.y-231.98);
 float d=min(min(abs(p.x-149.96),abs(p.x-169.1)*.55),abs(p.x-188.83));
 float pool=saturate(1-z*z*.043)*saturate(1-d*d*.106)*step(height,1.45);
 float west=saturate(1-abs(p.x-295.6)*.093)*saturate(1-abs(p.y-215.3)*.197)*step(height,2.5);
 float gates=min(min(length(p-float2(63.44,221.55)),length(p-float2(116.91,222.58))),
                 min(length(p-float2(222.07,220.28)),length(p-float2(275.2,217.31))));
 float entry=saturate(1-gates*.295)*step(height,2.17);
 return float3(.238,.158,.077)*(up*.64+.36)*max(pool,max(west,entry));
}
