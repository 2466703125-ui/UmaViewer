using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

// Only the two measured triangles at the sill are removed from the live
// prefab. Do not persist a changed bundle or change any stock mesh in place.
internal sealed partial class HanshinDetail {
    internal static V FuchuLane(float u,float n,float h) =>
        new V(.99939083f*u-.0348995f*n,h,.0348995f*u+.99939083f*n);
}

internal sealed partial class HanshinArchitecture {
    const string GateSkin="04 Forecourt | gallery linings and handrails";
    const string Subsoil="06 Hyogo | terrain";
    static bool ParadeLayer(string name)=>name=="01 Tokyo | Parade court and two level entry"||
        name=="01 Tokyo | Parade ring and railings"||name=="02 Tokyo | Pedestrian approach and ring furniture";

    // The forecourt overlay contains two sliding leaves and a rubber sill
    // in addition to the stock closure. Retain the original steel jambs.
    // Hyogo's coarse DEM under the plaza is visual only, buried below the
    // opaque slab. Excise the samples crossing the new concrete shell.
    static byte[] ClearGate(byte[] raw,string group,bool solids){
        int[] spans;
        if(group==GateSkin){
            if(raw.Length!=(solids?9228:18368)*12)throw new InvalidDataException("Forecourt revision");
            spans=solids?new[]{6156,6191,6204,6227,6240,6251}:new[]{10558,10701,10714,10845,10858,10881};
        }else if(group==Subsoil&&!solids){
            if(raw.Length!=182432*12)throw new InvalidDataException("Hyogo terrain revision");
            spans=new[]{
                89740,89747,90266,90266,90268,90271,90273,90273,90340,90351,90353,90353,90870,90877,
                90944,90944,90946,90952,90954,90957,91474,91481,92078,92083,92670,92673,93274,93277,
                93876,93881,93930,93931,93978,93981,94480,94480,94482,94485,94528,94535,94537,94537,
                94582,94582,94584,94585,95086,95089,95126,95139,95180,95185,95188,95189,95191,95191,
                95670,95671,95676,95677,95679,95679,95730,95730,95732,95739,95792,95795,96274,96283,
                96342,96343,96396,96399,96878,96885,96946,96947,96949,96949,97550,97550,97552,97553,
                98156,98157,98164,98165,98167,98167,98760,98763,98765,98765,98768,98768,98770,98771,
                99360,99369,99397,99397,99958,99958,99960,99961,99966,99969,99996,100001,100564,100569,
                100594,100605,101196,101205,101800,101800,101802,101803,102406,102407,102409,102409,102412,102415,
                103010,103019,103021,103021,103614,103614,103616,103619,182360,182361,182390,182399};
        }else return raw;
        int size=raw.Length;
        for(int i=0;i<spans.Length;i+=2)size-=(spans[i+1]-spans[i]+1)*12;
        var trimmed=new byte[size];int pos=0,outpos=0;
        for(int i=0;i<spans.Length;i+=2){
            int amount=spans[i]*12-pos;
            Buffer.BlockCopy(raw,pos,trimmed,outpos,amount);outpos+=amount;
            pos=(spans[i+1]+1)*12;
        }
        Buffer.BlockCopy(raw,pos,trimmed,outpos,raw.Length-pos);
        return trimmed;
    }
    void HorseLayer(Material glass){
        var file=Resources.Load<TextAsset>(Fuchu?"TokyoHorseway":"HanshinHorseway");
        if(!file)throw new InvalidDataException("Horse passage missing");
        try{ ReadDistrict(file,glass,true); }
        finally{Resources.UnloadAsset(file);}
        var links=Resources.Load<TextAsset>(Fuchu?"TokyoLinks":"HanshinLinks");
        if(!links)throw new InvalidDataException("Missing infield links");
        try{ReadDistrict(links,glass,true);}
        finally{Resources.UnloadAsset(links);}
    }
    // Only the shelter channel changes. This also fills below-grade gaps
    // where the original atlas had no raised canopy above open ground.
    void OpenCourtSky(byte[] rgba){
        int w=Fuchu?MapWidth:2048,h=Fuchu?MapHeight:1024;
        float xa=Fuchu?-157:118,xb=Fuchu?-126:154,n=Fuchu?310.1f:300.7f;
        V Pos(float a,float b)=>Fuchu?HanshinDetail.FuchuLane(a,b,0):SapporoWalkSurface.HanshinCoord(a,b);
        V l=Pos(xa,n),r=Pos(xb,n),u=Pos(1,0),v=Pos(0,1);
        float ox=Fuchu?960:60,oz=Fuchu?288:40,dx=.375f,dz=Fuchu?.375f:.5f;
        InfieldCover(rgba,w,h,ox,oz,dx,dz);
        // The public walkways above the new roof remain exposed to rain:
        // the conservative soffit height is below their walking surface.
        void Cover(float u0,float u1,float n0,float n1,byte floor){
            V a=Pos(u0,n0),b=Pos(u1,n1),c=Pos(u1,n0),d=Pos(u0,n1);
            var rect=new Bounds(a,V.zero);rect.Encapsulate(b);rect.Encapsulate(c);rect.Encapsulate(d);
            int right=(int)((rect.max.x+ox)/dx)+1,top=(int)((rect.max.z+oz)/dz)+1;
            for(int j=(int)((rect.min.z+oz)/dz);j<top;j++)for(int i=(int)((rect.min.x+ox)/dx);i<right;i++){
                if((uint)i>=w||(uint)j>=h)continue;
                V p=new V((i+.5f)*dx-ox,0,(j+.5f)*dz-oz);
                float x=V.Dot(p,u),z=V.Dot(p,v);
                if(x<u0||x>u1||z<n0||z>n1)continue;
                int k=4*(j*w+i);if(rgba[k]<floor)rgba[k]=floor;
            }
        }
        if(Fuchu){
            Cover(-191.6f,-179.84f,223.53f,227.53f,19);
            Cover(-192.03f,-184.9f,225.57f,310.6f,19);
            Cover(-190.4f,-157,307.98f,312.21f,19);
        }else{
            Cover(166.87f,171.45f,235.09f,255,32);
            Cover(107,169.17f,254.72f,259.28f,32);
            Cover(104.77f,109.28f,255,300.7f,32);
            Cover(107,118,298.41f,302.99f,32);
        }
        for(int j=(int)((Mathf.Min(l.z,r.z)+oz-4)/dz);j<(int)((Mathf.Max(l.z,r.z)+oz+4)/dz);j++){
            for(int i=(int)((l.x+ox-4)/dx);i<(int)((r.x+ox+4)/dx);i++){
                if((uint)i>=w||(uint)j>=h)continue;
                V p=new V((i+.5f)*dx-ox,0,(j+.5f)*dz-oz);
                float a=V.Dot(p,u);
                if(a>xa&&a<xb&&Mathf.Abs(V.Dot(p,v)-n)<(Fuchu?2:2.2f))rgba[4*(j*w+i)]=0;
            }
        }
    }
}
