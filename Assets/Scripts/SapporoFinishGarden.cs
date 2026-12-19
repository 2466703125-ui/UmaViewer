using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoStudy
{
    Material FinishPaint(int style)
    {
        var m=new Material(SummerShader("SummerTrim"));
        owned.Add(m);
        m.SetTexture("_Sky",panorama);
        m.SetFloat("_Style",style);
        if(style==0) glazing=m;
        return m;
    }

    void FinishArchitecture()
    {
        // Keep the two projecting boxes and the public entrances open.
        const float left=-48.81f, bay=11.17f;
        var levels=new[]{
            (bottom:11.37f,top:14.56f,z:164.94f),
            (bottom:17.33f,top:20.29f,z:164.94f),
            (bottom:22.31f,top:25.27f,z:156.71f)
        };
        for(int b=0;b<14;b++)
        foreach(var level in levels)
        {
            if(level.bottom>22 && (b==10 || b==12)) continue;
            for(int j=0;j<5;j++)
            {
                float a=left+(b+j*.2f)*bay+.049f, x=a+bay*.2f-.098f;
                var tint=RGB(0x1a4665,Rand(.82f,1.23f));
                int k=points.Count;
                Push(new V(a,level.bottom,level.z),V.back,tint);
                Push(new V(a,level.top,level.z),V.back,tint,0,1);
                Push(new V(x,level.top,level.z),V.back,tint,1,1);
                Push(new V(x,level.bottom,level.z),V.back,tint,1);
                Tri(k,k+1,k+2); Tri(k+2,k+3,k);
            }
        }
        Flush(summer,"Club • reflective glazing",FinishPaint(0));

        for(int b=0;b<14;b++)
        {
            float x=left+(b+.5f)*bay;
            foreach(var level in levels)
            {
                if(level.bottom>22 && (b==10 || b==12)) continue;
                for(int j=0;j<=5;j++)
                {
                    if(j==5 && b!=13 && !(level.bottom>22 && (b==9 || b==11))) continue;
                    Slab(x+(j-2.5f)*.2f*bay,(level.bottom+level.top)*.5f,level.z-.028f,
                        .107f,level.top-level.bottom,.105f,0x88a4af);
                }
                Slab(x,level.top-.58f,level.z-.06f,bay,.061f,.1f,0x99b7c2);
            }
            Slab(x,28.13f,144.22f,bay-.04f,.24f,.29f,0x176c79);
            Slab(x,28.57f,144.21f,bay-.04f,.14f,.29f,0xe4f4f2);
            Slab(x,10.02f,156.42f,bay-.02f,.27f,.289f,0x257b88);
            Slab(x,16.14f,158.65f,bay-.02f,.24f,.285f,0x257b88);
            if(b!=10 && b!=12) Slab(x,22,155.51f,bay-.02f,.25f,.32f,0x257b88);
            for(int j=-1;j<=1;j++)
                Slab(x+j*3.69f,26.177f,149.81f,1.06f,.43f,.68f,0x465664);
            V basePoint=new V(x-3,28.5f,145.1f);
            Tube(basePoint,basePoint+V.up*4.72f,.121f,.099f,12,0xdae6ed);
            Tube(basePoint+V.up*4.72f,basePoint+V.up*4.83f,.138f,.081f,12,0xeaaf47);
            Slab(x-3,28.72f,145.1f,.25f,.34f,.25f,0xb9c6cf);
        }
        Flush(summer,"Club • fins and standards",Paint(8,0xffffff,.38f));
        for(int b=0;b<14;b++)
        {
            float x=left+(b+.5f)*bay;
            Slab(x,27.99f,144.2f,bay-.28f,.066f,.22f,0xffd791);
            Slab(x,9.82f,156.4f,bay-.21f,.092f,.23f,0xffd293);
            Slab(x,15.96f,158.64f,bay-.21f,.067f,.23f,0xffdfac);
            for(int j=-1;j<=1;j++)
                Slab(x+j*3.69f,25.935f,149.81f,.94f,.083f,.56f,0xfff0cf);
        }
        Flush(summer,"Club • accent lighting",FinishPaint(3));

        int[] silk={0x118499,0xdf584b,0x168676,0xeeac42};
        for(int b=0;b<14;b++)
        {
            float x=left+(b+.5f)*bay-3;
            var tint=RGB(silk[b%silk.Length]);
            for(int j=0;j<=6;j++)
            for(int i=0;i<=20;i++)
            {
                float u=i*.05f,v=j/6f;
                int k=points.Count;
                Push(new V(x+u*3.42f,31.02f+v*2.04f,145.1f),V.back,tint,u,v);
                if(i==0 || j==0) continue;
                Tri(k-22,k-1,k); Tri(k,k-21,k-22);
            }
        }
        Flush(summer,"Club • summer pennants",FinishPaint(1));
    }

    static readonly Vector4[] Aprons={new Vector4(100,134,12.5f,8),new Vector4(130,138,10,4)};

    // The level plaza lies beyond the public fence and ends before the entry gates.
    void PlantPlaza()
    {
        var paving=Paint(9,0xffffff,.88f,"raked_dirt");
        var shade=new RenderTexture(1536,1536,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear)
            {name="Plaza shade",wrapMode=TextureWrapMode.Clamp};
        owned.Add(shade);
        if(!shade.Create()) throw new System.InvalidOperationException("Plaza shade allocation failed");
        var center=new Vector4(115,134,0,0);
        paving.SetTexture("_Shade",shade);
        paving.SetFloat("_Span",64);
        paving.SetVector("_Center",center);
        // fence07/08 bound the access lane. Stay on the concourse side of both.
        field.SetVector("_Plaza",Aprons[0]);
        field.SetVector("_East",Aprons[1]);
        foreach(var pad in Aprons)
        {
            Slab(pad.x,.003f,pad.y,pad.z*2,.03f,pad.w*2,0xbaa795);
            for(int i=-1;i<=1;i+=2)
                Slab(pad.x,.016f,pad.y+i*(pad.w-.38f),pad.z*2,.017f,.45f,0xe3d9c6);
        }
        Flush(summer,"Avenue • pavers",paving);
        foreach(var p in AvenueTrees)
        {
            Tube(p,p+V.up*.226f,1.08f,1.08f,28,0xcdbda2);
            Tube(p+V.up*.219f,p+V.up*.245f,.959f,.959f,28,0x523b2e);
        }
        Flush(summer,"Avenue • tree wells",Paint(8,0xffffff,.82f));
        foreach(var p in AvenueTrees)
        {
            for(int i=0;i<8;i++)
                Border(p+V.up*.245f+Radial(i*PI*.25f)*.693f,.225f,.225f,6,1.16f);
        }
        Flush(summer,"Avenue • understory",Paint(5,0xffffff));
        foreach(float x in new[]{92,106,122,130,138})
        {
            const float z=138.76f;
            for(int s=-1;s<=1;s+=2)
            {
                Slab(x+s*.96f,.225f,z,.146f,.445f,.52f,0x265562);
                Slab(x+s*.96f,.651f,z+.277f,.058f,.524f,.061f,0x265562);
            }
            for(int i=-2;i<=2;i++) Slab(x,.474f,z+i*.107f,2.44f,.069f,.095f,0xd99455);
            for(int i=0;i<3;i++) Slab(x,.622f+.117f*i,z+.216f,2.44f,.1f,.063f,0xcf8644);
        }
        Flush(summer,"Avenue • slatted seats",Paint(8,0xffffff,.78f));

        foreach(var f in summer.GetComponentsInChildren<MeshFilter>(true))
            if(f.name!="Summer atmosphere") casters.Add(f);
        summer.SetActive(true);
        try { Cast(shade,center,64); }
        finally { summer.SetActive(false); }
    }

    static readonly V[] AvenueTrees={
        new V(110,0,136),new V(104,0,131),new V(124,0,137),new V(131,0,136),
        new V(137,0,136),new V(92,0,135),new V(101,0,138)
    };

    // Reuse the toroidal grass mesh for a denser, shorter inner ring.
    void FineGrass()
    {
        var grass=new GameObject("Short summer turf");
        grass.transform.SetParent(summer.transform,false);
        grass.AddComponent<MeshFilter>().sharedMesh=lateGrass.GetComponent<MeshFilter>().sharedMesh;
        var blades=grass.AddComponent<MeshRenderer>();
        blades.sharedMaterial=field;
        blades.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        blades.allowOcclusionWhenDynamic=false;
        var settings=new MaterialPropertyBlock();
        settings.SetFloat("_Fill",1);
        blades.SetPropertyBlock(settings);
    }

    void BuildFinishGarden()
    {
        // Planting sits between the back of the running rail and the public fence.
        var wood=Paint(2,0x927157,1,"japanese_zelkova_bark");
        foreach(var p in AvenueTrees)
            Tree(p,Rand(6.8f,10.4f),.433f,0x73ae54);
        Flush(summer,"Avenue • timber",wood);
        foreach(var bud in tips)
        {
            float size=Rand(.42f,.77f);
            for(int i=0;i<29;i++)
            {
                V dir=Radial(Rand(0,PI*2));
                float d=Sqrt(Rand(.01f,1));
                V p=bud.tip+dir*d*size+V.up*(Rand(-.17f,.45f)-d*d*.31f);
                V n=(dir*d+V.up*Rand(.25f,1.37f)).normalized;
                V along=(dir+V.up*Rand(-1.26f,.4f)).normalized*Rand(.19f,.39f);
                Leaf(p,along,n,0x1a6053,bud.tint,bud.shade*Rand(.84f,1.34f),.366f);
            }
        }
        tips.Clear();
        Flush(summer,"Avenue • leaves",FinishPaint(2));
        for(int i=0;i<24;i++)
        {
            float x=-5.4f+3*i;
            Slab(x,.175f,117.17f,2.987f,.35f,.851f,0x38666b);
            Slab(x,.346f,117.17f,3,.055f,.923f,0xfff1d4);
            Slab(x,.374f,117.17f,2.92f,.024f,.81f,0x392d28);
        }
        Flush(summer,"Concourse • planter walls",Paint(8,0xffffff,.47f));
        for(int i=0;i<24;i++)
        {
            for(int k=-1;k<=1;k++) Border(new V(-5.4f+3*i+k,.385f,117.17f),.67f,.319f,20,1.33f);
        }
        Flush(summer,"Concourse • flowers",Paint(5,0xffffff));
        var beds=new[]{new V(91,0,128),new V(98.6f,0,128),new V(106.2f,0,128),
            new V(123.5f,0,140.55f),new V(130,0,140.55f),new V(136.5f,0,140.55f)};
        foreach(var p in beds)
        {
            Slab(p.x,.106f,p.z,5.98f,.206f,1.98f,0xd2c6ae);
            Slab(p.x,.215f,p.z,5.71f,.037f,1.72f,0x4f3d32);
        }
        Flush(summer,"Avenue • beds",Paint(8,0xffffff,.65f));
        foreach(var p in beds)
            for(int j=-2;j<=2;j++)
                Border(p+new V(1.09f*j,.233f,0),.57f,.65f,26,1.59f);
        Flush(summer,"Avenue • flowers",Paint(5,0xffffff));
        FinishArchitecture();
        PlantPlaza();
        FineGrass();
    }
}
