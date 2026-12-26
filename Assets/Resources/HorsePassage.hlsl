#ifndef UV_HORSE_PASSAGE
#define UV_HORSE_PASSAGE
// Metric lamp spacing follows the paired conduit on the long straights.
// The short radii get indirect light. The public concourse light maps
// describe the room above the passage and must not shade this material.
float3 horseFinish(float3 p,float3 n,float3 v,float3 base,float kind){
    bool tokyo=_FieldActive>1.5;
    float2 q=tokyo?float2(dot(p.xz,float2(.999391,.034899)),dot(p.xz,float2(-.034899,.999391))):
                     float2(dot(p.xz,float2(.95246,-.30465)),dot(p.xz,float2(.30465,.95246)));
    float2 uv=abs(n.y)>.5?q:float2(abs(n.x)>.7?q.y:q.x,p.y);
    float pixel=max(length(ddx(uv)),length(ddy(uv)));
    float fine=1-smoothstep(.009,.059,pixel);
    float grain=(hash(floor(uv*161))-.5)*fine;
    float stains=fieldNoise(uv*float2(4.21,.74))-.5;
    float amp=fieldNoise(uv*19.3)-.5;
    float side=.9,along=0,straight=0;
    float day=1.-_SapporoTime.z;
    float clear=1.-_SapporoWeather.x;
    float openRamp;
    if(tokyo){
        if(q.y>231.5 && q.y<303.1 && q.x< -186){
            side=abs(q.x+190);along=(q.y-231.505)*(63./71.595)+14;straight=1;
        }
        openRamp=smoothstep(-161.,-151.,q.x)*smoothstep(306.,308.,q.y);
        openRamp=max(openRamp,1-smoothstep(0.,7.,-179.84-q.x+max(0.,q.y-227.)));
    }else{
        if(q.x>114 && q.x<163 && abs(q.y-257)<3.){
            side=abs(q.y-257);along=(163.158-q.x)*(44./49.158)+24;straight=1;
        }else if(q.y>264 && q.y<293.7){
            side=abs(q.x-107);along=(q.y-264)*(26./29.7)+80;straight=1;
        }
        openRamp=smoothstep(113.,124.,q.x)*smoothstep(296.,298.,q.y);
        openRamp=max(openRamp,1-smoothstep(235.,241.,q.y));
    }
    float delta=4*frac((along-.5)*.25)-2.;
    float spot=lerp(.57,exp2(-delta*delta*.6),straight);
    float edge=straight*smoothstep(tokyo?1.52:1.72,tokyo?2.:2.2,side);
    float3 indoor=lerp(float3(.53,.56,.57),float3(.997,.952,.842),spot*.82)*(1.-edge*.185);
    indoor*=.88+.12*abs(n.y);
    float wet=openRamp*_SapporoWeather.y;
    float3 sky=lerp(float3(.102,.127,.16),float3(.75,.806,.857),day);
    sky*=.79+.28*saturate(dot(n,courseSun()))*clear;
    float3 light=lerp(indoor,sky,openRamp);
    float rim=pow(1.-saturate(abs(dot(n,v))),3);
    if(kind==47)return base*(1.36+.39*_SapporoTime.z);
    if(kind==43){
        float2 tile=q*float2(1.13,1.34);
        float groove=groutLine(tile,.004);
        base*=1.+grain*.22+amp*.094+stains*.12-.13*groove-.14*wet;
        base*=1.-.108*exp2(-22.*abs(side-1.12))*straight;
        light+=rim*(spot*.067+.25*wet);
    }else if(kind==44){
        light+=rim*.42+.085*spot;
        base*=.945+.12*amp;
    }else if(kind==45){
        base*=.94+.17*grain+.09*stains-.15*groutLine(uv*float2(.89,2.7),.004);
    }else if(kind<=41){
        float joint=groutLine(uv*(kind==40?float2(.67,1.6):float2(1.72,3.1)),.006);
        base*=1.+.107*grain+.064*amp+.087*stains-.093*joint;
        light+=.041*rim;
    }
    return base*light;
}
#endif
