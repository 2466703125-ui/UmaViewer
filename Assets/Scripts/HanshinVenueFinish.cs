using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// The existing venue owns every structural mesh. This scoped finish layer
// references only its native window triangles, sky dome, and crowd nodes.
// Nothing is written back to a game bundle, nor to the Sapporo scene.
internal sealed class HanshinVenueFinish:IDisposable {
    readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
    readonly List<(Renderer renderer,bool hidden)> dome=new List<(Renderer,bool)>();
    readonly List<(Renderer renderer,bool hidden)> crowd=new List<(Renderer,bool)>();
    static readonly int[] climateIds=Array.ConvertAll(new[]{"_SapporoWeather","_SapporoTime","_SapporoSun","_SapporoWind","_SapporoAdvection"},Shader.PropertyToID);
    readonly Vector4[] previous=new Vector4[climateIds.Length];
    readonly Material air;
    MeshRenderer panes,panesGlow;
    readonly List<MeshRenderer> receivers=new List<MeshRenderer>();
    bool shadowEnabled=true,legacyShadow,biasOnlyShadow;
    Material shadowMaterial;
    static readonly int GrassShadowId=Shader.PropertyToID("_HanshinGrassShadow");
    RenderTexture panorama;
    Texture3D noise;
    bool active,disposed;
    float began,last,water;
    Vector2 drift;
    public int GlassTriangles{get;private set;}
    public int AudienceParts=>crowd.Count;
    public bool SkyReady=>panorama&&panorama.IsCreated()&&noise;
    T Own<T>(T value) where T:UnityEngine.Object{owned.Add(value);return value;}

    public HanshinVenueFinish(Transform course,Transform parent,GameObject sky,Material composite, bool tokyo=false) {
        air=composite;
        if(sky)foreach(var r in sky.GetComponentsInChildren<Renderer>(true))dome.Add((r,r.forceRenderingOff));
        foreach(var r in course.GetComponentsInChildren<Renderer>(true))
            if(r.name.StartsWith("audience",StringComparison.OrdinalIgnoreCase)) crowd.Add((r,r.forceRenderingOff));
        try{
            var hdr=Resources.Load<Texture2D>("SapporoStudy/kloofendal_48d_partly_cloudy_puresky_4k");
            var tone=Resources.Load<Shader>("SapporoStudy/DaylightDome");
            if(hdr&&tone&&tone.isSupported&&SystemInfo.supports3DTextures) {
                noise=Own(new Texture3D(64,64,64,TextureFormat.R8,false){name="Hanshin cloud field",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear});
                var bytes=new byte[64*64*64];new System.Random(807).NextBytes(bytes);noise.SetPixelData(bytes,0);noise.Apply(false,true);
                panorama=Own(new RenderTexture(4096,1024,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear){
                    name="Hanshin daylight spectrum",wrapModeU=TextureWrapMode.Repeat,wrapModeV=TextureWrapMode.Clamp});
                var convert=Own(new Material(tone));
                if(panorama.Create()){
                    var old=RenderTexture.active;try{Graphics.Blit(hdr,panorama,convert,0);}finally{RenderTexture.active=old;}
                    air.SetTexture("_Sky",panorama);air.SetTexture("_CloudNoise",noise);
                    if(!tokyo)BuildGlazing(course,parent);
                }
            }
        }catch(Exception e){Debug.LogWarning("[HanshinFinish] optional sky/glass disabled: "+e.Message);if(panorama)panorama.Release();if(panes)panes.enabled=false;}
        air.SetFloat("_WeatherSky",SkyReady?1:0);
        air.SetFloat("_PaneFinish",panes&&SkyReady?1:0);
        BuildReceivers(course);
        Debug.Log($"[HanshinFinish] skyline={SkyReady}, glassTriangles={GlassTriangles}, audienceParts={crowd.Count}");
    }
    void BuildGlazing(Transform course,Transform parent){
        var f=Array.Find(course.GetComponentsInChildren<MeshFilter>(),x=>x.name=="base04"&&x.sharedMesh&&x.sharedMesh.isReadable);
        var shader=Resources.Load<Shader>("HanshinGlazing");
        if(!f||!shader||!shader.isSupported)return;
        var source=f.GetComponent<MeshRenderer>();if(!source||!source.sharedMaterial||!source.sharedMaterial.mainTexture)return;
        var prior=f.sharedMesh;var v=prior.vertices;var uv=prior.uv;
        if(uv.Length!=v.Length)return;
        var p=new List<V>();var n=new List<V>();var t=new List<Vector2>();var room=new List<Vector2>();var ix=new List<int>();
        var world=f.transform.localToWorldMatrix;var toLocal=parent.worldToLocalMatrix;
        var across=new V(.30465f,0,.95246f);
        var triangles=prior.GetTriangles(0);float area=0;
        bool Band(float lo,float hi,float l,float h)=>lo>l&&hi<h;
        for(int i=0;i<triangles.Length;i+=3){
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            V pa=world.MultiplyPoint3x4(v[a]),pb=world.MultiplyPoint3x4(v[b]),pc=world.MultiplyPoint3x4(v[c]);
            V mid=(pa+pb+pc)/3,normal=V.Cross(pb-pa,pc-pa);
            float size=normal.magnitude;if(size<.0001f)continue;normal/=size;
            float lane=V.Dot(mid,across);
            if(lane<213||lane>260||mid.y<3||Mathf.Abs(normal.y)>.15f||Mathf.Abs(V.Dot(normal,across))<.90f)continue;
            float u0=Mathf.Min(uv[a].x,uv[b].x,uv[c].x),u1=Mathf.Max(uv[a].x,uv[b].x,uv[c].x);
            float v0=Mathf.Min(uv[a].y,uv[b].y,uv[c].y),v1=Mathf.Max(uv[a].y,uv[b].y,uv[c].y);
            // These were measured from the actual native 2048² atlas and mesh.
            if(u0<.5001f||u1>.664f||!(Band(v0,v1,.947f,.9998f)||Band(v0,v1,.814f,.867f)||Band(v0,v1,.746f,.800f)))continue;
            float sill=Mathf.Min(pa.y,pb.y,pc.y),height=Mathf.Max(pa.y,pb.y,pc.y)-sill;
            if(height<.08f)continue;
            int start=p.Count;
            p.Add(toLocal.MultiplyPoint3x4(pa));p.Add(toLocal.MultiplyPoint3x4(pb));p.Add(toLocal.MultiplyPoint3x4(pc));
            V norm=toLocal.MultiplyVector(normal).normalized;n.Add(norm);n.Add(norm);n.Add(norm);
            t.Add(uv[a]);t.Add(uv[b]);t.Add(uv[c]);var span=new Vector2(sill,height);room.Add(span);room.Add(span);room.Add(span);
            ix.Add(start);ix.Add(start+1);ix.Add(start+2);area+=size*.5f;
        }
        GlassTriangles=ix.Count/3;
        if(GlassTriangles<100){GlassTriangles=0;return;} // fail closed on a different asset revision
        var mesh=Own(new Mesh{name="Native base04 glass patches"});
        mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetUVs(0,t);mesh.SetUVs(1,room);mesh.SetTriangles(ix,0);mesh.UploadMeshData(true);
        var mat=Own(new Material(shader));mat.SetTexture("_Atlas",source.sharedMaterial.mainTexture);mat.SetTexture("_Sky",panorama);mat.SetTexture("_CloudNoise",noise);
        var go=new GameObject("阪神 · 真实立面玻璃");go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;panes=go.AddComponent<MeshRenderer>();panes.sharedMaterial=mat;
        panes.shadowCastingMode=ShadowCastingMode.Off;panes.receiveShadows=false;panes.enabled=false;
        var glow=Resources.Load<Shader>("HanshinGlazingGlow");
        if(glow&&glow.isSupported){
            var lamp=Own(new Material(glow));lamp.SetTexture("_Atlas",source.sharedMaterial.mainTexture);
            var lights=new GameObject("阪神 · 立面室内灯");lights.transform.SetParent(parent,false);
            lights.AddComponent<MeshFilter>().sharedMesh=mesh;panesGlow=lights.AddComponent<MeshRenderer>();panesGlow.sharedMaterial=lamp;
            panesGlow.shadowCastingMode=ShadowCastingMode.Off;panesGlow.receiveShadows=false;panesGlow.enabled=false;
        }
        Debug.Log($"[HanshinFinish] base04 selected {GlassTriangles} original triangles, area={area:F1} m²; no collider or extra DXR instances");
    }
    void BuildReceivers(Transform course){
        var shader=Resources.Load<Shader>("HanshinContactShadow");if(!shader||!shader.isSupported)return;
        var mat=shadowMaterial=Own(new Material(shader));var names=new HashSet<string>{"base_lm00","base_lm01","turf_lm00","turf_lm01","dirt_lm00","dirt_lm01"};
        foreach(var f in course.GetComponentsInChildren<MeshFilter>()){
            if(!f.sharedMesh||!names.Contains(f.name)||(f.TryGetComponent<Renderer>(out var original)&&!original.enabled))continue;
            var go=new GameObject("Hanshin contact receiver");go.transform.SetParent(f.transform,false);go.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;
            var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;mr.enabled=false;receivers.Add(mr);
        }
        var arch=course.GetComponentInChildren<HanshinArchitecture>();
        if(arch)foreach(var item in arch.WalkMeshes)if(item.floor){
            var go=new GameObject("Hanshin architecture contact receiver");go.transform.SetParent(arch.transform,false);go.AddComponent<MeshFilter>().sharedMesh=item.mesh;
            var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;mr.enabled=false;receivers.Add(mr);
        }
        Debug.Log("[HanshinFinish] actual terrain contact receivers="+receivers.Count);
    }
    public void ShowShadow(bool on){
        shadowEnabled=on;
        Shader.SetGlobalFloat(GrassShadowId,active&&on&&!legacyShadow&&!biasOnlyShadow?1:0);
        RefreshReceivers();
    }
    // The receiver fragment rejects anything >7m from the actor's feet.
    // Cull whole unrelated native/floor meshes first (conservative AABB);
    // no actor means no extra receiver draws. This is distinct from the
    // depth tolerance fix and keeps real foreground occlusion.
    void RefreshReceivers(){
        bool valid=SapporoWalkerShadow.TryGroundOrigin(out V center);
        foreach(var r in receivers)if(r){
            bool on=active&&shadowEnabled;
            if(on&&!legacyShadow){
                var b=r.bounds;var d=V.Max(V.zero, new V(Mathf.Abs(center.x-b.center.x),Mathf.Abs(center.y-b.center.y),Mathf.Abs(center.z-b.center.z))-b.extents);
                on=valid&&d.y<.42f&&d.x*d.x+d.z*d.z<50f;
            }
            if(r.enabled!=on)r.enabled=on;
        }
    }
    // A/B diagnostic only. The shipped renderer defaults to robust depth and
    // shaded grass, while old exact-depth behavior remains opt-in for proof.
    internal void ProofShadowMode(bool legacy,bool biasOnly){
        legacyShadow=legacy;biasOnlyShadow=biasOnly;
        if(shadowMaterial){
            shadowMaterial.SetFloat("_ReceiverDepth",legacy?3:4);
            shadowMaterial.SetFloat("_ReceiverOffset",legacy?0:-1);
        }
        ShowShadow(shadowEnabled);
    }
    public void Enable(bool audience){
        if(active||disposed)return;active=true;
        for(int i=0;i<climateIds.Length;i++)previous[i]=Shader.GetGlobalVector(climateIds[i]);
        if(SkyReady)foreach(var item in dome)if(item.renderer)item.renderer.forceRenderingOff=true;
        if(panes)panes.enabled=SkyReady;
        if(panesGlow)panesGlow.enabled=SkyReady;
        ShowShadow(shadowEnabled);
        began=last=Time.unscaledTime;drift=Vector2.zero;water=0;
        Audience(audience);
    }
    public void Audience(bool show){
        if(!active)return;
        foreach(var item in crowd)if(item.renderer)item.renderer.forceRenderingOff=!show||item.hidden;
    }
    public void Frame(V climate,Vector4 day,V sun){
        if(!active)return;
        RefreshReceivers();
        float now=Time.unscaledTime,dt=Mathf.Clamp(now-last,0,.12f);last=now;
        Vector2 dir=new Vector2(.73f,.68f).normalized;
        float strength=.24f+.66f*climate.y+.38f*climate.z;
        drift+=dir*(strength*dt);water=Mathf.MoveTowards(water,climate.y,dt*(climate.y>water?.9f:.11f));
        Shader.SetGlobalVector(climateIds[0],new Vector4(climate.x,climate.y,climate.z,now-began));
        Shader.SetGlobalVector(climateIds[1],day);
        Shader.SetGlobalVector(climateIds[2],new Vector4(sun.x,sun.y,sun.z,1));
        Shader.SetGlobalVector(climateIds[3],new Vector4(dir.x,dir.y,strength,water));
        Shader.SetGlobalVector(climateIds[4],new Vector4(drift.x,drift.y,0,1));
    }
    public void Disable(){
        if(!active)return;active=false;Shader.SetGlobalFloat(GrassShadowId,0);
        if(panes)panes.enabled=false;
        if(panesGlow)panesGlow.enabled=false;
        foreach(var r in receivers)if(r)r.enabled=false;
        foreach(var item in dome)if(item.renderer)item.renderer.forceRenderingOff=item.hidden;
        foreach(var item in crowd)if(item.renderer)item.renderer.forceRenderingOff=item.hidden;
        for(int i=0;i<climateIds.Length;i++)Shader.SetGlobalVector(climateIds[i],previous[i]);
    }
    public void Dispose(){
        if(disposed)return;Disable();disposed=true;
        if(panes)UnityEngine.Object.Destroy(panes.gameObject);
        if(panesGlow)UnityEngine.Object.Destroy(panesGlow.gameObject);
        foreach(var r in receivers)if(r)UnityEngine.Object.Destroy(r.gameObject);
        if(panorama)panorama.Release();
        foreach(var o in owned)if(o)UnityEngine.Object.Destroy(o);
    }
}
