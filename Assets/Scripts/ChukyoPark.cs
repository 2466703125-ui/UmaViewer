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
        PrepareChukyoLeaves();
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
            // Unchanged actual trunk envelope, including the low trees beside
            // the riding rings. Non-solid tips move above the trimmed crown.
            cell.wall.Tube(foot-Y*.22f,foot+Y*(h*.62f),rad,9,Color(0x624e3b,25));
            ChukyoTree(cell.view,foot,h,rad,crown,f,greens,index);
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
        foreach(var cell in cells){
            IndexSprays(cell.Value.view);
            Flush("Chukyo | grove "+cell.Key,cell.Value,false,chukyoLeafSkin);
        }
        ChukyoRings();
        Debug.Log($"[ChukyoPark] {trees} rooted woody plants in {cells.Count} groups, two riding rings, live local timer");
    }
    static void ChukyoTree(Batch b,V stem,float height,float radius,float crown,float phase,int[] greens,int tint){
        V Side(float a)=>new V(Mathf.Cos(a),0,Mathf.Sin(a));
        V Level(float h)=>stem+Y*(h*height);
        var oak=Color(0x715842,1);
        // Smooth normals over each tube. A slight spiral breaks up the bark
        // grain on the short fork between each main branch and its two tips.
        void Bough(V a,V z,float root,float tip,int sides,float angle){
            V d=(z-a).normalized;
            V x=V.Cross(d,Mathf.Abs(d.y)>.85f?V.forward:Y).normalized;
            V y=V.Cross(d,x).normalized;
            int start=b.p.Count;
            for(int j=0;j<sides;j++){
                float t=angle+j*(2*Mathf.PI/sides);
                V n=x*Mathf.Cos(t)+y*Mathf.Sin(t);
                b.p.Add(a+n*root);b.norm.Add(n);b.color.Add(oak);
                b.p.Add(z+n*tip);b.norm.Add(n);b.color.Add(oak);
                int first=start+2*j,next=start+2*((j+1)%sides);
                b.ix.Add(first);b.ix.Add(next);b.ix.Add(first+1);
                b.ix.Add(next);b.ix.Add(next+1);b.ix.Add(first+1);
            }
        }
        Bough(stem-Y*.22f,Level(.62f),radius,radius,12,phase);
        Bough(Level(.62f),Level(.87f),radius,.14f*radius,9,phase);
        for(int j=0;j<7;j++){
            float angle=phase+2.399963f*j;
            V axis=Side(angle);
            float reach=.477f-j*.055f+.055f*Mathf.Sin(phase*4.3f+j*5.7f);
            V centre=Level(.431f+j*.071f+.033f*Mathf.Sin(phase*3.4f+j*7.6f))+axis*crown*reach;
            V fork=Level(.276f+j*.048f);
            V elbow=V.Lerp(fork,centre,.62f)+axis*crown*.055f-Y*height*.017f;
            Bough(fork,elbow,.53f*radius,.315f*radius,7,angle);
            Bough(elbow,centre,.315f*radius,.09f*radius,6,angle);
            Bough(elbow,centre+Side(angle+1.68f)*crown*.34f-Y*height*.048f,.194f*radius,.04f*radius,5,angle);
            int paint=greens[(tint+(j==6?1:0))%greens.Length];
            if(height<6&&tint==4)paint=0xc99d9a;
            var tone=Color(paint,200);
            // Irregular crowns meet at the trunk and split into separate
            // clusters along their lower margins.
            int m=b.p.Count;
            const int bands=7,sides=13;
            float spread=crown*(.582f+.056f*Mathf.Sin(phase+j*4.57f));
            float rise=height*(.165f+.028f*Mathf.Sin(phase*3.11f+j));
            for(int ring=0;ring<=bands;ring++){
                float lat=Mathf.PI*(ring/(float)bands-.5f);
                float y=Mathf.Sin(lat),width=Mathf.Cos(lat);
                for(int i=0;i<sides;i++){
                    float phi=angle+(i+.34f*ring)*2*Mathf.PI/sides;
                    V unit=Side(phi)*width+Y*y;
                    float lobe=1+.197f*Mathf.Sin(phi*3+lat*2+phase)*width+.128f*Mathf.Sin(phi*5-lat*4.3f)*width;
                    V delta=V.Scale(unit,new V(spread,rise,crown*(.525f+.011f*j)))*lobe;
                    delta.y+=width*rise*.22f*Mathf.Sin(phi*4+phase*1.71f-lat);
                    delta+=axis*(.21f*y*spread);
                    V facing=(unit+.24f*axis).normalized;
                    float light=.825f+.213f*y+.223f*(lobe-1)+.068f*j/6;
                    int alpha=151+(int)(84*Mathf.Clamp01((delta.y/height+.166f)/.332f));
                    b.p.Add(centre+delta);b.norm.Add(facing);
                    b.color.Add(new Color32((byte)Mathf.Min(255,tone.r*light),(byte)(tone.g*light),(byte)(tone.b*light),(byte)alpha));
                    if(ring==bands)continue;
                    int a=m+ring*sides+i,next=m+ring*sides+(i+1)%sides;
                    if(ring!=0){b.ix.Add(a);b.ix.Add(a+sides);b.ix.Add(next);}
                    if(ring!=bands-1){b.ix.Add(next);b.ix.Add(a+sides);b.ix.Add(next+sides);}
                }
            }
            // Small bent sprays project across the polygon edges. Their
            // alpha tags guide irregular cutouts even beyond the fine LOD.
            for(int q=0;q<25;q++){
                int ring=1+q%(bands-1),slot=(q*7+j)%sides;
                int k=m+ring*sides+slot;
                V p=b.p[k],n=b.norm[k],lateral=V.Cross(n,Y).normalized;
                float f=.5f+.5f*Mathf.Sin(q*13.1f+phase*6.7f+j*3.24f);
                V branch=(n-.17f*Y+.35f*(f-.5f)*lateral).normalized;
                float size=Mathf.Min(spread*.27f,.69f)*(.66f+.70f*f);
                V across=lateral*size*(.80f+.38f*f);
                V up=V.Cross(n,lateral).normalized*size;
                V origin=p-n*size*.32f;
                int start=b.p.Count;
                var rgb=b.color[k];
                void Add(V point,V normal,byte alpha){
                    b.p.Add(point);b.norm.Add(normal);
                    b.color.Add(new Color32(rgb.r,rgb.g,rgb.b,alpha));
                }
                Add(origin+branch*size*.39f,n,242);
                Add(origin+across*.64f,n,254);
                Add(origin+branch*size+across*.81f+up*.42f,n,255);
                Add(origin+branch*size*1.38f-across*.17f,(n+up*.47f).normalized,255);
                Add(origin+branch*size*.88f-across*.94f-up*.35f,n,255);
                Add(origin-across*.54f,n,254);
                for(int r=1;r<=4;r++){
                    b.ix.Add(start);b.ix.Add(start+r);b.ix.Add(start+r+1);
                }
            }
        }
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
