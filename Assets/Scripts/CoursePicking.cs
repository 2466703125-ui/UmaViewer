using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class CourseScene
{
    // Most course meshes are GPU-only and have no physics colliders. Render
    // the texel under the pointer, preserving the depth test and cutout masks.
    Material pickMaterial;
    Texture2D pickPixel;
    readonly List<Renderer> pickRenderers = new List<Renderer>();
    readonly List<Material> pickMaterials = new List<Material>();
    static readonly int PickMask = Shader.PropertyToID("_CourseMask");
    static readonly int PickCutoff = Shader.PropertyToID("_CourseCutoff");

    bool PickCourse(Vector2 screen, out Vector3 point)
    {
        point = default;
        if (!cam.pixelRect.Contains(screen)) return false;
        if (!pickMaterial)
        {
            var shader = Resources.Load<Shader>("CoursePick");
            if (!shader || !shader.isSupported ||
                !SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBFloat)) return false;
            pickMaterial = new Material(shader);
            pickPixel = new Texture2D(1,1,TextureFormat.RGBAFloat,false,true);
        }

        // Crop the projection to one pixel. This also keeps texture derivatives
        // close to those of the full view on alpha-tested meshes.
        var uv = cam.ScreenToViewportPoint(screen);
        var projection = cam.projectionMatrix;
        projection.SetRow(0, (projection.GetRow(0) - (2*uv.x-1)*projection.GetRow(3))*cam.pixelWidth);
        projection.SetRow(1, (projection.GetRow(1) - (2*uv.y-1)*projection.GetRow(3))*cam.pixelHeight);
        pickMaterial.SetMatrix("_CourseVP", GL.GetGPUProjectionMatrix(projection,true)*cam.worldToCameraMatrix);
        var ray = cam.ScreenPointToRay(screen);
        var old = RenderTexture.active;
        var target = RenderTexture.GetTemporary(1,1,24,RenderTextureFormat.ARGBFloat,RenderTextureReadWrite.Linear);
        try
        {
            using (var commands = new CommandBuffer { name = "Course focus" })
            {
                commands.SetRenderTarget(target);
                commands.ClearRenderTarget(true,true,Color.clear);
                course.GetComponentsInChildren(false,pickRenderers);
                foreach (var r in pickRenderers)
                {
                    if (!(r is MeshRenderer || r is SkinnedMeshRenderer) || !r.enabled || r.forceRenderingOff
                        || (cam.cullingMask & (1 << r.gameObject.layer)) == 0 || !r.bounds.IntersectRay(ray)
                        || r.transform.IsChildOf(sky.transform)
                        || (precipitation && r.transform.IsChildOf(precipitation.transform))) continue;
                    r.GetSharedMaterials(pickMaterials);
                    for (int i=0;i<pickMaterials.Count;i++)
                    {
                        var m=pickMaterials[i];
                        if (!m || m.renderQueue>=2990) continue; // skip projected shadows, glass and effects
                        bool cutout=m.renderQueue==(int)RenderQueue.AlphaTest && m.HasProperty("_MainTex") && m.mainTexture;
                        commands.SetGlobalFloat(PickCutoff,cutout ? (m.HasProperty("_Cutoff") ? m.GetFloat("_Cutoff") : .5f) : 0);
                        if (cutout) commands.SetGlobalTexture(PickMask,m.mainTexture);
                        commands.DrawRenderer(r,pickMaterial,i,0);
                    }
                }
                commands.SetGlobalTexture(PickMask,Texture2D.whiteTexture);
                commands.SetGlobalFloat(PickCutoff,0);
                Graphics.ExecuteCommandBuffer(commands);
            }
            RenderTexture.active = target;
            pickPixel.ReadPixels(new Rect(0,0,1,1),0,0,false);
            var hit = pickPixel.GetPixel(0,0);
            if (hit.a<.5f) return false;
            point = new Vector3(hit.r,hit.g,hit.b);
            return true;
        }
        finally
        {
            RenderTexture.active = old;
            RenderTexture.ReleaseTemporary(target);
            pickRenderers.Clear();
            pickMaterials.Clear();
        }
    }

    void ReleasePicker()
    {
        if (pickPixel) Destroy(pickPixel);
        if (pickMaterial) Destroy(pickMaterial);
        pickPixel=null;
        pickMaterial=null;
    }
}
