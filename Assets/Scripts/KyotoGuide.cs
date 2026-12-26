using System;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;

// Optional practice markers. The display is independent of movement, the
// gate events, colliders and the odometer. It stays dark on first entry.
internal sealed partial class HanshinDetail {
    readonly GameObject[] guides=new GameObject[3];
    int visibleGuide=-1;
    internal int CycleGuide(){
        if(!guides[0])ReadGuides();
        if(visibleGuide>=0)guides[visibleGuide].SetActive(false);
        if(++visibleGuide==guides.Length)visibleGuide=-1;
        if(visibleGuide>=0)guides[visibleGuide].SetActive(true);
        return visibleGuide;
    }
    internal void HideGuide(){
        if(visibleGuide>=0&&guides[visibleGuide])guides[visibleGuide].SetActive(false);
        visibleGuide=-1;
    }
    void ReadGuides(){
        var bytes=Resources.Load<TextAsset>("KyotoTraining");
        var shader=Resources.Load<Shader>("KyotoGuide");
        if(!bytes||!shader)throw new InvalidDataException("Missing practice marks");
        var material=Own(new Material(shader));
        using(var reader=new BinaryReader(new MemoryStream(bytes.bytes))){
            if(reader.ReadUInt32()!=0x3147524B)throw new InvalidDataException("Yodo training revision");
            V Point()=>new V(reader.ReadSingle(),reader.ReadSingle()+.034f,reader.ReadSingle());
            for(int k=0;k<guides.Length;k++){
                int n=reader.ReadInt32()-1;
                if(n<128||n>1024)throw new InvalidDataException("Yodo training length");
                var verts=new V[7*n];var triangles=new int[9*n];V a=Point();
                for(int i=0;i<n;i++){
                    V b=Point(),d=(b-a).normalized,side=V.Cross(V.up,d).normalized;
                    int t=i*7;V c=V.Lerp(a,b,.53f);
                    verts[t]=c-side*.19f;verts[t+1]=c+side*.19f;verts[t+2]=c+d*.42f;
                    verts[t+3]=c-side*.046f;verts[t+4]=c+side*.046f;
                    verts[t+5]=verts[t+3]-d*1.31f;verts[t+6]=verts[t+4]-d*1.31f;
                    int j=i*9;
                    triangles[j]=t;triangles[j+1]=t+2;triangles[j+2]=t+1;
                    triangles[j+3]=t+3;triangles[j+4]=t+4;triangles[j+5]=t+5;
                    triangles[j+6]=t+5;triangles[j+7]=t+4;triangles[j+8]=t+6;
                    a=b;
                }
                var mesh=Own(new Mesh{name="Yodo practice "+k,vertices=verts,triangles=triangles});
                mesh.RecalculateBounds();mesh.UploadMeshData(true);
                var g=guides[k]=new GameObject(mesh.name);
                g.SetActive(false);g.transform.SetParent(transform,false);
                g.AddComponent<MeshFilter>().sharedMesh=mesh;
                var render=g.AddComponent<MeshRenderer>();render.sharedMaterial=material;
                render.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;render.receiveShadows=false;
            }
        }
        Resources.UnloadAsset(bytes);
    }
}
public sealed partial class CourseScene {
    void YodoGuide(){
        int k=hanshin.CycleGuide();
        var zh=new[]{"草地内圈  1782.8 m","草地外圈  1894.3 m","砂地  1607.6 m"};
        var en=new[]{"Inner turf  1782.8 m","Outer turf  1894.3 m","Dirt  1607.6 m"};
        if(k<0){PhotoNotice(UiLocale.Chinese?"训练线已关闭":"Practice marks off");return;}
        PhotoNotice(UiLocale.Chinese?"京都训练线  "+zh[k]:"Kyoto practice  "+en[k],3);
    }
}
