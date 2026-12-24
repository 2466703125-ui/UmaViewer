using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

// Reuse the venue builder's position and index buffers before it drops the
// render mesh's CPU copy. These meshes belong to the venue across walk sessions.
internal sealed partial class SapporoStudy
{
    internal readonly List<Mesh> walkRails=new List<Mesh>();

    void RememberRailSector(List<V> vertices,List<int> triangles)
    {
        var mesh=new Mesh { name="Running rail",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
        owned.Add(mesh);
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles,0);
        walkRails.Add(mesh);
    }
}

internal sealed partial class SapporoDetail
{
    readonly List<V> framePoints=new List<V>();
    readonly List<int> frameIndices=new List<int>();
    Mesh walkFrames;

    // Only the metal pipes of the public fence. The wire panels already
    // belong to the base meshes. No faces are added across the entry gates.
    void CaptureFenceFrame(int firstVertex,int firstIndex)
    {
        int offset=framePoints.Count-firstVertex;
        for(int i=firstVertex;i<vertices.Count;i++) framePoints.Add(vertices[i]);
        // Landscape.Tube is drawn two-sided with inward winding. Physics
        // raycasts need the front face on the outside of the pipe.
        for(int i=firstIndex;i<indices.Count;i+=3)
        {
            frameIndices.Add(indices[i]+offset);
            frameIndices.Add(indices[i+2]+offset);
            frameIndices.Add(indices[i+1]+offset);
        }
    }

    internal void AddFenceFrames(GameObject props)
    {
        if(!walkFrames && framePoints.Count>0)
        {
            walkFrames=new Mesh { name="Public fence frames",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
            owned.Add(walkFrames);
            walkFrames.SetVertices(framePoints);
            walkFrames.SetTriangles(frameIndices,0);
            framePoints.Clear();
            frameIndices.Clear();
            framePoints.TrimExcess();
            frameIndices.TrimExcess();
        }
        if(walkFrames) props.AddComponent<MeshCollider>().sharedMesh=walkFrames;
    }
}
