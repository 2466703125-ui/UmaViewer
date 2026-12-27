Shader "Course/ChukyoPaving" {
Properties {
    _BaseMap("Survey zoning",2D)="white"{}
    _Asphalt0("Road diffuse",2D)="white"{}
    _Asphalt1("Road normal",2D)="gray"{}
    _Asphalt2("Road ARM",2D)="white"{}
    _Grass0("Lawn diffuse",2D)="white"{}
    _Grass1("Lawn normal",2D)="gray"{}
    _Grass2("Lawn ARM",2D)="white"{}
    _Aggregate0("Aggregate diffuse",2D)="white"{}
    _Aggregate1("Aggregate normal",2D)="gray"{}
    _Aggregate2("Aggregate ARM",2D)="white"{}
    _Sand("Footing",2D)="white"{}
    _MeadowRim("Edge reserve",2D)="white"{}
    _Occlusion("Footprints",2D)="black"{}
}
SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry+1"}
 Pass {
 Cull Off ZWrite On ZTest LEqual
 CGPROGRAM
 #pragma target 4.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 #include "SapporoStudy/Cycle.hlsl"
 #include "SapporoStudy/Wind.hlsl"
 sampler2D _BaseMap,_Asphalt0,_Asphalt1,_Asphalt2,_Grass0,_Grass1,_Grass2;
 sampler2D _Aggregate0,_Aggregate1,_Aggregate2,_Sand,_Occlusion,_MeadowRim;
 struct Data{float4 vertex:POSITION;float4 uv:TEXCOORD0;};
 struct Out{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float4 uv:TEXCOORD1;};
 Out vert(Data v){
     Out o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.p=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.uv=v.uv;
     return o;
 }
 float h2(float2 p){
    float3 h=frac(p.xyx*float3(.1031,.1030,.0973));
    h+=dot(h,h.yxz+33.33);
    return frac((h.x+h.y)*h.z);
 }
 float n2(float2 p){
    float2 a=floor(p),t=frac(p);t=t*t*(3-2*t);
    return lerp(lerp(h2(a),h2(a+float2(1,0)),t.x),
                lerp(h2(a+float2(0,1)),h2(a+1),t.x),t.y);
 }
 float sdBox(float2 p,float2 extent){
    float2 d=abs(p)-extent;
    return min(max(d.x,d.y),0.)+length(max(d,0.));
 }
 float band(float d,float a,float blur){
    return 1.-smoothstep(a-blur,a+blur,abs(d));
 }
 float3 panels(float3 c,float2 pos,float2 size,float grout,float shift,float pix){
    float2 tile=pos/size;
    tile.x+=floor(tile.y)*shift;
    float2 d=abs(frac(tile+.5)-.5)*size;
    float gap=min(d.x,d.y);
    float aa=clamp(.60*pix,.00065,.02);
    float edge=1-smoothstep(grout-aa,grout+aa,gap);
    float chamfer=band(gap-grout-.0025,.0019,aa);
    float tint=h2(floor(tile))-.5;
    float nearSeam=1-smoothstep(.018,.18,pix);
    float glint=.08*sign(d.x-d.y+.0001);
    return c*(1+nearSeam*(-.34*edge+glint*chamfer)+.097*tint*(1-smoothstep(.11,.73,pix)));
 }
 float3 service(float3 c,float2 uv,float2 st,float pix,float day,float wet,float3 eye,float3 sun){
    // Shared longitudinal stationing. Both half and full survey spans use
    // the same 20 lids per strip. Cast channels have two rows of slots.
    float s=(uv.x-703.45)/287.98;
    float y=uv.y;
    float u=s*20;
    float aa=clamp(pix,.0008,.043);
    float resolved=1-smoothstep(.015,.107,pix);
    float grit=h2(floor(st*130))-.5;
    float shade=n2(st*1.32)-.5;
    float across=(y-1169.53)*.0837;
    float dusty=1-smoothstep(1145.,1179.,y+shade*3.2);
    float wheel=band(across-1.8,.16,.31)+band(across-3.42,.16,.31);
    c*=1-.052*wheel;
    c=lerp(c,float3(.574,.50,.401)*(1+.11*shade+.24*grit*resolved),.82*dusty);
    float a=abs(y-1141.)*.065;
    c*=1-.22*exp(-abs(a-.387)*21.)-.20*exp(-abs(y-1253.5)*1.12);
    // Resolve each grate slot only when it projects to several pixels.
    float slotFade=1.-smoothstep(.22,.55,19.*fwidth(u));
    float seam=min(frac(u),1.-frac(u));
    [branch] if(a<.42){
        float2 q=float2(frac(u)-.5,(y-1141)*.065);
        float rim=band(a-.355,.018,aa);
        float edge=band(a-.375,.005,aa);
        float2 repeated=float2(frac(q.x*19.)-.5,q.y);
        float slotDist=sdBox(float2(repeated.x*.048,abs(repeated.y)-.158),float2(.011,.119));
        float openArea=1.-smoothstep(-aa,aa,slotDist);
        float rib=band(slotDist-.002,.002,aa);
        float grip=1-smoothstep(.391-aa,.407+aa,abs(q.x));
        float boltDist=length(abs(q)-float2(.442,.262));
        float bolt=band(boltDist,.023,aa);
        float steel=pow(saturate(dot(normalize(sun+eye),float3(0,1,0))),24);
        float3 metal=float3(.262,.272,.268)*(1+shade*.17+grit*.34*resolved+.16*(h2(floor(u))-.5));
        metal*=1-(1-smoothstep(.006-aa,.01+aa,seam))*.62*resolved;
        metal*=1+grip*(lerp(-.28,-.84*openArea+.34*rib,resolved*slotFade));
        metal+=float3(.083,.079,.067)*rim+(.065*steel+.048*wet)*day;
        metal+=(.152*bolt-.228*band(boltDist,.009,aa)+.112*edge)*resolved;
        c=lerp(c,metal,1-smoothstep(.38-aa,.387+aa,a));
    }
    [branch] if(y>1252.){
        float tint=h2(floor(u))-.5;
        float3 kerb=float3(.74,.726,.670)*(1.+.115*tint+.085*shade+.20*grit*resolved);
        kerb*=1.-.26*band(y-1254,.4,aa*12.)+.083*band(y-1254.4,.18,aa*12.);
        kerb*=1.-.43*band(seam,.005,aa)*resolved;
        kerb*=1.-.29*band(y-1255.7,.11,aa*12.);
        c=lerp(c,kerb,smoothstep(1253-aa*8,1254+aa*8,y));
    }
    return c;
 }
 float3 stableYard(float3 paved,float3 stone,float2 q,float grain,float pix,float wet){
    float2 d=q-float2(250.5,-99);
    float sandEdge=min(q.x-253.8,min(-88.85-q.y,q.y+168.));
    float glaze=1-smoothstep(0.,.13,abs(sandEdge));
    float2 lane=float2(q.x-230.05,q.y+86.85);
    float edge=min(abs(lane.x),abs(lane.y));
    float3 wash=panels(stone*float3(1.03,1.01,.98),q,float2(2.9,3.1),.006,0.,pix);
    float strip=1-smoothstep(.22,.24,edge);
    float3 result=lerp(wash,paved*.89,1-smoothstep(.34,.37,min(lane.x,-lane.y)));
    result=lerp(result,panels(stone*1.23,q.yx,float2(.72,.52),.005,0.,pix),strip);
    float s=floor((d.y+9.)/4.32);
    float2 pad=float2(d.x,frac((d.y+9.)/4.32)*4.32-2.16);
    float box=sdBox(pad,float2(2.1,1.83));
    float aa=clamp(pix,.002,.059);
    if(s>=0. && s<4.){
        float3 rubber=float3(.165,.303,.264)*(1+grain*.16+.14*(n2(q*.91)-.5));
        float2 r=abs(frac(pad*17.)-.5);
        rubber*=1+.15*(1-smoothstep(.005,.03,pix))*(1-smoothstep(.27,.35,length(r)));
        result=lerp(result,stone*1.19,1-smoothstep(.18-aa,.18+aa,box));
        result=lerp(result,rubber,1-smoothstep(-aa,aa,box));
        result*=1-.25*band(box,.009,aa);
    }
    float2 drift=q*float2(.59,.53);
    float sand=tex2D(_Sand,drift).r;
    float raking=.040*sin(q.y*67.+1.21*n2(q*.81))*(1-smoothstep(.014,.081,pix));
    float undulation=(n2(q*.54)-.5)*.14+(n2(q*1.81)-.5)*.126;
    float rake=n2(q*float2(.295,4.5))-.5;
    float3 ring=float3(.669,.541,.395)*(.69+.54*sand+.146*grain+raking+undulation+.091*rake);
    [unroll] for(int j=0;j<2;j++){
        float2 v=q;
        v=float2(v.x*.996195-v.y*.087156,v.x*.087156+v.y*.996195);
        float2 radii=(v-float2(280+j*38,-107))/float2(16,20);
        float f=(length(radii)-1.)*18;
        ring*=1.-.225*band(f+1.68,.62,.72)-.225*exp(-2.45*abs(f));
    }
    result=lerp(result,ring,smoothstep(-.02,.06,sandEdge));
    // Mitred perimeter drains and a narrow bedding band at the apron.
    float curbWidth=band(sandEdge,.109,aa);
    float screw=1-smoothstep(.014,.029+aa,length(float2(frac(q.y*1.12)-.5,sandEdge+.057)));
    float3 kerb=panels(stone*1.11,q.yx,float2(.87,.45),.007,0,pix)*(1.-.296*screw);
    return lerp(result,kerb,curbWidth*.98+glaze*.02);
 }
 float4 frag(Out i):SV_Target{
    float3 p=i.p;
    float3 eye=normalize(_WorldSpaceCameraPos-p);
    float3 sun=courseSun();
    float2 q=float2(dot(p.xz,float2(.996195,.087156)),dot(p.xz,float2(-.087156,.996195)));
    float2 st=q;
    float2 atlas=i.uv.xy*float2(2048.,-2048.)+float2(0.,2048.);
    float3 base=tex2D(_BaseMap,i.uv.xy).rgb;
    float k=round(i.uv.z);
    float3 normal=cross(ddy(p),ddx(p));
    normal*=rsqrt(max(1e-16,dot(normal,normal)));
    if(k>7.5)st=float2(dot(q,abs(normal.x)>abs(normal.z)?float2(0,1):float2(1,0)),p.y);
    float2 dx=ddx(st),dy=ddy(st);
    float pix=max(length(dx),length(dy));
    float fine=1-smoothstep(.003,.041,pix);
    float wet=courseWetness();
    float day=(1.-_SapporoTime.z)*(1.-.65*_SapporoWeather.x);
    float grain=(h2(floor(st*164))-.5)*fine;
    float mottling=n2(st*.35)-.5;
    float2 cuv=st*.5;
    float3 ca=tex2D(_Aggregate0,cuv).rgb;
    float2 cn=tex2D(_Aggregate1,cuv).xy*2-1;
    float2 car=tex2D(_Aggregate2,cuv).rg;
    float cb=tex2D(_Aggregate0,st.yx*.174).g;
    float3 stone=float3(.635,.618,.587)*(.992+.42*(ca.g-.43)+.31*(cb-.43)+.061*grain+.06*mottling);
    float2 normalMap=cn;
    float2 finish=car;
    float3 c=stone;
    float island=round(i.uv.w);
    float2 rd=st/3.;
    float3 road;
    // Preserve the grain while varying the position of full-scale fissures.
    float2 warp=float2(n2(st*.31),n2(5+st*.28))-.5;
    float2 ra=rd+warp*.38;
    float2 rb=mul(float2x2(.375,.927,-.927,.375),rd)*.81+.23;
    float weight=smoothstep(.23,.78,n2(st*.19+.81));
    float tarA=tex2D(_Asphalt0,ra).g,tarB=tex2D(_Asphalt0,rb).g;
    float tar=lerp(tarA,tarB,weight);
    float2 rn=tex2D(_Asphalt1,ra).xy*2.-1.;
    float2 rar=tex2D(_Asphalt2,ra).rg;
    road=float3(.456,.448,.432)*(1+1.03*(tar-.30)+.18*(ca.g-.43)+grain*.19+mottling*.097);
    if(k==1){
        float2 uv=p.xz*.50;
        float2 uv2=mul(float2x2(.67,.742,-.742,.67),p.xz)*.207;
        float3 green=tex2D(_Grass0,uv).rgb;
        normalMap=tex2D(_Grass1,uv).rg*2.-1.;
        finish=tex2D(_Grass2,uv).rg;
        float layer=tex2D(_Grass0,uv2).g;
        float flecks=green.g-.45;
        float seed=green.g-green.r;
        float gold=n2(q*.187+1.62);
        float cut=sin((q.x+.045*q.y)*1.50)*.021;
        float patchwork=.933+.105*n2(st*.102)+.055*mottling+cut;
        c=lerp(float3(.318,.484,.176),float3(.424,.534,.204),.72*gold);
        c*=patchwork+.74*flecks+.38*(layer-.45)+.29*seed+.14*grain;
        c+=float3(.071,.016,-.013)*smoothstep(.063,.155,-seed);
    }else if(k==2){
        c=service(road,atlas,st,pix,day,wet,eye,sun);
        normalMap=rn;finish=rar;
    }else if(k==3){
        float2 tile=st/float2(.32,.158);
        tile.x+=floor(tile.y)*.5;
        float pick=h2(floor(tile));
        float3 brick=lerp(float3(.666,.481,.378),float3(.843,.77,.632),smoothstep(.1,.84,pick));
        brick=lerp(brick,float3(.50,.374,.31),step(.92,pick));
        c=panels(brick*(.795+.37*ca.g),st,float2(.32,.158),.004,.5,pix);
    }else if(k==4){
        c=lerp(road,stone*float3(.86,.83,.65),.52);
        c*=.93+.13*n2(st*3.6)+grain*.24;
    }else if(k==5){
        c=panels(stone*.92,st,float2(.66,.33),.004,.5,pix);
        float2 lane=abs(frac(st*.0625)-.5)*16.;
        c*=1.-.19*band(lane.y,.17,max(.01,pix));
    }else if(k==6){
        c=road*float3(1.083,1.048,.986);
        normalMap=rn;finish=rar;
    }else if(k==7){
        float tint=base.r-base.g;
        if(island==8)c=stableYard(road,stone,q,grain,pix,wet);
        else if(tint>.045||base.g>base.r+.052){
            float3 rubber=lerp(float3(.369,.521,.422),float3(.708,.479,.349),smoothstep(-.04,.041,tint));
            rubber=lerp(rubber,float3(.61,.226,.186),smoothstep(.101,.254,tint));
            if(base.r-base.b>.22 && tint<.14)rubber=float3(.772,.655,.317);
            c=rubber*(.899+.19*ca.g+.26*grain+.086*mottling);
            c*=1.-.096*band(frac(st.y*.5+.5)-.5,.0016,.0025)*fine;
        }else{
            c=lerp(road,panels(stone,st,float2(1.55,1.55),.005,0,pix),.49);
        }
    }else if(k==8){
        c=panels(stone*float3(.93,.973,.97),st,float2(1.28,.622),.005,0,pix);
        float2 bore=abs(frac(st/float2(.64,.311))-.5)*float2(.64,.311);
        c*=1.-.32*band(length(bore),.018,.005+pix);
        c*=.79+.21*saturate(abs(dot(normal,sun)));
    }else{
        c=lerp(road,stone,.43)*(.68+.55*base.rgb);
    }
    float2 um=(p.xz+float2(448.,320.))/float2(1024.,512.);
    // The retained approaches have six separate UV islands, independent
    // slopes and widths. Only their transverse coordinate drives the drains.
    bool pub=island==2 || island==3;
    if(island>=2 && island<=7){
        float transverse=island==2?(atlas.x-1331.220)/31.908:
                         island==3?(atlas.x-197.782)/14.772:
                         island==4?(atlas.x-33.178)/14.950:
                         island==5?(atlas.x-158.476)/13.732:
                         island==6?(atlas.y-895.181)/39.317:(atlas.y-975.872)/41.574;
        transverse=saturate(transverse);
        float width=island==4?5.69:island==5?6.24:island==6?6.15:island==7?4.59:6.;
        float side=min(transverse,1.-transverse)*width;
        float axis=island==3?(atlas.y-689.85)*.707:
                   island==5?dot(p.xz,float2(-.2588,.9659)):q.x;
        float a=clamp(pix,.001,.034);
        float closeUp=1-smoothstep(.019,.120,pix);
        float2 lanePos=float2(axis,transverse*width);
        float3 lining=stone*(pub?float3(.846,.975,1.029):float3(.798,.683,.601));
        lining=panels(lining,lanePos,pub?float2(.5,.5):float2(.32,.16),.004,pub?0.:.5,pix);
        float channel=band(side-.163,.082,a);
        float groove=band(frac(axis*26.)-.5,.30,min(.39,a*23));
        lining=lerp(lining,float3(.22,.233,.223)*(1.-.56*groove*closeUp),channel);
        if(pub){
            // Mirror the reversed infield UVs. Four raised strips in the
            // tunnel run from -0.47 to -0.376 of its half-width.
            float lateral=(island==3?1.-transverse:transverse)*2.-1.;
            float tactile=(lateral+.47)/.025;
            float ridges=band(frac(tactile+.12)-.5,.38,min(.37,a*11.));
            float3 guide=float3(.798,.644,.309)*(.93+.15*ridges*closeUp-.042*grain);
            lining=lerp(lining,guide,band((lateral+.423)*3.,.141,a));
        }
        c=lining*(1-.21*exp(-side*2.1));
    }
    // Resolve the grass shoulder and narrow soil strip against paved paths.
    if(k==1 || k==7 || k==5 || k==3){
        float border=(tex2D(_MeadowRim,um).r-.5)*5.;
        float chips=(n2(st*8.5)-.5)*.195+(n2(st*1.72)-.5)*.21;
        float wear=border+chips+.078*grain;
        if(k==1) {
            float cut=smoothstep(-.24,.13,wear);
            float3 edge=float3(.394,.402,.191)*(1.+.28*grain+.16*mottling+.11*(ca.g-.41));
            c=lerp(edge,c,.40+.60*cut);
            c*=1.-.102*exp(-abs(wear)*5.3);
        }else if(island<2 || island==8){
            c*=1.-.126*exp(-abs(wear)*7.3);
        }
    }
    float2 groundAO=tex2D(_Occlusion,um).rg;
    float2 ds=(sun.xz/max(.31,sun.y))/float2(1024.,512.);
    float hedge=tex2D(_Occlusion,um+ds*.98).r;
    float house=max(tex2D(_Occlusion,um+ds*1.56).g,tex2D(_Occlusion,um+ds*3.27).g);
    float ao=max(groundAO.r,groundAO.g);
    float shade=max(hedge,house);
    float3 micro=normalize(float3(normalMap.x*.32,1.,normalMap.y*.32));
    float diffuse=dot(micro,sun)-sun.y;
    float gloss=pow(saturate(dot(normalize(eye+sun),micro)),48.);
    float grazing=pow(1.-saturate(dot(micro,eye)),4.);
    float soften=saturate(1.-.60*finish.y);
    c*=1.+.38*day*diffuse-.19*(1.-finish.x);
    c*=1.-.28*ao-.208*shade*day;
    c*=1.-wet*(.14+.10*soften);
    c+=lerp(.013,.105,wet)*day*gloss+.124*wet*soften*grazing*float3(.78,.88,.94);
    float haze=smoothstep(172.,724.,distance(p,_WorldSpaceCameraPos))*.29;
    return float4(lerp(saturate(c),float3(.59,.675,.698),haze),1);
 }
 ENDCG
 }
}
}
