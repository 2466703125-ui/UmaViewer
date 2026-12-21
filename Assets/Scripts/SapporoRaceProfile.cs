using System;
using System.Collections.Generic;
using UnityEngine;

// Times are converted to km/h offline. Keep the evidence type alongside
// the target so a sectional average is never labelled as a measured peak.
[Serializable]
internal sealed class SapporoRaceProfile
{
    public int id;
    public float kmh;
    public string kind,grade,date;
    public float metres;

    [Serializable]
    sealed class Table { public SapporoRaceProfile[] items; }

    static Dictionary<int,SapporoRaceProfile> profiles;
    static readonly SapporoRaceProfile Default=new SapporoRaceProfile {kmh=66};

    internal static SapporoRaceProfile For(int characterId)
    {
        if(characterId<=0) return Default;
        if(profiles==null)
        {
            profiles=new Dictionary<int,SapporoRaceProfile>();
            var data=Resources.Load<TextAsset>("SapporoRaceProfiles");
            var rows=data?JsonUtility.FromJson<Table>(data.text)?.items:null;
            if(rows!=null)
                foreach(var row in rows)
                    if(row!=null && row.id>0 && row.kmh>35 && row.kmh<=80 && !string.IsNullOrEmpty(row.kind))
                        profiles.Add(row.id,row);
            if(profiles.Count==0) Debug.LogWarning("[Walk] No race profiles. Using default gears.");
        }
        return profiles.TryGetValue(characterId,out var profile)?profile:Default;
    }

    static readonly float[] BaseKmh={0,45,52,59,66};
    internal float GearKmh(int gear)=>kmh*(BaseKmh[gear]/BaseKmh[4]);
    internal float Run=>GearKmh(1)/3.6f;
    internal float Sprint=>kmh/3.6f;

    internal string Basis(bool zh)
    {
        switch(kind)
        {
            case "peak": return zh?"实测峰值":"Tracked peak";
            case "leader": return zh?$"领放 {metres} 米推算":$"Lead {metres} m est.";
            case "split": return zh?$"个人 {metres} 米均速":$"{metres} m split avg";
            case "last": return zh?$"末 {metres} 米均速":$"Last {metres} m avg";
            case "first": return zh?$"前 {metres} 米推算":$"First {metres} m est.";
            case "race": return zh?"全程均速":"Race average";
            default: return zh?"通用速度":"Default speed";
        }
    }

    internal string GradeLabel(bool zh)
    {
        if(!zh) return grade;
        switch(grade)
        {
            case "Pre-G": return "分级前";
            case "Local": return "地方赛";
            case "Class1": return "1 胜级";
            case "Class2": return "2 胜级";
            case "Class3": return "3 胜级";
            default: return grade;
        }
    }
}
