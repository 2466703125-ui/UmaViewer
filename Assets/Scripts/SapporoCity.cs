using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoStudy
{
    // An illustrative backdrop. Keep its random sequence independent of the
    // course, so changing a street never rearranges the gardens on the track.
    void BuildCity(GameObject parent)
    {
        var random=new System.Random(31781);
        float R(float lo,float hi)=>Lerp(lo,hi,(float)random.NextDouble());
        var walls=new[]{0xb7b0a0,0xb4bbb8,0x95887b,0xb7a499,0x969ea0,0xa5a8a6,0xaca297};
        var roofs=new[]{0x536576,0x73534c,0x747c7b,0x485964,0x918778,0x606660,0x647979};
        var green=new[]{0x385a42,0x4f7047,0x506b3b,0x59784b,0x405c47};
        int Pick(int[] palette)=>palette[random.Next(palette.Length)];
        int buildings=0,trees=0,sectors=0;
        var city=new Material(SummerShader("City"));
        owned.Add(city);

        // Reuse the course's orthographic occluder pass. Only static blocks
        // and street trees participate. No extra per-frame camera or DXR work.
        var mask=new RenderTexture(1024,1024,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear)
            {name="Sapporo city shade",wrapMode=TextureWrapMode.Clamp};
        owned.Add(mask);
        var caster=Paint(0,0);
        caster.SetTexture("_Shade",null);
        caster.SetVector("_Center",new Vector4(-42,-80,0,0));
        caster.SetFloat("_Span",2688);
        using(var cmd=new CommandBuffer {name="City daylight"})
        {
            bool shadows=mask.Create();
            if(shadows)
            {
                cmd.SetRenderTarget(mask);
                cmd.ClearRenderTarget(false,true,Color.clear);
            }
            void Batch()
            {
                if(points.Count==0) return;
                var r=Flush(parent,"Sapporo city • blocks",city);
                if(shadows) cmd.DrawMesh(r.GetComponent<MeshFilter>().sharedMesh,Matrix4x4.identity,caster,0,1);
                sectors++;
            }
            void Tree(float x,float z,float h,float y=-.17f)
            {
                V p=new V(x,y,z);
                int tint=Pick(green);
                float radius=h*R(.24f,.44f);
                // The avenue nearest the stands is visible from the plaza.
                // Give its trees a round, irregular shoulder and clustered tips.
                bool near=Abs(x+75)<586 && Abs(z+37)<395;
                if(near)
                {
                    int trunk=points.Count;
                    Push(p+V.up*h*.63f,V.up,RGB(0x58442e),4);
                    for(int j=0;j<5;j++)
                    {
                        Push(p+Radial(j*2*PI/5)*.19f,V.up,RGB(0x483524),4);
                        Tri(trunk+1+j,trunk+1+(j+1)%5,trunk);
                    }
                    void Crown(V centre,float width,float height,float phase)
                    {
                        int start=points.Count;
                        Push(centre+V.up*height,V.up,RGB(tint,1.21f),5);
                        Push(centre-V.up*height,V.down,RGB(tint,.64f),5);
                        for(int j=0;j<8;j++)
                        {
                            V axis=Radial(phase+j*PI/4);
                            float ragged=Sin(phase*4+5.2f*j);
                            V side=axis*(width*(.94f+.13f*ragged));
                            Push(centre+side*.82f+V.up*(height*(.46f+.17f*ragged)),axis,RGB(tint,1.07f+ragged*.09f),5);
                            Push(centre+side-V.up*(height*(.32f+.08f*ragged)),axis,RGB(tint,.84f+ragged*.06f),5);
                            int a=start+2+2*j,b=start+2+2*((j+1)%8);
                            Tri(start,b,a); Tri(a,b,b+1); Tri(a,b+1,a+1); Tri(start+1,a+1,b+1);
                        }
                    }
                    Crown(p+V.up*(h*.65f),radius*.88f,h*.37f,x);
                    for(int j=0;j<4;j++)
                    {
                        float t=z+1.57f*j;
                        Crown(p+Radial(t)*(.51f*radius)+V.up*(h*(.63f+.071f*Cos(x+t))),
                            radius*.61f,h*.228f,t);
                    }
                    trees++;
                    return;
                }
                int n=points.Count;
                Push(p+V.up*h,V.up,RGB(tint,1.12f),5);
                Push(p+V.up*h*.29f,V.down,RGB(tint,.61f),5);
                for(int i=0;i<6;i++)
                {
                    V dir=Radial(i*PI/3+x);
                    Push(p+dir*radius*R(.8f,1.16f)+V.up*h*R(.5f,.79f),dir,RGB(tint,R(.82f,1.05f)),5);
                    int a=n+2+i,b=n+2+(i+1)%6;
                    Tri(n,b,a); Tri(n+1,a,b);
                }
                // A narrow three-sided trunk, rooted below the verge.
                for(int i=0;i<3;i++)
                {
                    Push(p+Radial(i*PI*2/3)*.23f,V.up,RGB(0x544b38),4);
                    Tri(n+8+i,n+8+(i+1)%3,n+1);
                }
                trees++;
            }
            void House(float x,float z,float width,float depth,int floors,bool pitched,float y=-.18f)
            {
                V c=new V(x,y,z);
                int wall=Pick(walls), roof=pitched?Pick(roofs):0x939b9b;
                float h=floors*3.12f+.31f;
                CityBuilding(c,width,depth,h,wall,roof,pitched,floors>5?2:1);
                if(!pitched && floors>3)
                    CityBuilding(c+new V(.12f*width,h-.02f,-.19f*depth),width*.29f,depth*.37f,
                        R(1.4f,2.8f),0x8d9696,0xa3a7a6,false,4);
                buildings++;
            }
            // Grid coordinates match the ring roads in City.shader. The centre
            // eleven by six blocks contain the stock geometry and the new stand.
            for(int sx=-9;sx<=19;sx+=8)
            for(int sz=-11;sz<=16;sz+=8)
            {
                for(int i=sx;i<sx+8;i++)
                for(int j=sz;j<sz+8;j++)
                {
                    if(i>=0 && i<11 && j>=0 && j<6) continue;
                    float cx=-560+(i+.5f)*88,cz=-318+(j+.5f)*93;
                    float range=new Vector2(cx+42,cz+80).magnitude;
                    if(range>1240) continue;
                    float edge=SmoothStep(0,1,InverseLerp(866,1230,range+72*Sin(i*1.4f+j*.68f)));
                    float centre=Clamp01(1-new Vector2(cx+436,cz-369).magnitude/650);
                    bool open=R(0,1)<.1f+.77f*edge;
                    bool offices=!open && R(0,1)<.11f+centre*.59f;
                    int nx=offices?2:random.Next(3,5), nz=offices?2:3;
                    float dx=68f/nx,dz=72f/nz;
                    for(int u=0;u<nx;u++)
                    for(int v=0;v<nz;v++)
                    {
                        float x=cx-34+(u+.5f)*dx,z=cz-36+(v+.5f)*dz;
                        if(open || R(0,1)<.13f+.37f*edge)
                        {
                            int grove=random.Next(1,5);
                            for(int k=0;k<grove;k++) Tree(x+R(-6,6),z+R(-7,7),R(5,13));
                            continue;
                        }
                        int floors=offices?random.Next(4,9+RoundToInt(centre*10)):random.Next(1,5);
                        House(x+R(-1.3f,1.3f),z+R(-1.3f,1.3f),dx*R(.55f,.84f),dz*R(.49f,.78f),
                            floors,floors<=3 && R(0,1)<.74f);
                        if(R(0,1)<.45f) Tree(x-.45f*dx,z-.45f*dz,R(4,8));
                    }
                }
                Batch();
            }
            // Replace the baked western silhouettes with roofed buildings on
            // the existing flat apron, following the diagonal rail clearance.
            for(int i=0;i<6;i++)
            {
                House(-431+i*23,-266,16,13,random.Next(2,5),false,-.05f);
                if(i<4) House(-431+i*23,-237,17,12,2,true,-.05f);
                float z=-201+i*22;
                House(-469,z,22,14,3,false,-.05f);
                House(-432,z,15,13,2,true,-.05f);
                if(i>=2) House(-502,z,14,14,2,true,-.05f);
            }
            // Infill outside the clipped north-west corner of the original mesh.
            for(int i=0;i<10;i++)
            for(int j=0;j<10;j++)
            {
                float x=-535+i*24,z=-24+j*26;
                if(x>Min(-290,-443+.57f*z)) continue;
                if(R(0,1)<.66f) House(x,z,R(12,19),R(13,18),random.Next(2,6),R(0,1)<.46f);
                else Tree(x,z,R(7,13));
            }
            for(int i=0;i<120;i++)
            {
                float x=-537+i*7.75f;
                Tree(x,R(-308,-302),R(4,11));
                if(x< -273 || x> -52) Tree(x,R(224,229),R(4,10));
                if(i<64) Tree(R(396,399),-294+i*8,R(5,10));
            }
            Batch();
            if(shadows)
            {
                Graphics.ExecuteCommandBuffer(cmd);
                city.SetTexture("_Shade",mask);
            }
        }
        // Tuck the centre below the lowest underpass (-3.30 m) and feather
        // the outskirts into the mountain base beyond the last city block.
        const int step=24,count=128;
        for(int j=0;j<=count;j++)
        for(int i=0;i<=count;i++)
        {
            float x=-42+(i-count/2)*step,z=-80+(j-count/2)*step;
            float r=new Vector2(x+42,z+80).magnitude;
            float y=Lerp(-.09f,-4.1f,SmoothStep(0,1,InverseLerp(1280,1490,r)));
            bool core=x>Max(-410,-395+.62f*z) && x<364 && z> -282 && z<156;
            if(core || (x> -265 && x< -200 && z<194 && z>120)) y=-3.6f;
            int n=points.Count;
            Push(new V(x,y,z),V.up,RGB(0xffffff));
            if(i==0 || j==0) continue;
            Tri(n-count-2,n-1,n); Tri(n-count-2,n,n-count-1);
        }
        Flush(parent,"Sapporo city • streets",city);
        Debug.Log($"[City] buildings={buildings} trees={trees} batches={sectors+1}");
    }

    void CityBuilding(V c,float w,float d,float h,int wall,int roof,bool pitched,int kind)
    {
        V a=V.right*w*.5f,b=V.forward*d*.5f,up=V.up*h;
        if(pitched && d>w) (a,b)=(b,-a);
        int n=points.Count;
        for(int i=0;i<4;i++)
        {
            V p=c+((i==0 || i==3)?-a:a)+(i<2?-b:b);
            Push(p,V.up,RGB(wall,.78f),kind);
            Push(p+up,V.up,RGB(wall),kind,h);
            int t=n+i*2,u=n+(i+1)%4*2;
            Tri(t,t+1,u); Tri(u,t+1,u+1);
        }
        c+=up;
        n=points.Count;
        var color=RGB(roof);
        Push(c-a-b,V.up,color,3); Push(c+a-b,V.up,color,3);
        Push(c+a+b,V.up,color,3); Push(c-a+b,V.up,color,3);
        if(!pitched)
        {
            Tri(n,n+2,n+1); Tri(n,n+3,n+2);
            return;
        }
        V rise=V.up*Min(3.25f,b.magnitude*.45f);
        Push(c-a+rise,V.up,color,3); Push(c+a+rise,V.up,color,3);
        Tri(n,n+4,n+1); Tri(n+1,n+4,n+5);
        Tri(n+4,n+3,n+5); Tri(n+5,n+3,n+2);
        Tri(n+3,n+4,n); Tri(n+1,n+5,n+2);
    }
}
