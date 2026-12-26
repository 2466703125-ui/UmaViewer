using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

// The three upper UV islands were measured on Tokyo's own base00 atlas.
// Pair triangle halves by their common diagonal. This preserves irregular
// mitres and sloped sections without measuring the horizontal projection
// twice or guessing where another segment should begin.
internal sealed class TokyoTrackRails
{
    readonly HanshinRailwork[] covers = { new HanshinRailwork(), new HanshinRailwork(), new HanshinRailwork() };
    readonly Dictionary<Vector2Int, List<(int type, V a, V b)>> seen =
        new Dictionary<Vector2Int, List<(int type, V a, V b)>>();
    readonly Dictionary<(V low, V high), V> half = new Dictionary<(V, V), V>();
    int extracted, duplicate, unmatched;

    static int Type(float low, float high)
    {
        if (Mathf.Abs(low-.392578f)<.001f && Mathf.Abs(high-.404297f)<.001f) return 0;
        if (Mathf.Abs(low-.4400f)<.00135f && Mathf.Abs(high-.451172f)<.001f) return 1;
        if (Mathf.Abs(low-.486328f)<.001f && Mathf.Abs(high-.4982f)<.001f) return 2;
        return -1;
    }

    bool First(int type, V a, V b)
    {
        V c=(a+b)*.5f;
        var k = new Vector2Int(Mathf.FloorToInt(c.x), Mathf.FloorToInt(c.z));
        const float d = .030f*.030f;
        for (int dz=-1;dz<=1;dz++) for (int dx=-1;dx<=1;dx++)
        {
            if (!seen.TryGetValue(k+new Vector2Int(dx,dz),out var rows)) continue;
            foreach (var r in rows)
                if (r.type==type && (((r.a-a).sqrMagnitude<d && (r.b-b).sqrMagnitude<d)
                                  || ((r.a-b).sqrMagnitude<d && (r.b-a).sqrMagnitude<d)))
                    return false;
        }
        if (!seen.TryGetValue(k,out var group)) seen[k]=group=new List<(int,V,V)>(1);
        group.Add((type,a,b));
        return true;
    }

    void Sample(MeshFilter f, Transform root, List<(V a, V b)> tops)
    {
        half.Clear();
        Mesh m=f.sharedMesh;
        V[] v=m.vertices;
        var uv=m.uv;
        if (uv.Length!=v.Length) return;
        int[] t=m.triangles;
        Matrix4x4 relative=root.worldToLocalMatrix*f.transform.localToWorldMatrix;
        for (int k=0;k<t.Length;k+=3)
        {
            int a=t[k], b=t[k+1], c=t[k+2];
            float low=Mathf.Min(uv[a].y,Mathf.Min(uv[b].y,uv[c].y));
            float high=Mathf.Max(uv[a].y,Mathf.Max(uv[b].y,uv[c].y));
            int type=Type(low,high);
            if (type<0) continue;
            float ab=(v[a]-v[b]).sqrMagnitude, bc=(v[b]-v[c]).sqrMagnitude, ca=(v[c]-v[a]).sqrMagnitude;
            if (ab<.1225f && bc<.1225f && ca<.1225f) continue; // Native cap, no longitudinal span
            if (bc<ab && bc<=ca) (a,b,c)=(b,c,a);
            else if (ca<ab) (a,b,c)=(c,a,b);
            if (Mathf.Abs(uv[b].y-uv[c].y)<.001f) (a,b)=(b,a);
            V p=relative.MultiplyPoint3x4(v[a]), q=relative.MultiplyPoint3x4(v[b]);
            float width=(p-q).magnitude;
            if (width<.044f || width>.205f) continue;
            // Order the diagonal by V. Two halves may have independent UV
            // vertices, so vertex indices are not valid connectivity keys.
            var key = uv[b].y < uv[c].y ? (v[b],v[c]) : (v[c],v[b]);
            V center=(p+q)*.5f;
            if (!half.TryGetValue(key,out V start)) { half.Add(key,center); continue; }
            half.Remove(key);
            float length=V.Distance(start,center);
            if (length<.35f || length>12f) continue;
            extracted++;
            if (!First(type,start,center)) { duplicate++; continue; }
            // 80 x 130 mm nominal native section. The 4 mm wrap sits inside
            // the sleeves. Its visible crown is 2 mm above the stock top.
            V rise=V.up*.002f;
            const float radius=.044f;
            tops.Add((root.TransformPoint(start+rise),root.TransformPoint(center+rise)));
            V axis=rise-V.up*radius;
            covers[type].Add(start+axis, center+axis, radius, f.name);
        }
        unmatched+=half.Count;
    }

    internal void Bake(Transform root, MeshFilter[] source, List<(V a, V b)> tops,
                       Action<Mesh,Material> attach, Shader shader, Action<Material> keep)
    {
        // Activity for all rachi_* branches remains solely under the course
        // selector. Never bake them into the permanent beams or walk tops.
        foreach (MeshFilter f in source)
        {
            string n=f.name;
            if (n.Length!=9 || !n.StartsWith("fence0",StringComparison.Ordinal) ||
                n[6]<'1'||n[6]>'8'||!n.EndsWith("_H",StringComparison.Ordinal)) continue;
            if (!f.sharedMesh || !f.sharedMesh.isReadable || !f.gameObject.activeInHierarchy) continue;
            var r=f.GetComponent<MeshRenderer>();
            if (r && r.enabled && !r.forceRenderingOff) Sample(f,root,tops);
        }
        int batches=0, triangles=0;
        for (int type=0;type<covers.Length;type++)
        {
            var mat=new Material(shader){ name = "Fuchu rail " + type };
            keep(mat);
            mat.SetFloat("_Type",type);
            covers[type].Bake(mesh =>
            {
                mesh.name+=" Fuchu "+type;
                triangles+=(int)mesh.GetIndexCount(0)/3;
                batches++;
                attach(mesh,mat);
            });
        }
        Debug.Log($"[TokyoRails] extracted={extracted} duplicate={duplicate} tops={tops.Count} unpaired={unmatched} batches={batches} triangles={triangles}");
    }
}
