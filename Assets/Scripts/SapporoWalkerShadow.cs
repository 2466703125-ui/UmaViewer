using System;
using UnityEngine;
using UnityEngine.Rendering;

// Render a small, moving silhouette from the existing skinned renderers.
// This also works in raster mode and never rebuilds the static DXR scene.
internal sealed class SapporoWalkerShadow : IDisposable
{
    static readonly int OriginId=Shader.PropertyToID("_WalkerOrigin");
    static readonly int ShadowId=Shader.PropertyToID("_WalkerMask");
    readonly SkinnedMeshRenderer[] parts;
    readonly Material ink;
    readonly RenderTexture mask;
    readonly Camera camera;
    readonly Transform root;
    internal float GroundY {get;set;}

    internal SapporoWalkerShadow(Transform body,Camera cam)
    {
        camera=cam;
        root=body;
        GroundY=body.position.y;
        parts=body.GetComponentsInChildren<SkinnedMeshRenderer>();
        ink=new Material(Resources.Load<Shader>("SapporoStudy/WalkerShadow"));
        mask=new RenderTexture(256,256,0,RenderTextureFormat.R8,RenderTextureReadWrite.Linear)
            {name="Sapporo • walker shadow",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        mask.Create();
        RenderPipelineManager.beginCameraRendering+=Project;
    }

    void Project(ScriptableRenderContext context,Camera cam)
    {
        if(cam!=camera || !root) return;
        var cmd=CommandBufferPool.Get("Sapporo • walker shadow");
        try
        {
            var p=root.position;
            // Ground receiver stays put while the skinned caster rises.
            float height=Mathf.Max(0,p.y-GroundY);
            cmd.SetGlobalVector(OriginId,new Vector4(p.x,GroundY,p.z,1+height));
            cmd.SetRenderTarget(mask);
            cmd.ClearRenderTarget(false,true,Color.black);
            foreach(var part in parts)
            {
                if(!part || !part.enabled || !part.gameObject.activeInHierarchy || !part.sharedMesh) continue;
                for(int i=0;i<part.sharedMesh.subMeshCount;i++) cmd.DrawRenderer(part,ink,i,0);
            }
            cmd.SetGlobalTexture(ShadowId,mask);
            context.ExecuteCommandBuffer(cmd);
        }
        finally { CommandBufferPool.Release(cmd); }
    }

    public void Dispose()
    {
        RenderPipelineManager.beginCameraRendering-=Project;
        Shader.SetGlobalVector(OriginId,Vector4.zero);
        Shader.SetGlobalTexture(ShadowId,null);
        mask.Release();
        UnityEngine.Object.Destroy(mask);
        UnityEngine.Object.Destroy(ink);
    }
}
