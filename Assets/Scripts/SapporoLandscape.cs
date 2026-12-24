using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

internal sealed partial class SapporoDetail
{
    // Only hide the individual flat tree sprites that we could replace.
    // Preserve the distant backdrop and the stock state for F8.
    readonly List<MeshRenderer> sprites = new List<MeshRenderer>();
    void SetTreesHidden(bool hidden)
    {
        foreach (var sprite in sprites)
            if (sprite) sprite.forceRenderingOff=hidden;
    }
    // Only record renderers that were visible to begin with. F8 restores
    // the authored crowd, including any groups disabled by the course.
    readonly List<MeshRenderer> audience=new List<MeshRenderer>();
    bool emptyStands;
    public void HideAudience(bool hidden)
    {
        emptyStands=hidden;
        foreach(var r in audience) if(r) r.forceRenderingOff=hidden && isActiveAndEnabled;
    }
    internal bool AudienceMatches(bool hidden) => audience.Count>0 &&
        audience.TrueForAll(r=>r && r.forceRenderingOff==hidden);
    void OnDisable()
    {
        SetTreesHidden(false);
        foreach(var r in audience) if(r) r.forceRenderingOff=false;
    }
    void OnEnable()
    {
        SetTreesHidden(true);
        HideAudience(emptyStands);
    }

    internal readonly List<(V a,V b,V across,float radius,V knee,V foot,float lo,float hi)> rails
        =new List<(V,V,V,float,V,V,float,float)>();
    internal readonly List<(V center,V extent,int shade)> clusters=new List<(V,V,int)>();
    internal readonly List<(V a,V b,V width)> hedges=new List<(V,V,V)>();
    internal readonly List<V> bushes=new List<V>();
    int spans, supports, shrubs;
    float hedgeLength;
    internal bool LandscapeReady => spans>1500 && supports>1400 && shrubs>50
        && hedgeLength>1500 && sprites.Count>150;
    internal bool TreesMatchMode(bool detailed) =>
        sprites.TrueForAll(sprite=>sprite && sprite.forceRenderingOff==detailed);

    void Landscape()
    {
        var timer=System.Diagnostics.Stopwatch.StartNew();
        foreach(Transform group in transform.parent)
        {
            if(!group.name.StartsWith("pfb_env_race10001_7")) continue;
            foreach(var r in group.GetComponentsInChildren<MeshRenderer>())
                if(r.enabled && !r.forceRenderingOff && r.name.StartsWith("audience")) audience.Add(r);
        }
        var sources=transform.parent.GetComponentsInChildren<MeshFilter>();
        var legs=new Dictionary<Vector2Int,List<V>>();
        foreach(var src in sources)
        {
            var mesh=src.sharedMesh;
            if(!mesh || !mesh.isReadable || src.name.Length!=7 || !src.name.StartsWith("fence0")) continue;
            var points=mesh.vertices;
            var uv=mesh.uv;
            if(uv.Length!=points.Length) continue;
            var local=transform.worldToLocalMatrix*src.transform.localToWorldMatrix;
            // The thin service rails have a diamond section. Its flanks
            // are too steep to be floors, but the top seam supports a foot.
            if(src.name=="fence07" || src.name=="fence08")
                CollectServiceRails(mesh.triangles,points,uv,local);
            for(int i=0;i<points.Length;i++)
            {
                if(uv[i].y<.330f || uv[i].y>.343f) continue;
                var p=local.MultiplyPoint3x4(points[i]);
                var cell=Cell(p);
                if(!legs.TryGetValue(cell,out var list)) legs.Add(cell,list=new List<V>());
                list.Add(p);
            }
        }
        foreach(var src in sources)
        {
            bool rail=src.name.StartsWith("fence0") && src.name.EndsWith("_H");
            bool garden=src.name.Length==6 && src.name.StartsWith("base0");
            if(!rail && !garden) continue;
            var mesh=src.sharedMesh;
            if(!mesh || !mesh.isReadable) continue;
            V[] points=mesh.vertices;
            var uv=mesh.uv;
            if(uv.Length!=points.Length) continue;
            var local=transform.worldToLocalMatrix*src.transform.localToWorldMatrix;
            for(int i=0;i<points.Length;i++)
            {
                points[i]=local.MultiplyPoint3x4(points[i]);
                // One top vertex on each of the low, round topiaries.
                if(garden && Abs(uv[i].x-.254f)<.001f && Abs(uv[i].y-.175f)<.002f)
                    Shrub(points[i]);
            }
            // Read the long edge and opposite corner of each *top* panel
            // from the Sapporo atlas. No stitching across access openings.
            int[] tri=mesh.triangles;
            float edge=rail?.499f:.071f, opposite=rail?.487f:.048f;
            for(int i=0;i<tri.Length;i+=3)
            {
                int a=tri[i], b=tri[i+1], c=tri[i+2];
                if(uv[a].y<uv[b].y) (a,b)=(b,a);
                if(uv[a].y<uv[c].y) (a,c)=(c,a);
                if(uv[b].y<uv[c].y) (b,c)=(c,b);
                if(garden && Abs(uv[a].y-.905f)<.001f && Abs(uv[b].y-.905f)<.001f &&
                    Abs(uv[c].y-.867f)<.001f && uv[a].x>.42f && uv[a].x<.50f)
                {
                    Barrier(points[a],points[b],points[c]);
                    continue;
                }
                if(Abs(uv[a].y-edge)>.0009f || Abs(uv[b].y-edge)>.0009f ||
                    Abs(uv[c].y-opposite)>.0009f || (!rail && uv[b].x>.30f)) continue;
                V p=points[a], q=points[b], axis=(q-p).normalized;
                V width=V.ProjectOnPlane(points[c]-p,axis);
                width.y=0;
                p+=width*.5f;
                q+=width*.5f;
                if(rail) Rail(p,q,width,legs);
                else Hedge(p,q,width);
            }
            if(vertices.Count>0) Flush((rail?"Rails ":"Planting ")+src.name,solid);
        }
        foreach(var src in sources)
        {
            if(!src.name.StartsWith("tree_") || !src.sharedMesh || !src.GetComponentInParent<Gallop.CourseBillboardBounds>()) continue;
            var r=src.GetComponent<MeshRenderer>();
            if(!r || !r.enabled || r.forceRenderingOff) continue;
            V size=V.Scale(src.sharedMesh.bounds.size,src.transform.lossyScale);
            float height=Abs(size.y), width=Abs(size.x);
            if(height<3 || height>50 || width<2 || width>30) continue;
            var p=transform.InverseTransformPoint(src.transform.position);
            Tree(p,height,width);
            sprites.Add(r);
            if(vertices.Count>60000) Flush("Outer trees",solid);
        }
        if(vertices.Count>0) Flush("Outer trees",solid);
        SetTreesHidden(true);
        Debug.Log($"[SapporoLandscape] spans={spans} supports={supports} trees={sprites.Count} " +
            $"shrubs={shrubs} hedges={hedgeLength:F0}m build={timer.ElapsedMilliseconds}ms");
    }

    static Vector2Int Cell(V p) => new Vector2Int(FloorToInt(p.x/2),FloorToInt(p.z/2));

    // Frame the existing chain-link panels. The original mesh supplies the
    // wire pattern, so small holes remain visible through the railing.
    void Barrier(V a,V b,V foot)
    {
        if((a-b).sqrMagnitude>25 || a.y-foot.y<.9f) return;
        V post=(a-foot).sqrMagnitude<(b-foot).sqrMagnitude?a:b;
        int firstVertex=vertices.Count, firstIndex=indices.Count;
        Tube(a,b,.052f,.052f,0xbac8c5);
        V crown=V.up*(.052f*Sin(4*PI/7));
        fenceTops.Add((a+crown,b+crown));
        Tube(foot,post,.063f,.054f,0xa1adad);
        Tube(foot,foot+V.up*.17f,.083f,.08f,0x677b7c);
        Tube(a-V.up*.19f,b-V.up*.19f,.021f,.021f,0xbecbca,5);
        CaptureFenceFrame(firstVertex,firstIndex);
    }

    // An open, tapered tube. Ends are embedded in another section or in the soil.
    void Tube(V a,V b,float bottom,float top,int rgb,int sides=7)
    {
        V d=(b-a).normalized;
        V x=V.Cross(d,Abs(d.y)>.95f ? V.forward : V.up).normalized;
        V y=V.Cross(x,d);
        int first=vertices.Count;
        for(int i=0;i<sides;i++)
        {
            float angle=i*2*PI/sides;
            var n=Cos(angle)*x+Sin(angle)*y;
            float light=.76f+.17f*n.x+.22f*n.y-.09f*n.z;
            Add(a+n*bottom,Tint(rgb,light*.86f));
            Add(b+n*top,Tint(rgb,light));
            int j=first+2*i,k=first+2*((i+1)%sides);
            Tri(j,k,k+1); Tri(j,k+1,j+1);
        }
    }

    void Rail(V a,V b,V width,Dictionary<Vector2Int,List<V>> legs)
    {
        float w=width.magnitude;
        if(w<.055f || w>.2f || (a-b).sqrMagnitude<.04f) return;
        spans++;
        V axis=(b-a).normalized, across=width/w, up=V.up;
        // Rounded white coping with a separate joint sleeve and dark gasket.
        V p=(a+b)*.5f;
        float r=w*.5f+.006f;
        Solid(p-up*.052f,(b-a)*.5f,across*r,up*.061f,0xf9faf3);
        Tube(a-up*.008f,b-up*.008f,r*.38f,r*.38f,White);
        Solid(a-up*.06f,axis*.047f,across*(r+.006f),up*.077f,0xb2c3bf);
        Solid(a-up*.06f,axis*.034f,across*(r+.009f),up*.08f,0xf8faf7);
        // Match the foot of the original support, including reversed rails
        // on the opposite side of the dirt course and the two-leg braces.
        var cell=Cell(p);
        float lo=1, hi=-1, ground=p.y;
        for(int i=-1;i<=1;i++)
        for(int j=-1;j<=1;j++)
        {
            if(!legs.TryGetValue(cell+new Vector2Int(i,j),out var list)) continue;
            foreach(var v in list)
            {
                var delta=v-p;
                if(delta.y>-.68f || delta.y< -1.02f || Abs(V.Dot(axis,delta))>.16f) continue;
                float s=V.Dot(delta,across);
                if(Abs(s)>.76f) continue;
                lo=Min(lo,s); hi=Max(hi,s); ground=Min(ground,v.y);
            }
        }
        if(hi<lo)
        {
            rails.Add((a,b,across,r,V.zero,V.zero,lo,hi));
            return;
        }
        supports++;
        bool pair=hi-lo>.35f;
        float offset=(hi+lo)*.5f;
        V knee=p+across*(pair?offset*.59f:offset*.34f)-up*.198f;
        V foot=p+up*(ground-p.y);
        rails.Add((a,b,across,r,knee,foot,lo,hi));
        void Leg(float distance)
        {
            var root=foot+across*distance;
            Tube(root,knee,.064f,.055f,0x307453);
            Tube(root,root+(knee-root)*.19f,.082f,.078f,0x284c3e);
            Tube(root+(knee-root)*.19f,root+(knee-root)*.225f,.08f,.078f,0x819a8f);
        }
        if(pair) { Leg(lo+.047f); Leg(hi-.047f); }
        else Leg(offset);
        Tube(knee-up*.035f,p-up*.066f,.067f,.067f,0x317854);
        Solid(p-up*.128f,axis*.106f,across*(r+.008f),up*.035f,0x387358);
        Solid(knee,axis*.067f,across*.066f,up*.066f,0x286447);
        Solid(knee,axis*.077f,across*.019f,up*.019f,Steel);
    }

    // The texture's original hedge stays as the dense core. Vary the
    // silhouette along the top and both sides without widening the path.
    void Hedge(V a,V b,V width)
    {
        float w=width.magnitude, length=V.Distance(a,b);
        if(w<.35f || w>2.2f || length<.1f || length>45) return;
        hedges.Add((a,b,width));
        hedgeLength+=length;
        V side=width/w, axis=(b-a)/length;
        int steps=CeilToInt(length/.54f);
        int start=vertices.Count;
        for(int i=0;i<steps;i++)
        {
            V p=V.Lerp(a,b,(i+.5f)/steps);
            float radius=R(.23f,.34f);
            Crown(p-V.up*.09f,At(.43f,.29f,.43f),0x508339,7,4);
            for(int j=-1;j<=1;j+=2)
            {
                V edge=p+side*(w*.5f-.16f)*j+axis*R(-.068f,.068f);
                Crown(edge-V.up*.12f,At(.37f,radius,.37f),i%3==0?0x588537:0x477e35,7,4);
                Crown(edge-V.up*R(.39f,.58f),At(.35f,.38f,.35f),0x38672e,6,4);
            }
            // Fit short runs independently so long hedges retain their uneven outline.
            if((i+1)%8==0 || i+1==steps)
            {
                CaptureCanopy(start,axis,false);
                start=vertices.Count;
            }
        }
    }

    void Shrub(V tip)
    {
        if(tip.y<.4f || tip.y>3) return;
        bushes.Add(tip);
        shrubs++;
        float h=tip.y, w=Clamp(.62f*h,.78f,1.26f);
        V p=tip-V.up*h*.48f;
        int start=vertices.Count;
        Crown(p,At(w,h*.56f,w),0x467a33);
        for(int j=0;j<32;j++)
        {
            float y=R(-.79f,.95f), angle=2.4f*j;
            float r=w*Sqrt(1-y*y)*.86f;
            V q=p+At(Cos(angle)*r,y*h*.47f,Sin(angle)*r);
            Crown(q,At(.32f,.28f,.32f)*w,y>.36f?0x709945:y>-.3f?0x568835:0x3b692e,7,5);
            Sprigs(q,w*.28f,0x73a644,12);
        }
        CaptureCanopy(start,V.up,true);
        shadows.Add((p.x,p.z,w*1.68f,w*1.41f));
    }

    // Small angled sprays soften the outline, even when viewed edge-on.
    void Sprigs(V p,float radius,int color,int count)
    {
        float phase=R(0,PI);
        for(int j=0;j<count;j++)
        {
            float angle=phase+j*2.4f, y=R(-.32f,.96f);
            V outwards=At(Cos(angle),0,Sin(angle)), side=At(-outwards.z,0,outwards.x);
            V normal=outwards*Sqrt(1-y*y)+V.up*y;
            V stem=p+normal*(radius*.81f);
            for(int k=-1;k<=1;k++)
            {
                V end=stem+(normal*.34f+side*(k*.22f)+V.up*R(.08f,.33f))*radius;
                V mid=V.Lerp(stem,end,.54f);
                V across=(side+V.up*R(-.7f,.7f))*(radius*.114f);
                float light=.78f+.24f*y+.12f*normal.x;
                Quad(stem,mid-across,end,mid+across,Tint(color,light*.67f),Tint(color,light));
            }
        }
    }

    // A twig ends in overlapping, split sprays. Their lower faces stay
    // dark, while the gaps between tips let the sky show through the edge.
    void Twig(V basePoint,V tip,V extent,float phase,int tint)
    {
        Tube(basePoint,tip,.034f,.009f,0x684e35,4);
        for(int j=0;j<9;j++)
        {
            float y=(j+.5f)*2/9-1;
            float a=phase+j*2.4f;
            V dir=At(Cos(a),0,Sin(a)),side=At(-dir.z,0,dir.x);
            V n=dir*Sqrt(1-y*y)+V.up*y;
            V ray=V.Scale(n,extent)*R(.86f,1.24f);
            V wing=V.Scale((side+V.Cross(side,n)*R(-.67f,.67f)),extent)*R(.35f,.61f);
            float tone=.87f+.22f*y-.09f*n.x+R(-.09f,.09f);
            int first=vertices.Count;
            void Point(float length,float width,float light)
            {
                var color=Tint(tint,tone*light);
                color.a=254;
                Add(tip+ray*length+wing*width,color);
            }
            Point(0,0,.63f);
            Point(.54f,-1,.87f);
            Point(.98f,-.53f,1.09f);
            Point(.73f,-.16f,.92f);
            Point(1.06f,.23f,1.14f);
            Point(.79f,.87f,.94f);
            Point(.41f,.94f,.84f);
            for(int i=1;i<=5;i++) Tri(first,first+i,first+i+1);
        }
    }

    void Tree(V p,float h,float width)
    {
        // Tall columnar and broad spreading crowns follow the aspect ratio
        // of each individual source sprite, including its transform scale.
        bool tall=h>width*1.6f;
        float r=width*(tall?.38f:.44f), trunk=Clamp(h*.017f,.15f,.38f);
        var lean=At(R(-.026f,.026f),1,R(-.023f,.023f))*h;
        int trunkStart=vertices.Count;
        Tube(p-V.up*.22f,p+lean*.82f,trunk,.055f,0x614738,10);
        CaptureTrunk(trunkStart);
        for(int i=0;i<5;i++)
        {
            float a=2*PI*i/5;
            Tube(p+At(Cos(a),-.48f,Sin(a))*trunk*1.48f,p+lean*.045f,trunk*.61f,trunk*.27f,0x503e31);
        }
        int green=R(0,1)<.5f?0x416e3e:0x376847;
        int sun=R(0,1)<.5f?0x628a45:0x53854c;
        Crown(p+lean*.622f,At(r*.57f,h*.28f,r*.57f),green);
        float start=R(0,PI);
        for(int i=0;i<18;i++)
        {
            float t=(i+.5f)/18, angle=start+i*2.4f+R(-.22f,.22f);
            float reach=r*R(.59f,.79f)*Sqrt(1-Pow(1.62f*(t-.39f),2));
            V dir=At(Cos(angle),0,Sin(angle));
            float level=tall?.32f+.61f*t:.48f+.41f*t;
            V end=p+lean*level+dir*reach;
            V from=p+lean*(level-R(.14f,.24f));
            V fork=V.Lerp(from,end,.52f)-V.up*(h*.035f);
            Tube(from,fork,trunk*.53f,trunk*.31f,0x694d37,5);
            Tube(fork,end,trunk*.32f,trunk*.115f,0x75523c,5);
            float radius=r*R(.36f,.52f);
            V size=At(radius,h*(tall?.11f:.132f),radius);
            Crown(end,size*.76f,t>.6f?sun:green,7,4);
            for(int j=0;j<5;j++)
            {
                float a=angle+j*1.257f+R(-.3f,.3f);
                var step=At(Cos(a)*.79f,R(-.63f,.75f),Sin(a)*.79f);
                V cluster=end+V.Scale(step,size);
                float scale=R(.46f,.71f);
                bool lit=t+step.y*.38f>.56f;
                clusters.Add((cluster,size*scale,lit?sun:green));
                Twig(end,cluster,size*scale,a,lit?sun:green);
            }
        }
        shadows.Add((p.x,p.z,1.7f,1.45f));
        shadows.Add((p.x-r*.19f,p.z-r*.08f,r*1.54f,r*1.27f));
    }
}
