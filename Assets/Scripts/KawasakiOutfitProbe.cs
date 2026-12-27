using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine;
using V = UnityEngine.Vector3;

public sealed partial class CourseScene
{
    // Use the regular local model builder. A silent fallback to the first
    // available runner would invalidate the height and outfit comparison.
    IEnumerator KawasakiLoadRunner(string appearance)
    {
        var pieces=appearance.Split('/');
        if(pieces.Length!=2 || !int.TryParse(pieces[0],out int id) || pieces[1].Length==0 ||
           pieces[1].Any(c=>c!='_' && (c<'0' || c>'9')))
            throw new InvalidDataException("Expected -kawasaki-runner id/costume");
        var entry=UmaViewerMain.Instance.Characters.First(c=>c.Id==id&&!c.IsMob);
        var builder=UmaViewerBuilder.Instance;
        if(walking)StopWalk();
        builder.UnloadUma();
        yield return builder.LoadUma(entry,pieces[1],false);
    }

    void KawasakiVerifyRunner(string dir,string appearance)
    {
        var m=walker.Model;
        if(!m.Body || !m.Head || m.name!="Chara_"+appearance.Replace('/','_') ||
           m.CharaEntry.Id+"/"+m.VarCostumeIdLong!=appearance)
            throw new InvalidDataException("Unexpected runner for "+appearance);
        int cm=Convert.ToInt32(m.CharaData["scale"]);
        File.WriteAllText(Path.Combine(dir,"runner.csv"),"model,cm,scale,radius,body,head\n"+
            FormattableString.Invariant($"{m.name},{cm},{m.BodyScale:F5},{surface.TokyoRadius:F4},{m.Body.name},{m.Head.name}\n"));
    }

    // Sample consecutive 60 Hz simulation steps with the normal follow
    // camera. Keep one complete Player frame between rendered observations.
    static bool KawasakiBurstFrame(string run,int leg,int tick,out string label)
    {
        label=null;
        int first;
        string key;
        switch(run)
        {
            case "stand1-4f-back" when leg==10 && tick==83: label="down-wing"; return true;
            case "underpass-out" when leg==2 && tick==98: label="down-passage"; return true;
            case "stand2-4f-back" when leg==6 && tick==103: label="down-stand"; return true;
            case "stand1-terrace-back" when leg==1 && tick==0: label="turn"; return true;
            case "rear-2-2-descent-out" when leg==1: key="rear"; first=38; break;
            case "stand2-terrace-out" when leg==4: key="stairs"; first=40; break;
            case "underpass-out" when leg==6: key="tunnel"; first=160; break;
            case "underpass-out" when leg==7: key="ramp"; first=116; break;
            case "ramp-lawn-out" when leg==1: key="lawn"; first=34; break;
            case "park-apron-out" when leg==2: key="apron"; first=8; break;
            default: return false;
        }
        if(tick<first || tick>=first+11)return false;
        label=key+"-"+(tick-first).ToString("00");
        return true;
    }

    // Opt-in sampled diagnostics. Never add clothing colliders or alter the pose.
    sealed class KawasakiOutfitProbe : IDisposable
    {
        enum Part { Body, Hair, Head, Tail, Shoe }
        struct Skin
        {
            public SkinnedMeshRenderer renderer;
            public Mesh snapshot;
            public Part part;
            public string label;
        }

        // Two height bands, eight radial directions plus the top and bottom.
        // Keep the outermost actual vertex in each sector, not a bounding box.
        const int Slots=18;
        readonly CourseScene scene;
        readonly List<Skin> skins=new List<Skin>();
        readonly List<V> vertices=new List<V>();
        readonly V[] points=new V[Slots*5];
        readonly float[] scores=new float[Slots*5];
        readonly string[] labels=new string[Slots*5];
        readonly int[] meshes=new int[5], samples=new int[5];
        readonly StreamWriter log;
        int sequence;

        public KawasakiOutfitProbe(CourseScene owner,string dir)
        {
            scene=owner;
            foreach(var r in owner.walker.Model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if(!r.sharedMesh || r.sharedMesh.vertexCount==0) continue;
                // UmaContainerCharacter reparents these meshes at assembly time.
                string name=r.name.ToLowerInvariant();
                if(name.Contains("billboard")) continue;
                var part=name.Contains("tail")?Part.Tail:
                         name.Contains("hair")?Part.Hair:
                         name.Contains("face")||name.Contains("head")||name.Contains("_ear")||
                         name.Contains("eye")||name.Contains("mayu")||name.Contains("mouth")?Part.Head:Part.Body;
                skins.Add(new Skin{renderer=r,snapshot=new Mesh(),part=part,label=r.name});
            }
            if(skins.Count==0) throw new InvalidDataException("Missing skinned runner");
            log=new StreamWriter(Path.Combine(dir,"outfit.csv"));
            log.WriteLine("run,frame,part,meshes,vertices,points,hit,depth,renderer,x,y,z,hitX,hitY,hitZ,collider");
        }

        void Keep(int slot,float score,V point,string label)
        {
            if(score<=scores[slot]) return;
            scores[slot]=score;
            points[slot]=point;
            labels[slot]=label;
        }

        public int Sample(string name,int count)
        {
            V feet=scene.feet;
            float scale=scene.walker.Model.BodyScale;
            Array.Clear(meshes,0,meshes.Length);
            Array.Clear(samples,0,samples.Length);
            for(int i=0;i<scores.Length;i++)scores[i]=float.NegativeInfinity;
            foreach(var skin in skins)
            {
                var r=skin.renderer;
                if(!r || !r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff)continue;
                meshes[(int)skin.part]++;
                if(skin.part==Part.Body)meshes[(int)Part.Shoe]++;
                r.BakeMesh(skin.snapshot,false);
                skin.snapshot.GetVertices(vertices);
                var world=r.transform.localToWorldMatrix;
                // Rotate the subset across samples on high-density meshes.
                int stride=Math.Max(1,(vertices.Count+2047)/2048);
                for(int j=sequence%stride;j<vertices.Count;j+=stride)
                {
                    V p=world.MultiplyPoint3x4(vertices[j]),d=p-feet;
                    int part=(int)(skin.part==Part.Body&&d.y<.22f*scale?Part.Shoe:skin.part);
                    int start=part*Slots;
                    samples[part]++;
                    int sector=(d.x<0?1:0)+(d.z<0?2:0)+(Mathf.Abs(d.x)<Mathf.Abs(d.z)?4:0);
                    int band=d.y<scale?0:8;
                    Keep(start+band+sector,d.x*d.x+d.z*d.z,p,skin.label);
                    Keep(start+16,d.y,p,skin.label);
                    Keep(start+17,-d.y,p,skin.label);
                }
            }
            sequence++;
            int flags=0,total=0;
            for(int part=0;part<meshes.Length;part++)
            {
                if(meshes[part]==0)continue;
                int tested=0,hit=0;
                V tip=default;
                RaycastHit contact=default;
                float depth=0;
                string label="";
                for(int i=part*Slots;i<(part+1)*Slots;i++)
                {
                    if(float.IsNegativeInfinity(scores[i]))continue;
                    tested++;
                    if(!scene.surface.KawasakiOutfitContact(feet,points[i],scale,part==(int)Part.Shoe,out var h,out var distance))continue;
                    if(hit!=0)continue;
                    hit=1;
                    tip=points[i];
                    label=labels[i];
                    contact=h;
                    depth=distance;
                }
                total+=tested;
                flags+=hit;
                string obstacle=hit==1?contact.collider.name:"";
                V q=contact.point;
                log.WriteLine(FormattableString.Invariant($"{name},{count},{(Part)part},{meshes[part]},{samples[part]},{tested},{hit},{depth:F5},\"{label.Replace("\"","\"\"")}\",{tip.x:F5},{tip.y:F5},{tip.z:F5},{q.x:F5},{q.y:F5},{q.z:F5},\"{obstacle.Replace("\"","\"\"")}\""));
            }
            if(total==0)throw new InvalidDataException("No visible skinned outline samples");
            return flags;
        }

        public void Dispose()
        {
            foreach(var s in skins)UnityEngine.Object.Destroy(s.snapshot);
            log.Dispose();
        }
    }
}

internal sealed partial class SapporoWalkSurface
{
    // A segment crossing is a review candidate. Depth is the signed excess
    // past the first face, not an estimate of rigid-body penetration.
    internal bool KawasakiOutfitContact(V feet,V p,float scale,bool shoe,out RaycastHit hit,out float depth)
    {
        const float tolerance=.015f;
        depth=0;
        hit=default;
        // Probe at this vertex's XZ, not the character centre. A short cast
        // cannot confuse another storey with the current stair tread.
        if(p.y<feet.y+.52f && world.Raycast(p+V.up*.55f,V.down,out hit,.55f,Floors|Platforms,QueryTriggerInteraction.Ignore))
        {
            depth=hit.point.y-p.y;
            // Normal contact with the support plane is expected. Check a
            // shoe against the higher step, independently of its ankle pose.
            if(hit.normal.y>.65f && depth>tolerance && (!shoe || hit.point.y>feet.y+.01f))return true;
        }
        V origin=feet+V.up*Mathf.Clamp(p.y-feet.y,.25f*scale,1.45f*scale);
        V delta=p-origin;
        float length=delta.magnitude;
        if(length<=tolerance || !world.Raycast(origin,delta/length,out hit,length,Walls,QueryTriggerInteraction.Ignore))return false;
        depth=V.Dot(hit.point-p,hit.normal);
        return depth>tolerance;
    }
}
