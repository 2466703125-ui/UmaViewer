# Execute the production house and Batch emitters in memory with the same
# managed Vector3, Color32 and Mathf as the Windows Player. No scene or
# Physics world is loaded. The Player handles full controller acceptance.
param(
    [string]$Module='C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor\Data\PlaybackEngines\WindowsStandaloneSupport\Variations\mono\Managed\UnityEngine.CoreModule.dll'
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$architecture=Get-Content -LiteralPath (Join-Path $root 'Assets\Scripts\HanshinArchitecture.cs') -Raw
$houses=Get-Content -LiteralPath (Join-Path $root 'Assets\Scripts\ChukyoInfieldHouses.cs') -Raw
$cs=@"
using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;
public static class ChukyoHouseReview {
    const int MapWidth=4096,MapHeight=2560;
    static readonly V N=new V(.30465f,0,.95246f),Y=V.up;
"@
$cs+=$architecture.Substring($architecture.IndexOf('static Color32 Color'),$architecture.IndexOf('internal Mesh Mesh(')-$architecture.IndexOf('static Color32 Color'))
$cs+='} sealed class Sector {internal readonly Batch view=new Batch(),floor=new Batch(); }'
$cs+=@"
    // Distance from a fixed point on the hedge-side path to the first shell.
    // Use render triangles so an accidental hidden collider cannot help.
    static float Cast(Batch m,V from,V direction){
        float nearest=float.PositiveInfinity;
        for(int i=0;i<m.ix.Count;i+=3){
            V a=m.p[m.ix[i]],b=m.p[m.ix[i+1]]-a,c=m.p[m.ix[i+2]]-a;
            V p=V.Cross(direction,c),t=from-a,q=V.Cross(t,b);
            float det=V.Dot(b,p);
            if(Math.Abs(det)<1e-8f)continue;
            float u=V.Dot(t,p)/det,v=V.Dot(direction,q)/det;
            float d=V.Dot(c,q)/det;
            if(u>=0&&v>=0&&u+v<=1&&d>=0&&d<nearest)nearest=d;
        }
        return nearest;
    }

    public static string Check(){
        string result="";int total=0;
        byte[] texture=new byte[MapWidth*MapHeight*4];
        var houses=ChukyoHouse.Build();
        if(houses.Count!=7)throw new Exception("Expected seven groups");
        foreach(var house in houses){
            house.Deck();
            var m=house.sector.view;
            int triangles=0;
            for(int i=0;i<m.ix.Count;i+=3){
                Color32 a=m.color[m.ix[i]],b=m.color[m.ix[i+1]],c=m.color[m.ix[i+2]];
                if(a.a!=5)continue;
                triangles++;
                int det=(a.r-b.r)*(a.g-c.g)-(a.r-c.r)*(a.g-b.g);
                if(Math.Abs(det)!=65025||b.b!=a.b||c.b!=a.b)
                    throw new Exception("Bad window coordinates "+house.label);
            }
            result+="UV "+house.label+" quads="+triangles/2+"\n";
            if(house.label=="West workshop"){
                V eye=house.Origin+Y*1.5f;
                float rear=Cast(m,eye,-house.u),shutter=Cast(m,eye,house.u);
                float slab=Cast(house.sector.floor,eye,-Y);
                if(!float.IsPositiveInfinity(rear)||shutter<14.9f||shutter>15.59f||Math.Abs(1.302f-slab)>.001f)
                    throw new Exception("Check the open end, floor or lining in the workshop");
                result+="West hall rear="+rear+" shutter="+shutter+" slab="+(1.5f-slab)+"\n";
            }
            if(house.label=="West workshop"){
                for(float x=-21;x<13;x+=.2f)foreach(float y in new[]{.47f,1.2f,1.84f}){
                    V p=house.Origin+house.u*x+Y*y;
                    float front=Cast(m,p,house.u);
                    float back=Cast(m,p,-house.u);
                    if(front<1.8f||!float.IsPositiveInfinity(back))throw new Exception("Workshop obstructed");
                }
            }
            if(m.p.Count==0||m.p.Count!=m.color.Count||m.p.Count!=m.norm.Count||m.ix.Count%3!=0)
                throw new Exception(house.label+" invalid vertex streams");
            house.Project(texture);
            float min=float.MaxValue;
            V lo=m.p[0],hi=lo;
            for(int i=0;i<m.ix.Count;i+=3){
                V a=m.p[m.ix[i]],b=m.p[m.ix[i+1]],c=m.p[m.ix[i+2]];
                V n=V.Cross(b-a,c-a);
                float area=n.magnitude*.5f;
                min=Math.Min(min,area);
                if(area<=1e-7f||float.IsNaN(area)||float.IsInfinity(area)||V.Dot(n,m.norm[m.ix[i]])<=0)
                    throw new Exception(house.label+" invalid face "+i/3);
                lo=V.Min(lo,V.Min(a,V.Min(b,c)));
                hi=V.Max(hi,V.Max(a,V.Max(b,c)));
            }
            total+=m.ix.Count/3;
            result+=house.label+" triangles="+m.ix.Count/3+" minArea="+min+
                " xyzMin="+lo.x+","+lo.y+","+lo.z+" xyzMax="+hi.x+","+hi.y+","+hi.z+"\n";
            if(house.label=="Park lodge"){
                V d=new V(.052336f,0,-.998630f);
                foreach(var p in new[]{new V(121.99778f,.25f,-49.59067f),new V(133.99908f,.25f,-49.00352f)}){
                    float expected=p.x<130?.64771f:.60595f;
                    float plinth=Cast(m,p,d),wall=Cast(m,p+Y,d);
                    result+="path at "+p.x+" plinth="+plinth+" wall="+wall+"\n";
                    if(Math.Abs(plinth-expected)>.002f||Math.Abs(wall-plinth-.035f)>.002f)
                        throw new Exception("Unexpected projection into the hedge-side path");
                }
            }
        }
        int shaded=0;
        for(int i=0;i<texture.Length;i+=4)if(texture[i]>0)shaded++;
        if(shaded==0)throw new Exception("Missing roof depths");
        return result+"total="+total+" verticalRoofSamples="+shaded;
    }
"@
$cs+=$houses.Substring($houses.IndexOf('sealed class ChukyoHouse {'))
[void][System.Reflection.Assembly]::LoadFrom($Module)
Add-Type -TypeDefinition $cs -ReferencedAssemblies @('System.Collections','System.Runtime','netstandard',$Module)
[ChukyoHouseReview]::Check()
