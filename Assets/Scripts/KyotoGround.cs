using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

internal sealed partial class HanshinDetail {
    internal readonly Dictionary<string,(int count,int[] indices)> YodoRails =
        new Dictionary<string,(int,int[])>();
    readonly List<(Renderer renderer,Material before)> yodoFinishes=new List<(Renderer,Material)>();

    // Keep the atlas in the user's bundle. The old stadium UV2 lightmap no
    // longer matches this district. Current sun masks come from KyotoCover.
    void ResurfaceKyoto(MeshFilter[] filters){
        var shader=Resources.Load<Shader>("KyotoGround");
        if(!shader||!shader.isSupported)throw new InvalidDataException("Kyoto ground shader");
        var mats=new Dictionary<Texture,Material>();
        foreach(var f in filters){
            switch(f.name){
                case "base_lm00": case "base_lm01":
                case "base01": case "base02": case "base03": case "base04": break;
                default: continue;
            }
            var renderer=f.GetComponent<Renderer>();
            var before=renderer.sharedMaterial;
            var atlas=before.mainTexture;
            if(!atlas)throw new InvalidDataException("Missing Kyoto diffuse "+f.name);
            if(!mats.TryGetValue(atlas,out var next)){
                next=Own(new Material(shader){name="Yodo | commons", mainTexture=atlas});
                void Sampler(string property,string asset){
                    var t=Resources.Load<Texture2D>("SapporoStudy/"+asset+"_1k");
                    if(!t)throw new InvalidDataException("Missing ground detail "+asset);
                    next.SetTexture(property,t);
                }
                Sampler("_Grass","grass_ground_diff");Sampler("_Herb","grass_ground_nor_gl");
                Sampler("_Sand","raked_dirt_diff");Sampler("_Rake","raked_dirt_nor_gl");
                Sampler("_Rough","raked_dirt_rough");
                mats.Add(atlas,next);
                Debug.Log("[Kyoto] re-lit commons "+atlas.name+" "+atlas.width+"x"+atlas.height);
            }
            yodoFinishes.Add((renderer,before));
            renderer.sharedMaterial=next;
        }
    }
    void RestoreYodoSurfaces(){
        foreach(var entry in yodoFinishes)if(entry.renderer)entry.renderer.sharedMaterial=entry.before;
        yodoFinishes.Clear();
    }
}
