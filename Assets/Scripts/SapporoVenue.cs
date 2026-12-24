using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoStudy
{
    // X/Z are hip-roof centres from base02, Y is the rotation in degrees.
    static readonly V[] Shelters={
        new V(-92.15f,0,-15.51f),new V(-137.09f,0,-46.56f),new V(-131.32f,30,-13.65f),
        new V(-112.53f,0,-12.37f),new V(-98.55f,0,-66.38f),new V(-91.78f,0,-29.87f),
        new V(-82.20f,0,-21.70f),new V(-73.90f,0,-14.76f),new V(-67.48f,0,-24.78f),
        new V(-41.41f,0,-34.84f)
    };
    static bool InsideShelter(V p)
    {
        foreach(var s in Shelters)
            if(Abs(p.x-s.x)<3.2f && Abs(p.z-s.z)<3.2f) return true;
        return false;
    }

    readonly List<GameObject> originalLayers=new List<GameObject>();
    readonly List<(MeshRenderer renderer,Material original,Material finish)> finishes
        =new List<(MeshRenderer,Material,Material)>();
    void SetVenue(bool enabled)
    {
        foreach(var go in originalLayers) if(go) go.SetActive(!enabled);
        foreach(var f in finishes) if(f.renderer) f.renderer.sharedMaterial=enabled?f.finish:f.original;
    }

    int stretches,trees,courseMeshes,stableBays;
    internal bool VenueReady => stretches>1750 && trees>150 && courseMeshes==6 && stableBays>=25 && grade && grade.IsCreated();
    void BuildVenue()
    {
        var basic=transform.parent.GetComponent<SapporoDetail>();
        var park=Plot("Turf Park",new Vector4(-80,-20,111,111),224,4096);
        for(int i=1;i<Shelters.Length;i++) AddShelter(park,Shelters[i]);
        ParkArchitecture(park);
        Bake(park);
        var venue=Plot("Sapporo",new Vector4(-60,-32,512,512),1024,4096);
        Grandstands(venue);
        ServiceYard(venue);
        RailCircuit(venue,basic);
        Canopy(venue,basic);
        Surroundings(venue);
        var finish=Paint(12,0xffffff,.85f,"japanese_cedar_planks");
        var foliage=Paint(13,0xffffff,1,"japanese_zelkova_bark");
        foreach(Transform t in transform.parent)
        {
            if(t==transform) continue;
            var r=t.GetComponent<MeshRenderer>();
            if(!r) continue;
            if(t.name.StartsWith("Rails ") || t.name=="Park • picnic shelters" ||
                t.name=="Park • mown turf and paving" || t.name=="Park • grass tufts")
                originalLayers.Add(t.gameObject);
            else if(t.name!="Contact shadows" && t.name!="Trackside still" &&
                    t.name!="Terrace tables" && t.name!="Park • comparison shelter")
                finishes.Add((r,r.sharedMaterial,t.name=="Outer trees" || t.name.StartsWith("Planting ")?foliage:finish));
        }
        PrepareReplacements();
        // The baked projection only sees geometry that belongs to the course.
        // Exclude horizontal terrain, sky, decorative backdrop panels and turf.
        CacheShadows();
        TrackSurface();
        Debug.Log($"[SapporoFull] surfaces={courseMeshes} spans={stretches} trees={trees} shelters={Shelters.Length} stableBays={stableBays}");
    }

    void RailCircuit(GameObject root,SapporoDetail basic)
    {
        railPaint=Paint(8,0xffffff,.45f);
        var sectors=new Dictionary<Vector2Int,List<int>>();
        for(int i=0;i<basic.rails.Count;i++)
        {
            var p=basic.rails[i].a;
            var cell=new Vector2Int(FloorToInt(p.x/92),FloorToInt(p.z/92));
            if(!sectors.TryGetValue(cell,out var list)) sectors.Add(cell,list=new List<int>());
            list.Add(i);
        }
        // Thin sleeves add at most 9 mm over a pipe, within the runner's
        // skin. Keep its continuous surface for sliding past the joints.
        var railVertices=new List<V>();
        var railTriangles=new List<int>();
        void Pipe(V a,V b,float radius,float end,int sides,int tint,bool capped=true)
        {
            int first=points.Count,index=faces.Count,offset=railVertices.Count-first;
            Tube(a,b,radius,end,sides,tint,capped);
            for(int i=first;i<points.Count;i++) railVertices.Add(points[i]);
            for(int i=index;i<faces.Count;i+=3)
            {
                int x=faces[i],y=faces[i+1],z=faces[i+2];
                if(V.Dot(V.Cross(points[y]-points[x],points[z]-points[x]),normals[x])<0) (y,z)=(z,y);
                railTriangles.Add(x+offset);
                railTriangles.Add(y+offset);
                railTriangles.Add(z+offset);
            }
        }
        foreach(var sector in sectors.Values)
        {
            foreach(int index in sector)
            {
                var (a,b,across,r,knee,foot,lo,hi)=basic.rails[index];
                V dir=(b-a).normalized, l=a-V.up*.057f, end=b-V.up*.057f;
                float radius=Max(.088f,r+.012f);
                Pipe(l,end,radius,radius,14,0xfffef5,false);
                Tube(l-dir*.021f,l+dir*.056f,radius+.008f,radius+.008f,14,0xdfe6df);
                Tube(l+dir*.056f,l+dir*.066f,radius+.004f,radius+.004f,14,0x70817b,false);
                void Stay(float offset)
                {
                    V p=foot+across*offset;
                    Pipe(p,knee,.094f,.088f,10,0x1e7056,false);
                    Pipe(p,V.Lerp(p,knee,.2f),.107f,.099f,10,0x184d40);
                    Tube(V.Lerp(p,knee,.19f),V.Lerp(p,knee,.224f),.101f,.101f,10,0x819b90,false);
                }
                if(hi<lo) { stretches++; continue; }
                if(hi-lo>.35f){Stay(lo+.047f); Stay(hi-.047f);}
                else Stay((lo+hi)*.5f);
                Pipe(knee,(l+end)*.5f,.09f,.088f,12,0x1c7153);
                Tube((l+end)*.5f-dir*.116f,(l+end)*.5f+dir*.116f,radius+.009f,radius+.009f,14,0xf3f4ea);
                Pipe(knee-dir*.099f,knee+dir*.099f,.091f,.091f,12,0x19694e);
                for(int s=-1;s<=1;s+=2)
                    Tube(knee+dir*s*.099f,knee+dir*s*.124f,.036f,.036f,6,0xc5c8bb);
                stretches++;
            }
            RememberRailSector(railVertices,railTriangles);
            railVertices.Clear();
            railTriangles.Clear();
            Flush(root,"Rail sector",railPaint);
        }
    }

    // Keep the original crown volumes for far views. The outer leaves are
    // batched by position so only the nearest sections need to be rendered.
    void Canopy(GameObject root,SapporoDetail basic)
    {
        var paint=Paint(5,0xffffff);
        var cells=new Dictionary<Vector2Int,List<(V p,V size,int color,V face)>>();
        void Cluster(V p,V size,int color,V face=default)
        {
            var cell=new Vector2Int(FloorToInt(p.x/48),FloorToInt(p.z/48));
            if(!cells.TryGetValue(cell,out var list)) cells.Add(cell,list=new List<(V,V,int,V)>());
            list.Add((p,size,color,face));
        }
        foreach(var c in basic.clusters) Cluster(c.center,c.extent,c.shade);
        trees=basic.clusters.Count/90;
        foreach(var (a,b,w) in basic.hedges)
        {
            int count=CeilToInt(V.Distance(a,b)*2);
            V side=w.normalized;
            for(int i=0;i<count;i++)
            {
                V p=V.Lerp(a,b,(i+.5f)/count);
                for(int s=-1;s<=1;s+=2)
                {
                    // Follow the rounded shoulder on each side of the clipped hedge.
                    V edge=p+(w*.5f-side*.16f)*s;
                    Cluster(edge-V.up*.11f,new V(.37f,.305f,.37f),0x699644,side*s+V.up);
                    Cluster(edge-V.up*.49f,V.one*.37f,0x487738,side*s);
                }
            }
        }
        foreach(var tip in basic.bushes)
        {
            float r=Clamp(.62f*tip.y,.78f,1.26f);
            for(int k=0;k<30;k++)
            {
                float y=Rand(-.68f,1);
                V face=Radial(2.4f*k)*Sqrt(1-y*y)+V.up*y;
                Cluster(tip+V.Scale(face,new V(r,.48f*tip.y,r))-V.up*(tip.y*.48f),V.one*.19f,0x638d40,face);
            }
        }
        foreach(var group in cells.Values)
        {
            foreach(var (p,size,tint,face) in group)
            {
                float phase=p.x*5.35f+p.z*1.78f;
                float len=Clamp(.4f*size.x,.103f,.24f);
                // Use the same leaf budget on the exposed faces. Adjacent leaves
                // tilt away from each other rather than repeating radial spikes.
                for(int i=0;i<8;i++)
                {
                    V n=(Radial(phase+i*2.4f)+V.up*Rand(-.91f,1.3f)+face*1.21f).normalized;
                    V start=p+V.Scale(size,n)*.96f;
                    V lateral=V.Cross(n,V.up)*((i&1)==0?.44f:-.44f);
                    V along=n+lateral+V.up*Rand(-.81f,.32f);
                    Leaf(start,along*len,(n+V.up*.86f).normalized,
                        0x263d20,tint,Rand(.83f,1.34f),.285f);
                }
            }
            var r=Flush(root,"Leaf detail",paint);
            var lod=r.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.014f,new Renderer[]{r})});
            lod.localReferencePoint=r.GetComponent<MeshFilter>().sharedMesh.bounds.center;
            lod.size=1;
        }
    }

    readonly List<MeshFilter> casters=new List<MeshFilter>();
    Material casterMaterial,field,railPaint;
    RenderTexture grade,nearDepth;
    Bounds groundBounds;
    MeshFilter surveyedGround;
    Vector3 prevEye=V.positiveInfinity;

    void CacheShadows()
    {
        foreach(var f in transform.parent.parent.GetComponentsInChildren<MeshFilter>())
        {
            if(!f.sharedMesh || f.name=="Terrace tables" || f.name=="Park • comparison shelter" ||
               f.name=="Contact shadows" || f.name=="Leaf detail" || f.name=="Skyline" || f.name=="Western aerial blocks" ||
               f.name=="Plaza pavers" || f.name=="Trackside still") continue;
            if(f.transform.IsChildOf(transform.parent) || f.sharedMesh.name=="base01" ||
               f.sharedMesh.name=="base02" || f.sharedMesh.name=="base03" || f.sharedMesh.name=="base04")
                casters.Add(f);
        }
        casterMaterial=Paint(0,0);
        casterMaterial.SetTexture("_Shade",null);
        Cast(depth,plot,span);
        nearDepth=new RenderTexture(2048,2048,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear)
            {name="Sapporo • near shadows",wrapMode=TextureWrapMode.Clamp};
        owned.Add(nearDepth);
        nearDepth.Create();
    }
    void Cast(RenderTexture target,Vector4 center,float width)
    {
        casterMaterial.SetVector("_Center",center);
        casterMaterial.SetFloat("_Span",width);
        var area=new Bounds(new V(center.x,0,center.y),new V(width+42,110,width+42));
        using(var cmd=new CommandBuffer {name="Sapporo sun projection"})
        {
            cmd.SetRenderTarget(target);
            cmd.ClearRenderTarget(false,true,new Color(-4,0,0,0));
            foreach(var f in casters)
            {
                if(!f || !f.gameObject.activeInHierarchy || !f.TryGetComponent<Renderer>(out var r) || !area.Intersects(r.bounds)) continue;
                for(int i=0;i<f.sharedMesh.subMeshCount;i++)
                    cmd.DrawMesh(f.sharedMesh,f.transform.localToWorldMatrix,casterMaterial,i,1);
            }
            Graphics.ExecuteCommandBuffer(cmd);
        }
    }

    internal void SetAerial(bool visible)
    {
        if(aerial && aerial.enabled!=visible) aerial.enabled=visible;
    }

    void LateUpdate()
    {
        var cam=Camera.main;
        if(!cam || !field) return;
        var eye=cam.transform.position;
        UpdateGrassVisibility(eye.y);

        if(eye.y>65 || (prevEye-eye).sqrMagnitude<16*16) return;
        prevEye=eye;
        var center=new Vector4(Round(eye.x),Round(eye.z),0,0);
        Cast(nearDepth,center,96);
        field.SetVector("_Eye",center);
    }

    void TrackSurface()
    {
        var material=Resources.Load<Shader>(Folder+"Ground");
        if(!material || !material.isSupported) throw new System.InvalidOperationException("Sapporo ground unavailable");
        field=new Material(material);
        owned.Add(field);
        field.SetTexture("_Albedo",Resources.Load<Texture2D>(Folder+"grass_ground_diff_1k"));
        field.SetTexture("_Bump",Resources.Load<Texture2D>(Folder+"grass_ground_nor_gl_1k"));
        field.SetTexture("_Soil",Resources.Load<Texture2D>(Folder+"raked_dirt_diff_1k"));
        field.SetTexture("_SoilBump",Resources.Load<Texture2D>(Folder+"raked_dirt_nor_gl_1k"));
        field.SetTexture("_Near",nearDepth);
        field.SetTexture("_Shade",depth);
        field.SetFloat("_Sun",sun);
        field.SetVector("_Eye",new Vector4(-5000,-5000,0,0));
        var ground=new GameObject("Racecourse surfaces");
        ground.transform.SetParent(transform,false);
        // Capture the actual grade, including the two chutes. Grass first,
        // then overlay the atlas paths so the height field excludes them.
        var layers=new List<(V a,V b,V c,int type,V verge)>();
        foreach(var f in transform.parent.parent.GetComponentsInChildren<MeshFilter>())
        {
            string id=f.name;
            if(id!="base_lm00" && id!="base_lm01" && id!="turf_lm00" && id!="turf_lm01"
                && id!="dirt_lm00" && id!="dirt_lm01") continue;
            var mesh=f.sharedMesh;
            if(!mesh || !mesh.isReadable) continue;
            courseMeshes++;
            var v=mesh.vertices;
            var uv=mesh.uv;
            var tri=mesh.triangles;
            var local=transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
            for(int i=0;i<v.Length;i++) v[i]=local.MultiplyPoint3x4(v[i]);
            for(int j=0;j<tri.Length;j+=3)
            {
                int a=tri[j],b=tri[j+1],c=tri[j+2];
                int type=id.StartsWith("turf")?1:id.StartsWith("dirt")?2:0;
                V verge=V.zero;
                if(type==0)
                {
                    if(uv.Length!=v.Length || Abs(V.Cross(v[b]-v[a],v[c]-v[a]).normalized.y)<.96f) continue;
                    var tile=(uv[a]+uv[b]+uv[c])/3;
                    int band=FloorToInt(tile.x*16);
                    type=band==12 && tile.y>.938f ? 3 :
                        band==9 && tile.y>.938f ? 4 :
                        band==8 && tile.y>.913f ? 5 : 6;
                    // Between the rails the grass shares a narrow atlas strip with bare soil.
                    if(band>=14 && tile.y>.938f)
                    {
                        float Margin(int j0)=>Clamp01((.99926f-uv[j0].y)/.0292f);
                        verge=new V(Margin(a),Margin(b),Margin(c));
                    }
                    if(band==13 && tile.y>.938f) type=7; // Keep the finish apron lettering.
                }
                layers.Add((v[a],v[b],v[c],type,verge));
            }
        }
        layers.Sort((l,r)=>l.type.CompareTo(r.type));
        foreach(var (a,b,c,kind,verge) in layers)
        {
            int j=points.Count;
            Push(a,V.up,RGB(0xffffff),kind,verge.x);
            Push(b,V.up,RGB(0xffffff),kind,verge.y);
            Push(c,V.up,RGB(0xffffff),kind,verge.z);
            Tri(j,j+1,j+2);
        }
        var surface=Flush(ground,"Surveyed surfaces",field);
        surveyedGround=surface.GetComponent<MeshFilter>();
        groundBounds=surface.bounds;
        grade=new RenderTexture(4096,2304,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear)
            {name="Turf elevations",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
        owned.Add(grade);
        grade.Create();
        using(var cmd=new CommandBuffer {name="Turf elevations"})
        {
            cmd.SetRenderTarget(grade);
            cmd.ClearRenderTarget(false,true,Color.clear);
            cmd.DrawMesh(surveyedGround.sharedMesh,Matrix4x4.identity,field,0,1);
            Graphics.ExecuteCommandBuffer(cmd);
        }
        field.SetTexture("_Grade",grade);
        // Toroidal distribution. Move only the out-of-view outermost strip
        // as the camera travels. Every visible clump stays at its world point.
        // Jitter within cells to avoid bald patches in the close, shared layer.
        // Bend the longest blade at the knee, keeping the same anchor in every
        // normal so that the full ribbon wraps as a unit in both grass passes.
        const int columns=200,rows=230;
        for(int i=0;i<columns*rows;i++)
        {
            V p=new V((i%columns+Rand(0,1))*32/columns,0,(i/columns+Rand(0,1))*32/rows);
            float h=Rand(.05f,.102f);
            float phase=Rand(0,2*PI);
            Color32 tip=RGB(phase<1.25f?0x9bb74c:0x779b46,Rand(.72f,1.13f));
            int count=h<.06f?2:3;
            for(int j=0;j<count;j++)
            {
                V n=Radial(phase+j*2.4f+Rand(-.4f,.4f));
                V side=V.Cross(V.up,n)*(j==0?Rand(.0048f,.008f):Rand(.0036f,.0075f));
                V q=p+n*.018f;
                V lean=n*Rand(.014f,.052f);
                V up=V.up*(j==0?h:h*Rand(.70f,.95f));
                int k=points.Count;
                Push(q-side,q,RGB(0x2b461d),8);
                Push(q+side,q,RGB(0x2b461d),8);
                if(j==0)
                {
                    V knee=q+lean*.19f+up*.57f;
                    Push(knee-side*.69f,q,RGB(0x5b7a30),8,.57f);
                    Push(knee+side*.69f,q,RGB(0x68893a),8,.57f);
                    Tri(k,k+1,k+2); Tri(k+2,k+1,k+3);
                    k+=2;
                }
                Push(q+lean+up,q,tip,8,1);
                Tri(k,k+1,k+2);
            }
        }
        var blades=Flush(ground,"Near turf",field);
        var meshGrass=blades.GetComponent<MeshFilter>().sharedMesh;
        meshGrass.bounds=new Bounds(new V(-60,0,-32),new V(1024,3,576));
        blades.allowOcclusionWhenDynamic=false;
        lateGrass=blades;
    }
    MeshRenderer lateGrass,shortGrass;
    static readonly Vector2[] turfHeights={
        new Vector2(7,0), new Vector2(14,4), new Vector2(21,8), new Vector2(28,14)
    };
    int grassLevel=-1;
    void SetGrassQuality(float height,int level)
    {
        if(grassLevel!=level && field)
        {
            grassLevel=level;
            var range=turfHeights[level];
            field.SetVector("_BladeLimits",new Vector4(range.x,range.y,0,0));
        }
        UpdateGrassVisibility(height);
    }

    // Each of the two rings uses the same large mesh. Skip its vertex pass
    // entirely once its blades have faded into the continuous lawn.
    void UpdateGrassVisibility(float height)
    {
        var limits=turfHeights[grassLevel<0?3:grassLevel];
        if(lateGrass) lateGrass.enabled=height<limits.x;
        if(shortGrass) shortGrass.enabled=limits.y>0 && height<limits.y;
    }
}
