using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// The course mesh has its own event stage, playscapes, stable and path network.
// Add the rails, canopy trees and working display in native world coordinates.
internal sealed partial class HanshinArchitecture {
    void LoadChukyoPark(HanshinDetail d,MeshFilter[] native){
        var panel=native.Single(f=>f.name=="monitor_A").GetComponent<Renderer>();
        if(V.Distance(panel.bounds.center,d.BoardFocus)>.2f)throw new InvalidDataException("Chukyo monitor moved");
        var sheet=Resources.Load<TextAsset>("Chukyo/VisionAtlas");
        var shader=Resources.Load<Shader>("HanshinVision");
        var atlas=Own(new Texture2D(2,2,TextureFormat.RGBA32,true,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4});
        try{
            if(!sheet||!shader||!shader.isSupported||!atlas.LoadImage(sheet.bytes,true))throw new InvalidDataException("Missing Chukyo timing artwork");
        }finally{if(sheet)Resources.UnloadAsset(sheet);}
        d.HideChukyo(panel);
        vision=Own(new Material(shader){mainTexture=atlas});
        var display=Own(new Mesh{name="Chukyo split timing"});
        var pos=new List<V>();var uv=new List<Vector2>();var indices=new List<int>();
        // Stack the guide and split fields to match the 24.61 m by 13.95 m socket.
        void Frame(float y,float left,float right){
            int k=pos.Count;
            V c=d.BoardFocus+Y*y+V.forward*.056f,x=V.right*12.30f,b=Y*3.48f;
            pos.AddRange(new[]{c+x-b,c+x+b,c-x+b,c-x-b});
            uv.AddRange(new[]{new Vector2(left,0),new Vector2(left,1),new Vector2(right,1),new Vector2(right,0)});
            indices.AddRange(new[]{k,k+1,k+2,k+2,k+3,k});
        }
        Frame(3.48f,0,1056/2048f);Frame(-3.48f,1056/2048f,1);
        display.SetVertices(pos);display.SetUVs(0,uv);display.SetTriangles(indices,0);display.UploadMeshData(true);
        var board=new GameObject("Chukyo live monitor");board.transform.SetParent(transform,false);
        board.AddComponent<MeshFilter>().sharedMesh=display;
        var r=board.AddComponent<MeshRenderer>();r.sharedMaterial=vision;r.shadowCastingMode=ShadowCastingMode.Off;
        ResetVision();
        var cells=new Dictionary<Vector2Int,Sector>();
        var rng=new System.Random(70315);
        int trees=0;
        void TreeAt(V foot,float h,float width){
            var key=new Vector2Int(Mathf.FloorToInt(foot.x/74),Mathf.FloorToInt(foot.z/74));
            if(!cells.TryGetValue(key,out var cell))cells[key]=cell=new Sector();
            float f=(float)rng.NextDouble()*6.283f;
            int[] greens={0x6b853b,0x648444,0x4c713a,0x52713f,0x68833f,0x425c30,0x798b50};
            int index=rng.Next(greens.Length);
            float rad=Mathf.Clamp(h*.015f,.065f,.31f);
            float crown=Mathf.Min(h*.42f,width*.42f);
            var bark=Color(0x624e3b,25);
            var a=foot-Y*.22f;var b=foot+Y*(h*.62f);
            cell.view.Tube(a,b,rad,9,bark);cell.wall.Tube(a,b,rad,9,bark);
            for(int j=0;j<7;j++){
                float lon=f+j*2.4f;
                V side=new V(Mathf.Cos(lon),0,Mathf.Sin(lon));
                V center=foot+Y*h*(.43f+j*.073f)+side*crown*(.61f-j*.07f);
                cell.view.Tube(foot+Y*h*(.28f+.046f*j),center,rad*.42f,5,bark,false);
                int color=greens[(index+(j==6?1:0))%greens.Length];
                if(h<6&&index==4)color=0xd9b4b3;
                var leaf=Color(color,18);
                V Crown(int m,int i){
                    float lat=(m-2)*Mathf.PI*.25f,ang=lon+(i%8)*Mathf.PI*.25f+(m%2)*.35f;
                    float r=crown*(.57f-.012f*j)*Mathf.Cos(lat)*(1+.12f*Mathf.Sin(i*71+j*39));
                    return center+new V(r*Mathf.Cos(ang),h*.165f*Mathf.Sin(lat),r*Mathf.Sin(ang));
                }
                for(int m=0;m<4;m++)for(int i=0;i<8;i++){
                    V t=Crown(m,i),u=Crown(m,i+1),v=Crown(m+1,i+1),w=Crown(m+1,i);
                    V n=(t+u+v+w)*.25f-center;
                    if(m!=0)cell.view.Tri(t,u,v,leaf,n);
                    if(m!=3)cell.view.Tri(t,v,w,leaf,n);
                }
            }
            trees++;
        }
        foreach(var f in native){
            if(!f.transform.parent||!f.transform.parent.name.StartsWith("trees_pack",StringComparison.Ordinal))continue;
            var src=f.GetComponent<Renderer>();
            if(!src||!src.enabled)continue;
            var b=src.bounds;var p=b.center;p.y=b.min.y;
            float u=p.x*.996195f+p.z*.087156f,n=p.z*.996195f-p.x*.087156f;
            d.HideChukyo(src);
            float railU=.990268f*p.x-.139173f*p.z,railN=.139173f*p.x+.990268f*p.z;
            if((u> -234 && u< -4 && n>71 && n<180)||(railU>74 && railU<144 && railN>96 && railN<111.5f))continue;
            if(b.size.y>1.2f)TreeAt(p,Mathf.Min(b.size.y,18),Mathf.Max(b.size.x,b.size.z));
        }
        for(int i=0;i<8;i++)TreeAt(new V(163.5f+4.8f*i,.01f,-155.5f),5.3f+i%3*.68f,5.1f);
        for(int i=0;i<8;i++)TreeAt(new V(22+6.4f*i,.01f,-57.7f+.24f*i),4.7f+.63f*(i%3),4.4f);
        foreach(var cell in cells)Flush("Chukyo | grove "+cell.Key,cell.Value);
        ChukyoRings();
        Debug.Log($"[ChukyoPark] {trees} rooted woody plants in {cells.Count} groups, two riding rings, live local timer");
    }
    void ChukyoRings(){
        var s=new Sector();
        // Two fenced exercise pens beside the stable. Leave walk-through
        // openings on the return path, including the ends of the top rails.
        void Rail(V a,V b,float radius,Color32 color){
            s.view.Tube(a,b,radius,8,color);s.wall.Tube(a,b,radius,8,color);
        }
        for(int pen=0;pen<2;pen++){
            float x=280+pen*38;
            V P(int i,float h){
                float a=i*Mathf.PI/16;
                return new V(x+16*Mathf.Cos(a),h,-107+20*Mathf.Sin(a));
            }
            for(int j=0;j<32;j++){
                if(j==8)continue; // No centre post in the opening between 7 and 9.
                var paint=Color(j%4==0?0xeeede0:0xfaf9f4,2);
                Rail(P(j,-.08f),P(j,1.21f),.069f,paint);
                if(j==7)continue;
                foreach(float h in new[]{.52f,1.09f})Rail(P(j,h),P(j+1,h),.051f,paint);
            }
        }
        Flush("Chukyo | pony walks",s);
    }
}
