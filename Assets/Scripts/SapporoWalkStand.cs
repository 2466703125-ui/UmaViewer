using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoStudy
{
    // Populated by ClubSeating at the same time as the visible slabs.
    internal readonly List<(float x,float width,float y,float z,float rise,float tread,
        int count,float firstTop)> walkFlights=new List<(float,float,float,float,float,float,int,float)>();
}

internal sealed partial class SapporoWalkSurface
{
    // base04 combines walls, entrance paving, lower stair ramps, a rear
    // crosswalk one storey above the side door, and several inaccessible roofs.
    // Split in course coordinates. Never turn an entire building into ground.
    static bool StandFloor(V a,V b,V c)
    {
        var lo=V.Min(a,V.Min(b,c));
        var hi=V.Max(a,V.Max(b,c));
        if(lo.z<142.9f || hi.z>165.3f || lo.x< -49.35f || hi.x>107.6f ||
            lo.y<-.02f || hi.y>4.95f || V.Cross(b-a,c-a).normalized.y<.9f) return false;
        // Includes the west ramp, the two tiled passages and the first landing.
        if(hi.y<=1.26f) return true;
        if(lo.z>160 && lo.y>4.88f) return true;
        // Sloping seat decals are 4 cm above the long ramp. Keep them off
        // the wall layer too. The actual folded seats are separate fittings.
        return lo.y>1.24f && lo.y<1.31f && hi.y>4.88f;
    }

    void AddStand(MeshFilter source,SapporoDetail details)
    {
        var mesh=source.sharedMesh;
        if(!mesh.isReadable)
        {
            Node(source.name,source.transform,WallLayer).AddComponent<MeshCollider>().sharedMesh=mesh;
            return;
        }
        var p=mesh.vertices;
        var t=mesh.triangles;
        var local=details.transform.worldToLocalMatrix*source.transform.localToWorldMatrix;
        var walls=new List<int>(t.Length);
        var ground=new List<V>();
        var faces=new List<int>();
        for(int i=0;i<t.Length;i+=3)
        {
            V a=local.MultiplyPoint3x4(p[t[i]]),b=local.MultiplyPoint3x4(p[t[i+1]]),
                c=local.MultiplyPoint3x4(p[t[i+2]]);
            if(!StandFloor(a,b,c))
            {
                walls.Add(t[i]); walls.Add(t[i+1]); walls.Add(t[i+2]);
                continue;
            }
            int n=ground.Count;
            ground.Add(a); ground.Add(b); ground.Add(c);
            faces.Add(n); faces.Add(n+1); faces.Add(n+2);
        }
        var shell=Own(new Mesh {name=source.name+" walls",indexFormat=mesh.indexFormat});
        shell.vertices=p;
        shell.SetTriangles(walls,0);
        Node(source.name,source.transform,WallLayer).AddComponent<MeshCollider>().sharedMesh=shell;
        if(ground.Count==0) return;

        var study=details.GetComponentInChildren<SapporoStudy>();
        // The original ramps support seams and the landings. Overlay the
        // actual tread tops, rounding each riser across less than one step.
        // Blend the tallest 34 cm rise over 48 cm to keep normal.y above .8.
        if(study && study.SummerActive)
        foreach(var f in study.walkFlights)
        {
            float half=Mathf.Min(f.tread*.5f,.24f);
            float left=f.x-f.width*.5f,right=f.x+f.width*.5f;
            void Strip(float start,float y0,float end,float y1)
            {
                if(end-start<.0001f) return;
                int n=ground.Count;
                ground.Add(new V(left,y0,start)); ground.Add(new V(left,y1,end));
                ground.Add(new V(right,y1,end)); ground.Add(new V(right,y0,start));
                faces.Add(n); faces.Add(n+1); faces.Add(n+2);
                faces.Add(n); faces.Add(n+2); faces.Add(n+3);
            }
            for(int row=0;row<f.count;row++)
            {
                float z=f.z+row*f.tread,top=f.firstTop+row*f.rise;
                Strip(z-half,row==0?f.y:top-f.rise,z+half,top);
                Strip(z+half,top,z+f.tread-(row+1==f.count?0:half),top);
            }
        }
        var pavement=Own(new Mesh {name="Stand entrances and lower stairs"});
        pavement.SetVertices(ground);
        pavement.SetTriangles(faces,0);
        Node(pavement.name,details.transform,FloorLayer).AddComponent<MeshCollider>().sharedMesh=pavement;
        Debug.Log($"[WalkSurface] stand floors={(t.Length-walls.Count)/3} stair triangles={faces.Count/3-(t.Length-walls.Count)/3}");
    }

    internal void CheckStandGeometry(Action<bool,string> expect)
    {
        void Route(float x,float stop,string label)
        {
            bool ok=Snap(new V(x,0,141),out var start);
            var end=Move(start,V.forward*28);
            var back=Move(end,V.back*(end.z-start.z));
            expect(ok && Mathf.Abs(end.z-stop)<.035f && Mathf.Abs(end.y)<.04f &&
                V.Distance(back,start)<.03f,$"stand {label} x={x:F3} stop={end:F3} back={back:F3}");
        }
        Route(22.875f,159.595f-Radius-Skin,"entrance");
        Route(78.855f,165.208f-Radius-Skin,"door");
        Route(75,159.625f-Radius-Skin,"left panel");
        Route(81,159.625f-Radius-Skin,"right panel");
        Route(77.605f,159.4815f-Radius-Skin,"left jamb");
        Route(80.105f,159.4815f-Radius-Skin,"right jamb");
        foreach(float x in new[]{-13.85f,33f,33.95f,46.75f})
        {
            bool ok=Snap(new V(x,0,141),out var start);
            var top=Move(start,V.forward*21);
            var back=Move(top,V.back*21);
            expect(ok && Mathf.Abs(top.y-4.897f)<.02f && Mathf.Abs(top.z-162)<.02f &&
                V.Distance(back,start)<.03f,$"stand aisle x={x:F2} top={top:F3} back={back:F3}");
        }
        foreach(float x in new[]{33.5f,36f})
        {
            bool ok=Snap(new V(x,0,141),out var start);
            var stop=Move(start,V.forward*21);
            expect(ok && stop.z>147 && stop.z<148.15f,$"stand {(x<35?"handrail":"seat")} stop={stop:F3}");
        }
        bool lower=Snap(new V(78.855f,0,162),out var below);
        bool upper=Snap(new V(78.855f,4.9f,162),out var above);
        expect(lower && upper && below.y<.04f && above.y>4.88f,
            $"stand stacked floors lower={below.y:F3} upper={above.y:F3}");
    }
}
