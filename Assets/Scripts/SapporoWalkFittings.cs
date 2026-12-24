using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoStudy
{
    // Keep only structural triangles while the procedural buffers still
    // exist. Reuse them each time the player enters third-person mode.
    readonly List<(MeshRenderer renderer,Mesh mesh)> walkFittings=new List<(MeshRenderer,Mesh)>();
    readonly List<(int first,int end)> walkTrunks=new List<(int,int)>();
    Mesh shelterRoof;

    void CaptureTrunk(int firstIndex)=>walkTrunks.Add((firstIndex,faces.Count));

    void CaptureFittings(string label,MeshRenderer renderer)
    {
        switch(label)
        {
            case "Zelkova":
            case "Avenue • timber":
                foreach(var (first,end) in walkTrunks) CaptureSolid(renderer,first,end);
                walkTrunks.Clear();
                break;
            case "Avenue • tree wells":
            case "Avenue • slatted seats":
            case "Avenue • beds":
            case "Concourse • planter walls":
            case "Course • plaza lanterns and pendants":
            case "Stands, circulation and roof plant":
            case "Club • precast returns":
            case "Club • curtain framing and roof steel":
                CaptureSolid(renderer);
                break;
            case "Club • moulded seats":
            case "Club • reflective glazing":
                CaptureSolid(renderer,twoSided:true);
                break;
        }
    }

    void CaptureSolid(MeshRenderer renderer,int firstIndex=0,int endIndex=-1,bool twoSided=false)
    {
        string label=renderer.name;
        if(endIndex<0) endIndex=faces.Count;
        var vertices=new List<V>();
        var indices=new List<int>();
        var remap=new Dictionary<int,int>();
        int Vertex(int source)
        {
            if(remap.TryGetValue(source,out int index)) return index;
            index=vertices.Count;
            vertices.Add(points[source]);
            remap.Add(source,index);
            return index;
        }
        for(int i=firstIndex;i<endIndex;i+=3)
        {
            int a=faces[i],b=faces[i+1],c=faces[i+2];
            V p=points[a],q=points[b],r=points[c];
            // Skip upper storeys and the guide strips embedded in the paving.
            if(p.y>7.8f && q.y>7.8f && r.y>7.8f) continue;
            if(p.y<.07f && q.y<.07f && r.y<.07f && label=="Club • curtain framing and roof steel") continue;
            // Render planks use explicit normals. PhysX uses winding alone.
            if(V.Dot(V.Cross(q-p,r-p),normals[a]+normals[b]+normals[c])<0) (b,c)=(c,b);
            a=Vertex(a); b=Vertex(b); c=Vertex(c);
            indices.Add(a); indices.Add(b); indices.Add(c);
            if(twoSided) { indices.Add(c); indices.Add(b); indices.Add(a); }
        }
        if(indices.Count==0) return;
        var mesh=new Mesh { name="Walk • "+label };
        owned.Add(mesh);
        if(vertices.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices);
        mesh.SetTriangles(indices,0);
        walkFittings.Add((renderer,mesh));
    }

    internal void AddWalkFittings(GameObject props,GameObject paving,GameObject platforms)
    {
        if(SummerActive) foreach(var apron in Aprons)
        {
            var pad=paving.AddComponent<BoxCollider>();
            pad.center=new V(apron.x,.003f,apron.y);
            pad.size=new V(apron.z*2,.03f,apron.w*2);
        }
        foreach(var (renderer,mesh) in walkFittings)
            if(renderer && renderer.enabled && !renderer.forceRenderingOff && renderer.gameObject.activeInHierarchy)
            {
                bool platform=renderer.name=="Concourse • planter walls" || renderer.name=="Avenue • beds" ||
                    renderer.name=="Avenue • slatted seats";
                (platform?platforms:props).AddComponent<MeshCollider>().sharedMesh=mesh;
            }

        // A shared four-sided roof leaves space for both the runner and camera.
        if(!shelterRoof)
        {
            const float w=2.265f,d=2.30f,y=2.585f;
            shelterRoof=new Mesh { name="Walk • shelter roof",
                vertices=new[]{new V(-w,y,-d),new V(-w,y,d),new V(w,y,d),new V(w,y,-d),new V(0,3.51f,0)},
                triangles=new[]{0,1,4,1,2,4,2,3,4,3,0,4,1,0,4,2,1,4,3,2,4,0,3,4} };
            owned.Add(shelterRoof);
        }
        foreach(var shelter in Shelters)
        {
            var frame=new GameObject("Picnic shelter") { layer=props.layer };
            SceneManager.MoveGameObjectToScene(frame,props.scene);
            frame.transform.SetParent(props.transform,false);
            frame.transform.localPosition=new V(shelter.x,0,shelter.z);
            frame.transform.localRotation=Quaternion.Euler(0,-shelter.y,0);
            frame.AddComponent<MeshCollider>().sharedMesh=shelterRoof;
            AddShelterFrame(frame);
        }
    }

    // The shared FBX has no CPU vertices in a player. Follow the dimensions
    // in Tools/sapporo_shelter.py, including the 30-degree rotated instance.
    static void AddShelterFrame(GameObject frame)
    {
        void Box(float x,float y,float z,float width,float height,float depth)
        {
            var box=frame.AddComponent<BoxCollider>();
            box.center=new V(x,y,z);
            box.size=new V(width,height,depth);
        }
        Box(0,.77f,0,.799f,.08f,2.14f);
        Box(0,.32f,0,.12f,.12f,1.62f);
        for(int side=-1;side<=1;side+=2)
        {
            Box(side*.82f,.46f,0,.377f,.075f,2.14f);
            Box(0,.36f,side*.76f,2.06f,.12f,.11f);
            Box(0,.67f,side*.76f,.84f,.12f,.11f);
            Box(0,2.435f,side*1.95f,3.96f,.215f,.24f);
            Box(side*1.7f,2.435f,0,.24f,.215f,4.46f);
            for(int end=-1;end<=1;end+=2)
            {
                float x=side*1.70f,z=end*1.95f;
                Box(x,.15f,z,.405f,.3f,.405f);
                Box(x,.39f,z,.30f,.20f,.30f);
                Box(x,1.465f,z,.271f,2.01f,.271f);
                Box(x,2.32f,z,.36f,.12f,.36f);
            }
        }
    }
}

internal sealed partial class SapporoWalkSurface
{
    internal void CheckFittings(System.Action<bool,string> expect)
    {
        void Top(float x,float z,float y,string name)
        {
            bool found=world.Raycast(new V(x,1.4f,z),V.down,out var hit,1.4f,Walls,QueryTriggerInteraction.Ignore);
            expect(found && Mathf.Abs(hit.point.y-y)<.005f,$"fitting {name} y={hit.point.y:F3}");
        }
        Top(92,138.76f,.5085f,"seat");
        Top(92,138.976f,.906f,"seat back");
        Top(91,128,.2335f,"flower bed");
        Top(42,117.17f,.386f,"finish planter");
        bool open=Snap(new V(104,0,133),out var start) && Snap(new V(105.14f,0,132.14f),out _);
        V rim=open?Move(start,V.back*2):V.zero;
        expect(open && rim.z>132.29f && rim.z<132.4f,$"round well corner and rim z={rim.z:F3}");
        expect(!Snap(new V(95.6f,0,126.45f),out _) && Snap(new V(96.13f,0,126.45f),out _),
            "plaza lamp blocks at foot only within its outline");
        void Shelter(float x,float z,float yaw)
        {
            V Point(float dx,float dz)=>new V(x,0,z)+Quaternion.Euler(0,yaw,0)*new V(dx,0,dz);
            bool ok=Snap(Point(0,1.8f),out var from) && Snap(Point(1.36f,0),out _) &&
                !Snap(Point(0,0),out _) && !Snap(Point(1.7f,1.95f),out _);
            ok&=world.Raycast(Point(.5f,1.3f)+V.up*1.5f,V.up,out var roof,2,Walls,QueryTriggerInteraction.Ignore)
                && Mathf.Abs(roof.point.y-2.987f)<.01f;
            V stop=Move(from,Point(0,0)-from);
            float distance=V.ProjectOnPlane(stop-Point(0,0),V.up).magnitude;
            expect(ok && Mathf.Abs(distance-1.408f)<.03f,$"shelter yaw={yaw:F0} table edge={distance:F3}");
        }
        Shelter(-91.78f,-29.87f,0);
        Shelter(-131.32f,-13.65f,-30);
    }
}
