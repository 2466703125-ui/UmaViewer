#ifndef UV_INFIELD_FINISH
#define UV_INFIELD_FINISH
// All detail uses metres. Shallow walkways share the climate's sun and
// rain, while rooms below the turf have their own indirect light.
float3 infieldFinish(float3 p,float3 n,float3 v,float3 c,float k){
    float2 a=_FieldActive>1.5?float2(.999391,.034899):float2(.95246,-.30465);
    float2 b=float2(-a.y,a.x);
    float2 q=float2(dot(p.xz,a),dot(p.xz,b));
    bool vertical=abs(n.y)<.58;
    float2 uv=vertical?float2(abs(dot(n.xz,a))>.707?q.y:q.x,p.y):q;
    float fine=1-smoothstep(.009,.051,max(length(ddx(uv)),length(ddy(uv))));
    float fleck=(hash(floor(uv*175))-.5)*fine;
    float grit=fieldNoise(uv*26)-.5;
    float patina=fieldNoise(uv*(vertical?float2(3.1,.74):float2(1.7,1.34)))-.5;
    float rim=pow(1.-saturate(abs(dot(n,v))),3.);
    float wet=_SapporoWeather.y;float day=1.-_SapporoTime.z;
    float3 light;
    if(k==57)return c*(1.41+.46*_SapporoTime.z);
    if(k>=58){
        float3 sky=lerp(float3(.18,.228,.265),float3(.814,.866,.909),day);
        light=sky*(.77+.27*saturate(dot(n,courseSun()))*(1.-_SapporoWeather.x));
        if(_FieldActive>1.5&&q.x< -128&&q.x> -166&&q.y>53&&q.y<63)
            light=lerp(light,float3(.71,.756,.742),.77);
        light+=rim*wet*.183;
    }else{
        float along=abs(n.x)>.7?q.y:q.x;
        if(!vertical)along=q.x*.57+q.y*.52;
        float glow=sin(along*1.366)*.5+.5;
        light=lerp(float3(.62,.695,.715),float3(1.03,.979,.866),.29+.44*glow);
        light*=.92+.08*abs(n.y);
        wet=0;
    }
    if(k==50||k==51||k==58||k==59){
        float2 freq=k==51?float2(1.66,3.33):k==58?float2(.86,1.65):float2(2.19,2.19);
        float2 cell=uv*freq;
        c*=1.+.16*fleck+.09*grit+.119*patina+.047*(hash(floor(cell))-.5)-.157*groutLine(cell,.006);
        c*=1.-.11*wet;
        light+=rim*.081;
    }else if(k==53||k==55||k==62){
        c*=1.+.23*fleck+.116*grit+.156*patina-.121*groutLine(uv*float2(1.23,1.47),.006)-.147*wet;
        light+=rim*.053;
    }else if(k==54||k==61){
        light+=rim*.46+.083+.061*grit;
        c*=.982+fleck*.15;
    }else c*=1.+grit*.068+patina*.034;
    return c*light;
}
#endif
