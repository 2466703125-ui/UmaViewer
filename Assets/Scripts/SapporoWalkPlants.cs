using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoDetail
{
    // Sample before Flush uploads the render mesh. Only these small point sets
    // survive until the first walk. The cooked meshes then live with the course.
    readonly List<(string name,V[] points,int[] faces)> plantShapes=new List<(string,V[],int[])>();
    readonly List<Mesh> walkPlants=new List<Mesh>();
    V[] crownBuffer=Array.Empty<V>();

    void CaptureTrunk(int start)
    {
        // Keep both rings of the actual tapered, leaning tube. Convex cooking
        // closes the ends. Thin branches and individual roots do not block.
        int count=vertices.Count-start;
        var points=new V[count];
        vertices.CopyTo(start,points,0,count);
        var faces=new int[3*count];
        for(int i=0;i<faces.Length;i++) faces[i]=indices[indices.Count-faces.Length+i]-start;
        plantShapes.Add(("Outer trunk",points,faces));
    }

    const int BushSides=16, BushRings=5, HedgeSides=12, HedgeRings=3;
    static readonly int[] BushFaces=PlantFaces(BushSides,BushRings);
    static readonly int[] HedgeFaces=PlantFaces(HedgeSides,HedgeRings);

    // Each direction picks a vertex of a dense crown. The convex cooker
    // joins the samples within ONE plant, never across gaps in the planting.
    // Two poles plus 5 x 16 samples yield at most 160 triangles in the hull.
    void CaptureCanopy(int start,V axis,bool round)
    {
        int count=0;
        if(crownBuffer.Length<vertices.Count-start) crownBuffer=new V[vertices.Count-start];
        for(int i=start;i<vertices.Count;i++)
            if(colors[i].a==254) crownBuffer[count++]=vertices[i]; // Crown, not the sparse sprigs
        if(count==0) return;

        V Support(V dir)
        {
            int best=0;
            float max=float.NegativeInfinity;
            for(int i=0;i<count;i++)
            {
                V p=crownBuffer[i];
                float projection=p.x*dir.x+p.y*dir.y+p.z*dir.z;
                if(projection>max) { best=i; max=projection; }
            }
            return crownBuffer[best];
        }

        int sides=round?BushSides:HedgeSides,rings=round?BushRings:HedgeRings;
        V across=round?V.right:V.Cross(V.up,axis).normalized;
        V other=V.Cross(axis,across);
        var points=new V[2+rings*sides];
        points[0]=Support(-axis);
        points[points.Length-1]=Support(axis);
        for(int i=0;i<sides;i++)
        {
            float angle=i*(2*PI/sides);
            V side=across*Cos(angle)+other*Sin(angle);
            for(int j=0;j<rings;j++)
            {
                float elevation=PI*((j+1f)/(rings+1)-.5f);
                points[1+j*sides+i]=Support(side+axis*Tan(elevation));
            }
        }
        plantShapes.Add((round?"Round shrub":"Hedge",points,round?BushFaces:HedgeFaces));
    }

    static int[] PlantFaces(int sides,int rings)
    {
        var faces=new List<int>(6*sides*rings);
        void Face(int a,int b,int c) { faces.Add(a); faces.Add(b); faces.Add(c); }
        for(int i=0;i<sides;i++)
        {
            int a=1+i,b=1+(i+1)%sides;
            Face(0,b,a);
            for(int j=1;j<rings;j++)
            {
                Face(a,b,b+sides);
                Face(a,b+sides,a+sides);
                a+=sides;
                b+=sides;
            }
            Face(1+rings*sides,a,b);
        }
        return faces.ToArray();
    }

    internal void AddWalkPlants(GameObject props)
    {
        foreach(var shape in plantShapes)
        {
            var mesh=new Mesh { name=shape.name };
            owned.Add(mesh);
            mesh.vertices=shape.points;
            mesh.triangles=shape.faces;
            walkPlants.Add(mesh);
        }
        plantShapes.Clear();
        foreach(var mesh in walkPlants)
        {
            var plant=props.AddComponent<MeshCollider>();
            plant.convex=true;
            plant.sharedMesh=mesh;
        }
    }
}

internal sealed partial class SapporoWalkSurface
{
    internal void CheckPlants(SapporoDetail details,Action<bool,string> expect)
    {
        // Isolated shrub in the infield. Probe in both directions, including
        // a line just above the canopy where the old sphere could block a jump.
        void Probe(V center,V side,float min,float max,string name)
        {
            var origin=details.transform.TransformPoint(center+side*2);
            bool found=world.Raycast(origin,-side,out var hit,2,Walls,QueryTriggerInteraction.Ignore);
            float distance=2-hit.distance;
            bool correct=found && hit.collider is MeshCollider plant && plant.convex &&
                plant.sharedMesh.name==name && distance>=min && distance<=max;
            expect(correct,$"{name} side={side} edge={distance:F3}m hit={(found?hit.collider.name:"none")}");
        }
        V bush=new V(-59.9234f,.73f,-20.0688f);
        Probe(bush,V.right,.72f,1.15f,"Round shrub");
        Probe(bush,V.left,.72f,1.15f,"Round shrub");
        V hedge=new V(-3.9f,.95f,52.942f);
        Probe(hedge,V.back,.39f,.64f,"Hedge");
        Probe(hedge,V.forward,.39f,.64f,"Hedge");
        V center=details.transform.TransformPoint(bush);
        expect(!Snap(center,out _) && Clear(center+V.up*1.1f,Walls),"shrub solid inside, clear above crown");
        V start=details.transform.TransformPoint(hedge+V.back*2);
        bool placed=Snap(start,out var feet);
        var stopped=Move(feet,V.forward*1.3f,out bool wall);
        expect(placed && wall && Snap(stopped,out _) && stopped.z>start.z+.98f &&
            stopped.z<start.z+1.28f,$"approach clipped hedge z={stopped.z:F3}");
    }
}
