using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

// Runs once on venue creation. Only the permanent fence0*_H mesh sections
// participate. The movable rachi_* branches retain their own visibility.
internal sealed class HanshinRailwork
{
    // Outward from an endpoint into this span. Opposed tangents at a joint
    // let us form a bisecting plane without depending on UV winding.
    sealed class End
    {
        internal V p, tangent;
        internal float radius;
        internal End adjacent;
        internal End(V p,V tangent,float radius)
        {
            this.p=p; this.tangent=tangent; this.radius=radius;
        }
    }
    readonly HashSet<(V a,V b)> drawn=new HashSet<(V,V)>();
    readonly List<(End a,End b,string section)> spans=new List<(End,End,string)>();
    readonly Dictionary<Vector2Int,List<End>> buckets=new Dictionary<Vector2Int,List<End>>();
    readonly List<V> positions=new List<V>();
    readonly List<V> normals=new List<V>();
    readonly List<Vector4> profile=new List<Vector4>();
    readonly List<int> indices=new List<int>();
    int duplicates, joins, bends, batches, triangles;
    float widest;

    static Vector2Int Cell(V p)=>new Vector2Int(Mathf.FloorToInt(p.x*20),Mathf.FloorToInt(p.z*20));
    End AddEnd(V p,V tangent,float radius)
    {
        var e=new End(p,tangent,radius);
        var key=Cell(p);
        if(!buckets.TryGetValue(key,out var ends)) buckets.Add(key,ends=new List<End>(2));
        ends.Add(e);
        return e;
    }
    internal void Add(V a,V b,float radius,string section)
    {
        // The source has repeated triangles in one sector and along a
        // sector boundary. Keep collision samples, emit each cover once.
        if(drawn.Contains((b,a))||!drawn.Add((a,b))){duplicates++;return;}
        V d=(b-a).normalized;
        spans.Add((AddEnd(a,d,radius),AddEnd(b,-d,radius),section));
    }

    // Never connect across a turnout or a pedestrian opening. Match only
    // mutually nearest aligned ends within the same small assembly tolerance.
    End Mate(End e)
    {
        End best=null;
        float d2=.025f*.025f;
        Vector2Int key=Cell(e.p);
        for(int z=-1;z<=1;z++) for(int x=-1;x<=1;x++)
        {
            if(!buckets.TryGetValue(key+new Vector2Int(x,z),out var candidates)) continue;
            foreach(var other in candidates)
            {
                float delta=(e.p-other.p).sqrMagnitude;
                if(other==e || delta>=d2 || Mathf.Abs(e.radius-other.radius)>.008f
                    || Mathf.Abs(e.p.y-other.p.y)>.009f || V.Dot(e.tangent,other.tangent)>-.965f) continue;
                best=other; d2=delta;
            }
        }
        return best;
    }

    void Join(End a)
    {
        if(a.adjacent!=null)return;
        End b=Mate(a);
        if(b==null||Mate(b)!=a)return;
        widest=Mathf.Max(widest,V.Distance(a.p,b.p));
        if(V.Dot(a.tangent,b.tangent)>-.99996f)bends++;
        a.adjacent=b; b.adjacent=a; joins++;
    }

    // Rounded rectangular cover with broad white crown and narrower lower
    // return. The exported native section is approximately 87.5 x 131 mm.
    // The bottom corners need clearance at 101 mm below the sampled axis.
    const int Sides=12;
    static readonly Vector2[] outline={
        new Vector2(1,0),new Vector2(.92f,.62f),new Vector2(.58f,.95f),
        new Vector2(0,1),new Vector2(-.58f,.95f),new Vector2(-.92f,.62f),
        new Vector2(-1,0),new Vector2(-1,-1.91f),new Vector2(-.89f,-2.04f),
        new Vector2(0,-2.06f),new Vector2(.89f,-2.04f),new Vector2(1,-1.91f)
    };
    void Triangle(int a,int b,int c)
    {
        indices.Add(a);indices.Add(b);indices.Add(c);
    }

    // Profile x/y hold metric distances to the two ends. One continuous
    // solid skin carries both the press-fit sleeves and the rail body.
    int Ring(End e,bool first,float offset,float length,int previous=-1)
    {
        bool joint=e.adjacent!=null;
        V p=e.p+e.tangent*offset,axis=e.tangent;
        float r=e.radius;
        if(offset==0&&joint)
        {
            p=(e.p+e.adjacent.p)*.5f;
            axis=(e.tangent-e.adjacent.tangent).normalized;
            r=(r+e.adjacent.radius)*.5f;
        }
        if(!first)axis=-axis;
        V side=V.Cross(V.up,axis).normalized,up=V.Cross(axis,side);
        float sleeve=offset<.071f?.006f:0;
        float run=first?offset:length-offset;
        int start=positions.Count;
        for(int j=0;j<Sides;j++)
        {
            Vector2 pt=outline[j], edge=outline[(j+1)%Sides]-outline[(j+Sides-1)%Sides];
            V n=(side*edge.y-up*edge.x).normalized;
            // Widen the sleeve sideways and underneath. Its crown stays
            // flush with the walkable top, including immediately after a bend.
            float height=pt.y*r+Mathf.Min(0,pt.y)*sleeve;
            positions.Add(p+side*(pt.x*(r+sleeve))+up*height);
            normals.Add(n);
            profile.Add(new Vector4(run,length-run,pt.y,r));
            if(previous<0)continue;
            int a=start+j,b=start+(j+1)%Sides;
            int u=previous+j,v=previous+(j+1)%Sides;
            Triangle(u,v,b);Triangle(u,b,a);
        }
        if(offset!=0||joint)return start;
        int center=positions.Count;
        positions.Add(p);normals.Add(-e.tangent);profile.Add(new Vector4(0,0,0,-r));
        for(int j=0;j<Sides;j++)
        {
            positions.Add(positions[start+j]);
            normals.Add(-e.tangent);
            profile.Add(new Vector4(0,0,outline[j].y,-r));
            int a=center+1+j,b=center+1+(j+1)%Sides;
            if(first) Triangle(center,b,a); else Triangle(center,a,b);
        }
        return start;
    }

    void Section(End a,End b)
    {
        float len=V.Distance(a.p,b.p);
        int last=Ring(a,true,0,len);
        last=Ring(a,true,.068f,len,last);
        last=Ring(a,true,.083f,len,last);
        last=Ring(b,false,.083f,len,last);
        last=Ring(b,false,.068f,len,last);
        Ring(b,false,0,len,last);
    }
    internal void Bake(System.Action<Mesh> attach)
    {
        foreach(var span in spans){Join(span.a);Join(span.b);}
        for(int i=0;i<spans.Count;i++)
        {
            var span=spans[i];
            Section(span.a,span.b);
            if(i+1<spans.Count && spans[i+1].section==span.section)continue;
            var mesh=new Mesh{name="Circuit · "+span.section,
                indexFormat=positions.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
            mesh.SetVertices(positions);mesh.SetNormals(normals);mesh.SetUVs(0,profile);
            mesh.SetTriangles(indices,0);
            mesh.UploadMeshData(true);
            attach(mesh);batches++;triangles+=indices.Count/3;
            positions.Clear();normals.Clear();profile.Clear();indices.Clear();
        }
        Debug.Log($"[HanshinRail] spans={spans.Count+duplicates} unique={spans.Count} duplicates={duplicates} sleeves={joins} bends={bends} cappedEnds={2*(spans.Count-joins)} maxJoinMm={widest*1000:F1} batches={batches} triangles={triangles}");
    }
}
