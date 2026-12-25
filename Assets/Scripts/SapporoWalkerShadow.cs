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
    static SapporoWalkerShadow activeCaster;
    internal static bool TryGroundOrigin(out Vector3 position){
        var caster=activeCaster;
        position=Vector3.zero;
        if(caster==null||!caster.root||!caster.ProofEnabled)return false;
        var p=caster.root.position;position=new Vector3(p.x,caster.GroundY,p.z);return true;
    }
    internal float GroundY {get;set;}
    internal RenderTexture Mask => mask;
    internal bool ProofEnabled {get;set;}=true;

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
        activeCaster=this;
        RenderPipelineManager.beginCameraRendering+=Project;
    }

    void Project(ScriptableRenderContext context,Camera cam)
    {
        if(cam!=camera || !root) return;
        var cmd=CommandBufferPool.Get("Sapporo • walker shadow");
        try
        {
            if(!ProofEnabled){cmd.SetGlobalVector(OriginId,Vector4.zero);context.ExecuteCommandBuffer(cmd);return;}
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
        if(activeCaster==this)activeCaster=null;
        Shader.SetGlobalVector(OriginId,Vector4.zero);
        Shader.SetGlobalTexture(ShadowId,null);
        mask.Release();
        UnityEngine.Object.Destroy(mask);
        UnityEngine.Object.Destroy(ink);
    }
}
