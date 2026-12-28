using System.IO;
using UnityEngine;

internal sealed partial class HanshinArchitecture
{
    // Context uses the existing sector culling and physics registration.
    // No separate camera hook, static meshes or persistent scene objects.
    internal void LoadChukyoContext()
    {
        var data=Resources.Load<TextAsset>("Chukyo/Context/Toyoake");
        if (!data) throw new InvalidDataException("Chukyo surroundings missing");
        int before=Tris, sectors=FieldSections;
        try { ReadDistrict(data,null,true); }
        finally { Resources.UnloadAsset(data); }
        Debug.Log($"[ChukyoContext] Toyoake and Midori, sectors={FieldSections-sectors}, triangles={Tris-before}. © OpenStreetMap contributors (ODbL), processed elevation tiles from GSI Japan. See CHUKYO-GEODATA.txt.");
    }
}
