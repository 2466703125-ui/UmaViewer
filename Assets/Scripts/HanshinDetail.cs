using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// All attachment points come from the actual Hanshin prefab at the current weather.
// No Japanese/TW game bundles, track splines, lights or original meshes are modified.
internal sealed partial class HanshinDetail : MonoBehaviour {
 readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
 readonly List<V> verts=new List<V>(); readonly List<Color32> colors=new List<Color32>(); readonly List<int> index=new List<int>();
 readonly List<Renderer> billboards=new List<Renderer>(); readonly List<Renderer> groups=new List<Renderer>();
 readonly List<(Renderer mesh,List<Renderer> sources)> treeCells=new List<(Renderer,List<Renderer>)>();
 internal HanshinArchitecture Architecture {get;private set;}
 internal HanshinNature Nature {get;private set;}
 Material metal; public int Spans,Tiers,Flags,Trees,Ground,Boards,Tris; public V RailFocus,StandFocus,BoardFocus,TreeFocus; public int Weather; public float DetailDistance=260; public readonly List<(V a,V b)> WalkRailTops=new List<(V,V)>();
 const int Ivory=0xf3f2df,Slate=0x3b5157,Steel=0xaabbb7,Green=0x26684f;
 T Own<T>(T item) where T:UnityEngine.Object {owned.Add(item);return item;}
 public static HanshinDetail Make(Transform course,int w,Color haze,string venueId){
 var go=new GameObject(venueId=="10007"?"中京10007 · 豊明":venueId=="10006"?"东京10006 · 府中":"阪神10009 · 大阪杯建筑与地表");go.transform.SetParent(course,false);
 var obj=go.AddComponent<HanshinDetail>();try{if(venueId=="10007")obj.BuildChukyo(course);else if(venueId=="10006")obj.BuildTokyo(course);else obj.Build(course,w,haze);return obj;}catch{go.SetActive(false);Destroy(go);throw;}
 }
 static Color32 Tint(int rgb,float k){return new Color32((byte)Mathf.Clamp((rgb>>16)*k,0,255),(byte)Mathf.Clamp((rgb>>8&255)*k,0,255),(byte)Mathf.Clamp((rgb&255)*k,0,255),255);}
 void Tube(V a,V b,float rad,int rgb,int sides=7){var d=(b-a).normalized;if(d.sqrMagnitude<.5f)return;
 V x=V.Cross(d,Mathf.Abs(d.y)>.95f?V.forward:V.up).normalized,y=V.Cross(x,d);int o=verts.Count;
 for(int i=0;i<sides;i++){float ang=2*Mathf.PI*i/sides;V n=Mathf.Cos(ang)*x+Mathf.Sin(ang)*y;var c=Tint(rgb,.82f+.13f*n.x+.23f*n.y-.08f*n.z);
 verts.Add(a+n*rad);verts.Add(b+n*rad);colors.Add(c);colors.Add(c);int j=o+i*2,k=o+2*((i+1)%sides);index.AddRange(new[]{j,k,k+1,j,k+1,j+1});}}
 void Quad(V a,V b,V c,V d,int rgb,float k=1){int n=verts.Count;verts.AddRange(new[]{a,b,c,d});var col=Tint(rgb,k);colors.AddRange(new[]{col,col,col,col});index.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
 MeshRenderer Flush(string label){if(index.Count==0)return null;var m=Own(new Mesh{name=label,indexFormat=verts.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16});
 m.SetVertices(verts);m.SetColors(colors);m.SetTriangles(index,0);Tris+=index.Count/3;m.UploadMeshData(true);
 var g=new GameObject(label);g.transform.SetParent(transform,false);g.AddComponent<MeshFilter>().sharedMesh=m;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=metal;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;groups.Add(r);verts.Clear();colors.Clear();index.Clear();return r;}
 void Build(Transform venue,int w,Color haze){
 Weather=w;var shade=Resources.Load<Shader>("SapporoDetail");var gs=Resources.Load<Shader>("HanshinGround");if(!shade||!gs||!gs.isSupported)throw new InvalidOperationException("Hanshin shaders missing");
 metal=Own(new Material(shade));metal.SetColor("_Haze",haze);metal.SetColor("_Weather",new[]{Color.white,new Color(.82f,.88f,.95f),new Color(.70f,.78f,.87f),new Color(.86f,.92f,1)}[w]);
 Material Surface(string prefix,bool soil){var m=Own(new Material(gs));m.SetFloat("_Soil",soil?1:0);m.SetFloat("_Wet",w);
 var map=Resources.Load<Texture2D>("SapporoStudy/"+prefix+"_diff_1k");var bump=Resources.Load<Texture2D>("SapporoStudy/"+prefix+"_nor_gl_1k");if(!map||!bump)throw new InvalidOperationException("Missing Hanshin surface textures");
 m.SetTexture("_Map",map);m.SetTexture("_Normal",bump);return m;}
 var grass=Surface("grass_ground",false);var dirt=Surface("raked_dirt",true);
 var railShader=Resources.Load<Shader>("HanshinRunningRail");
 var rails=railShader&&railShader.isSupported?new HanshinRailwork():null;
 if(rails==null)Debug.LogWarning("[HanshinRail] shader unavailable, using legacy rail cover");
 var surfaces=venue.GetComponentsInChildren<MeshFilter>();OpenHanshinLinks(surfaces);var cells=new Dictionary<Vector2Int,List<(V p,float h,float width,Renderer r)>>();
 foreach(var f in surfaces){var mesh=f.sharedMesh;if(!mesh)continue;var mat=transform.worldToLocalMatrix*f.transform.localToWorldMatrix;string n=f.name;
 if(n=="dirt_lm00"||n=="dirt_lm01"||n=="turf_lm00"||n=="turf_lm01"){
 var child=new GameObject("Surface · "+n);child.transform.SetParent(f.transform,false);child.AddComponent<MeshFilter>().sharedMesh=mesh;
 var r=child.AddComponent<MeshRenderer>();r.sharedMaterial=n.StartsWith("turf")?grass:dirt;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;groups.Add(r);Ground++;continue;}
 if(n.StartsWith("fence0")&&n.EndsWith("_H")&&mesh.isReadable)Rail(mesh,mat,n,rails);
 if(n=="base04"&&mesh.isReadable)Stand(mesh,mat);
 if(n=="monitor_A"&&mesh.isReadable)ScreenFrame(mesh,mat);
 if(n.TrimStart('_').StartsWith("tree_",StringComparison.OrdinalIgnoreCase)&&!n.Contains("thicket")&&(f.GetComponentInParent<Gallop.CourseBillboardBounds>()||f.GetComponentsInParent<Transform>().Any(q=>q.name.StartsWith("pfb_env_race10009_6000")))){
 var r=f.GetComponent<MeshRenderer>();if(!r||!r.enabled||r.forceRenderingOff)continue;var size=V.Scale(mesh.bounds.size,f.transform.lossyScale);float h=Mathf.Abs(size.y),b=Mathf.Max(Mathf.Abs(size.x),Mathf.Abs(size.z));if(h<3||h>50||b<2||b>30)continue;
 var p=transform.InverseTransformPoint(f.transform.position);var key=new Vector2Int(Mathf.FloorToInt(p.x/72),Mathf.FloorToInt(p.z/72));if(!cells.TryGetValue(key,out var list))cells[key]=list=new List<(V,float,float,Renderer)>();list.Add((p,h,b,r));}}
 if(rails!=null){
 var railMaterial=Own(new Material(railShader));railMaterial.SetColor("_Haze",haze);
 rails.Bake(m=>{
 Own(m);var g=new GameObject(m.name);g.transform.SetParent(transform,false);
 g.AddComponent<MeshFilter>().sharedMesh=m;var r=g.AddComponent<MeshRenderer>();
 r.sharedMaterial=railMaterial;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;groups.Add(r);
 Tris+=(int)m.GetIndexCount(0)/3;});}
 foreach(var s in cells.Values){var sprites=new List<Renderer>();foreach(var tree in s){Tree(tree.p,tree.h,tree.width);sprites.Add(tree.r);billboards.Add(tree.r);Trees++;var view=tree.p+V.up*tree.h*.49f;if(Trees==1||V.Distance(view,BoardFocus)<V.Distance(TreeFocus,BoardFocus))TreeFocus=view;}treeCells.Add((Flush("Outer planting · volumetric crowns"),sprites));}
 foreach(var t in venue.GetComponentsInChildren<Transform>()){if(!t.name.StartsWith("pos_flag"))continue;var top=transform.InverseTransformPoint(t.position);Pennant(top,Flags++);}
 Flush("Infield · wind-folded pennants");Architecture=HanshinArchitecture.Make(this,venue);if(!Environment.GetCommandLineArgs().Contains("-hanshin-seams-baseline"))Nature=HanshinNature.Make(this,venue);UpdateCells();Debug.Log($"[HanshinHD] Weather={w} railSpans={Spans} tierBays={Tiers} volumetricTrees={Trees} surfaceMeshes={Ground} screenFrames={Boards} flagSockets={Flags} triangles={Tris} batches={groups.Count}");}
 void Rail(Mesh m,Matrix4x4 matrix,string label,HanshinRailwork rails){var v=m.vertices;var uv=m.uv;var t=m.triangles;if(uv.Length!=v.Length)return;
 for(int i=0;i<t.Length;i+=3){int a=t[i],b=t[i+1],c=t[i+2];if(uv[a].y<uv[b].y)(a,b)=(b,a);if(uv[a].y<uv[c].y)(a,c)=(c,a);if(uv[b].y<uv[c].y)(b,c)=(c,b);
 float u=uv[a].y;if(Mathf.Abs(u-uv[b].y)>.0009f||Mathf.Abs((u-uv[c].y)-.007f)>.0016f||(Mathf.Abs(u-.187f)>.0012f&&Mathf.Abs(u-.156f)>.0012f))continue;
 V p=matrix.MultiplyPoint3x4(v[a]),q=matrix.MultiplyPoint3x4(v[b]),l=(q-p).normalized,across=V.ProjectOnPlane(matrix.MultiplyPoint3x4(v[c])-p,l);across.y=0;
 float len=V.Distance(p,q),r=across.magnitude*.5f+.009f;if(len<.4f||len>35||r<.025f||r>.15f)continue;
 p+=across*.5f-V.up*(r*.57f);q+=across*.5f-V.up*(r*.57f);if(rails!=null)rails.Add(p,q,r,label);else{Tube(p,q,r,Ivory,10);Tube(p+.06f*l,p+.23f*l,r+.009f,0xd9e2d6,10);Tube(p+.225f*l,p+.239f*l,r+.012f,Green,10);}
 WalkRailTops.Add((p+V.up*r,q+V.up*r));Spans++;if(Spans==1||(Mathf.Abs((p.x+q.x)*.5f-246)<6&&(p.z+q.z)*.5f>68&&(p.z+q.z)*.5f<135))RailFocus=(p+q)*.5f;
 }if(rails==null)Flush("Circuit · "+label);}
 void Stand(Mesh mesh,Matrix4x4 mat){var v=mesh.vertices;var tris=mesh.triangles;var seen=new HashSet<string>();var aim=new V(.95246f,0,-.30465f);
 var outwards=new V(-.30465f,0,-.95246f);float[] heights={8.3f,13.9f,19.4f,24.9f};
 for(int i=0;i<tris.Length;i+=3){V a=mat.MultiplyPoint3x4(v[tris[i]]),b=mat.MultiplyPoint3x4(v[tris[i+1]]),c=mat.MultiplyPoint3x4(v[tris[i+2]]);if(a.y<b.y)(a,b)=(b,a);if(a.y<c.y)(a,c)=(c,a);if(b.y<c.y)(b,c)=(c,b);
 if(!heights.Any(y=>Mathf.Abs(a.y-y)<.09f)||Mathf.Abs(a.y-b.y)>.05f||a.y-c.y<.25f)continue;
 V mid=(a+b)*.5f,dir=(b-a).normalized;float lane=-V.Dot(mid,outwards),len=V.Distance(a,b);if(lane<214||lane>259||len<2||len>30||Mathf.Abs(V.Dot(dir,aim))<.92f)continue;
 string key=$"{Mathf.RoundToInt(mid.x*20)}/{Mathf.RoundToInt(mid.y*20)}/{Mathf.RoundToInt(mid.z*20)}/{Mathf.RoundToInt(len*20)}";if(!seen.Add(key))continue;
 a+=outwards*.055f;b+=outwards*.055f;V up=V.up;Tube(a+up*.93f,b+up*.93f,.065f,Steel);Tube(a+up*.49f,b+up*.49f,.034f,Slate);Tube(a-up*.16f,b-up*.16f,.12f,0xb6cbba,8);
 int count=Mathf.CeilToInt(len/1.9f);for(int k=0;k<=count;k++){V p=V.Lerp(a,b,(k+.045f)/(count+.09f));Tube(p-up*.14f,p+up*.93f,.042f,Slate,6);Tube(p-up*.035f,p+up*.11f,.081f,Steel,6);}Tiers++;if(StandFocus==V.zero||V.Distance(mid,new V(247,18,165))<V.Distance(StandFocus,new V(247,18,165)))StandFocus=mid;}
 Flush("Hanshin · four grandstand galleries");}
 void ScreenFrame(Mesh m,Matrix4x4 mat){var pts=m.vertices.Select(v=>mat.MultiplyPoint3x4(v)).Distinct().ToArray();if(pts.Length!=4)return;var p=pts.OrderBy(v=>v.y).ToArray();var lt=p[2].x<p[3].x?p[2]:p[3];var rt=p[2].x<p[3].x?p[3]:p[2];var lb=p[0].x<p[1].x?p[0]:p[1];var rb=p[0].x<p[1].x?p[1]:p[0];var normal=V.Cross(rt-lt,V.up).normalized;if(normal.z<0)normal=-normal;
 lt+=normal*.09f;rt+=normal*.09f;lb+=normal*.09f;rb+=normal*.09f;
 Tube(lt,rt,.17f,Slate,8);Tube(lb,rb,.17f,Slate,8);Tube(lt,lb,.17f,Slate,8);Tube(rt,rb,.17f,Slate,8);Tube(lb-V.up*.34f,rb-V.up*.34f,.11f,Steel,8);
 for(int j=0;j<18;j++){V a=V.Lerp(lb,rb,j/18f),b=V.Lerp(lb,rb,(j+1)/18f);Tube(a-V.up*.34f,b,.042f,Slate,6);}
 BoardFocus=(lt+rt+rb+lb)/4f;Boards++;Flush("Paddock display · surround and underframe");}
 void Pennant(V p,int i){float length=i==0?2.9f:1.8f,height=i==0?1.35f:.90f;
 Tube(p-V.up*.18f,p+V.up*.11f,.052f,Steel,7);int[] pal={0x2a584b,0xb3394f,0xd9b66c};for(int j=0;j<9;j++){
 V P(float t,float h){return p+new V(t*length,-h*height-t*.14f+Mathf.Sin(t*5+i)*.065f*t,Mathf.Sin(t*6.6f+i*.35f)*.24f*t);}
 float u=j/9f,s=(j+1)/9f;Quad(P(u,0),P(s,0),P(s,.74f),P(u,.74f),pal[i%3],.94f+.12f*Mathf.Cos(u*5));Quad(P(u,.74f),P(s,.74f),P(s,1),P(u,1),Ivory,.95f);}}
 internal readonly List<(V point,float height)> NativeStems=new List<(V,float)>();
 void Tree(V p,float h,float width){NativeStems.Add((p,h));float r=Mathf.Min(width*.46f,h*.49f);int seed=Mathf.RoundToInt(p.x*17+p.z*23);var rnd=new System.Random(seed);float phase=(float)rnd.NextDouble()*6.28f;
 float u=.95246f*p.x-.30465f*p.z,north=.30465f*p.x+.95246f*p.z;
 Tube(p,p+V.up*h*.62f,h*.022f,0x695444,u> -163&&u<350&&north> -160&&north<105?12:7);for(int j=0;j<8;j++){float a=phase+j*2.39996f;V off=new V(Mathf.Cos(a),0,Mathf.Sin(a));float step=(j+.5f)/8f;V ctr=p+V.up*h*(.42f+.45f*step)+off*r*(.50f-.31f*step);Tube(p+V.up*h*(.24f+.39f*step),ctr,h*.015f,0x775e4b,5);
 float cr=r*(.55f-.12f*step);int n=11;for(int ring=0;ring<6;ring++)for(int k=0;k<n;k++){
 V Point(int layer,int side){float lat=(layer/6f-.5f)*Mathf.PI,lon=phase+side*2*Mathf.PI/n+(layer%2)*.22f;return ctr+new V(cr*Mathf.Cos(lat)*Mathf.Cos(lon),h*.16f*Mathf.Sin(lat),cr*.88f*Mathf.Cos(lat)*Mathf.Sin(lon));}
 var face=colors.Count;Quad(Point(ring,k),Point(ring,k+1),Point(ring+1,k+1),Point(ring+1,k),j%3==0?0x678550:0x52734a,.74f+ring*.052f+.07f*Mathf.Cos(k+phase));
 for(int ci=face;ci<colors.Count;ci++){var col=colors[ci];col.a=246;colors[ci]=col;}}}}
 public void SetVisible(bool on){gameObject.SetActive(on);foreach(var r in groups)if(r)r.enabled=on;if(on)UpdateCells();else RestoreSprites();}
 void RestoreSprites(){foreach(var b in billboards)if(b)b.enabled=true;}
 void OnDisable(){
    if(Kawasaki)RestoreKawasaki();
    if(Kyoto)RestoreKyoto();
    if(Chukyo)RestoreChukyo();
    if(Tokyo||Chukyo||fuchuBase.Count!=0)RestoreTokyo();
    RestoreSprites();
    foreach(var r in groups)if(r)r.enabled=false;
 }
 void OnDestroy(){RestoreSprites();foreach(var r in groups)if(r&&!r.transform.IsChildOf(transform))Destroy(r.gameObject);foreach(var o in owned)if(o)Destroy(o);}
 float tick;void LateUpdate(){if(Time.unscaledTime>tick){UpdateCells();tick=Time.unscaledTime+.25f;}}
 void UpdateCells(){var cam=Camera.main;if(!cam)return;foreach(var c in treeCells){if(!c.mesh)continue;bool near=c.mesh.bounds.SqrDistance(cam.transform.position)<DetailDistance*DetailDistance;c.mesh.enabled=near;foreach(var r in c.sources)if(r)r.enabled=!near;}}
}
