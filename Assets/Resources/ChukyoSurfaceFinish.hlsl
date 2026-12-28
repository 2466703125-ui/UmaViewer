#ifndef CHUKYO_SURFACE_FINISH
#define CHUKYO_SURFACE_FINISH
// This code is compiled into the Chukyo material variant only.
sampler2D _Aggregate0, _Aggregate1, _Aggregate2, _ChukyoTimber;

float3 chukyoFinish(float3 c, float3 w, float3 n, float3 v, float k, float2 st)
{
    if(k==9||k==5||k==18||k==19||k==25||k==27||k==57)return c;
    float range=distance(_WorldSpaceCameraPos,w);
    float close=1.-smoothstep(28.,134.,range);
    float2 outward=float2(n.z,-n.x);
    float2 plane=abs(n.y)>.66?st:float2(dot(w.xz,outward),w.y);
    float px=max(length(ddx(plane)),length(ddy(plane)));
    float detail=1.-smoothstep(.013,.21,px);
    float day=(1.-_SapporoTime.z)*(1.-.72*_SapporoWeather.x);
    float wet=courseWetness();
    float3 sun=courseSun();
    float rim=pow(1.-saturate(abs(dot(v,n))),3.);
    if(k==30. && abs(n.y)<.4){
        // Respect the wall's local tangent. Add reveals, inset blinds,
        // sills, split glazing and a darker line beneath each floor.
        float2 wall=plane*float2(.4,1./3.16);
        float2 a=frac(wall)-.5;
        float2 edge=abs(a)-float2(.285,.246);
        float dist=max(edge.x,edge.y);
        float aa=max(.0015,min(.122,px*.22));
        float sill=(1.-smoothstep(.025-aa,.025+aa,abs(a.y+.257)))*(1-smoothstep(.294,.31,abs(a.x)));
        float pane=1.-smoothstep(-aa,aa,dist);
        float casing=1.-smoothstep(.016-aa,.016+aa,abs(dist));
        float post=(1.-smoothstep(.009-aa,.009+aa,abs(a.x)))*pane;
        float ambient=hash(floor(wall));
        float blind=step(.47,ambient)*smoothstep(.181,.204,a.y+ambient*.24);
        float3 sky=lerp(float3(.182,.263,.284),float3(.54,.66,.75),saturate(reflect(-v,n).y+.21));
        float ledge=.14*(1-smoothstep(.02,.044,abs(a.y+.32)));
        float form=smoothstep(.008,.058,min(.5-abs(a.y),.5-abs(a.x)));
        c*=1.-.09*(1-form)*detail-ledge*detail;
        c=lerp(c,sky*(.79+.26*ambient),pane*day*(.16+rim*.49));
        c=lerp(c,float3(.526,.51,.452),pane*blind*.50*day);
        c=lerp(c,float3(.172,.191,.211),saturate(casing+post)*detail*.86);
        c+=sill*float3(.135,.126,.108)*detail;
        return c;
    }
    if(k==32){
        float2 canopy=w.xz+w.y*float2(.51,-.748);
        float clump=fieldNoise(canopy*1.41);
        float sprays=fieldNoise(canopy*5.9);
        float scale=1.-smoothstep(.065,.62,px);
        float edge=1.-abs(dot(n,v));
        float density=.58*clump+.42*lerp(.5,sprays,scale);
        clip(density-(.092+.33*edge*edge)*scale);
        c*=.746+.32*clump+.164*lerp(.5,sprays,scale)+.105*n.y;
        return lerp(c,float3(.57,.625,.61),smoothstep(80.,375.,range)*.21);
    }
    if(close<.004 && k!=31)return c;
    if(k==2||k==3||k==54||k==61){
        // Fine powder coating and brushed edges on handrails, doors and desks.
        float brush=fieldNoise(plane*float2(8.,147.))-.5;
        float glint=pow(saturate(dot(n,normalize(v+sun))),46.);
        float bead=hash(floor(plane*169.))-.5;
        return c*(1.+(.054*brush+.074*bead)*detail*close)
            +(glint*(.035+.029*wet)*day+.023*rim)*close;
    }
    if(k==10){
        float2 train=float2(dot(w.xz,float2(.990268,-.139173)),dot(w.xz,float2(.139173,.990268)));
        bool deck=n.y>.98 && abs(w.y-1.234)<.013 && abs(train.y-103.93)<1.75 && abs(train.x-108.65)<32.31;
        if(deck)plane=train;
        float2 p=plane*float2(.43,.92);
        float3 cedar=tex2D(_ChukyoTimber,p).rgb;
        float3 finished=.79+.47*cedar;
        if(deck){
            float board=floor(plane.y/.178);
            float2 grid=float2(plane.x+1.23*frac(board*.5),plane.y)/float2(2.46,.178);
            float2 d=abs(frac(grid+.5)-.5)*float2(2.46,.178);
            float joint=1.-smoothstep(.0015,.0035+min(.012,px),min(d.x,d.y));
            float nail=length(d-float2(.036,.031));
            float pin=1.-smoothstep(.003,.006+min(.004,px),nail);
            finished*=1.+.16*(hash(floor(grid))-.5)-.45*joint*(1.-smoothstep(.013,.052,px));
            finished+=.19*pin*(1.-smoothstep(.003,.011,px));
        }
        return c*lerp(1.,finished,close*detail);
    }
    if(k==31){
        float3 mottled=c*(.937+.135*fieldNoise(w.xz*.71));
        return lerp(c,mottled,1-smoothstep(65.,420.,range));
    }
    float2 tile=plane*.5;
    float2 grain=tex2D(_Aggregate1,tile).xy*2.-1.;
    float2 pores=tex2D(_Aggregate2,tile).rg;
    float luma=tex2D(_Aggregate0,tile).g-.44;
    float area=fieldNoise(plane*.64)-.5;
    float finish=(k==1||k==7||k==50||k==51||k==53||k==58)?1.:.55;
    float3 h=normalize(v+sun);
    float relief=dot(grain,float2(h.x,h.z));
    float floorShade=1.;
    if(abs(n.y)<.45){
        // Rain-washed concrete and plaster have a vertical runoff direction.
        float streak=fieldNoise(plane*float2(8.,.74))-.5;
        floorShade-=.095*streak*(.6+wet);
    }
    float3 patina=c*(1.+luma*.261+.051*area+.091*relief-.153*(1.-pores.x))*floorShade;
    patina+=.025*rim*(1.-pores.y)*day;
    return lerp(c,patina,finish*close);
}
#endif
