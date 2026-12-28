using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Opt-in Player test. Drive the same panel and motion code used in interactive play.
public sealed partial class CourseScene
{
    IEnumerator IntegratedCourseChecks()
    {
        testing=true;
        Application.runInBackground=true;
        Debug.unityLogger.logEnabled=true;
        int faults=0;
        void Check(bool ok,string message)
        {
            if(!ok)faults++;
            Debug.Log("[Venues2K] "+(ok?"OK ":"FAIL ")+selected+" "+message);
        }

        var stack=new Stack<IEnumerator>();
        stack.Push(IntegratedRoundTrip(Check));
        while(stack.Count!=0)
        {
            object current;
            try
            {
                var next=stack.Peek();
                if(!next.MoveNext()){stack.Pop();continue;}
                current=next.Current;
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                faults++;
                while(stack.Count!=0)(stack.Pop() as IDisposable)?.Dispose();
                break;
            }
            if(current is IEnumerator child)stack.Push(child);
            else yield return current;
        }
        Close();
        yield return null;
        yield return null;
        Check(!course&&!hanshin&&!hanshinClimate&&!walking&&walker==null&&surface==null&&
            FindObjectsOfType<HanshinDetail>(true).Length==0&&FindObjectsOfType<HanshinClimate>(true).Length==0,
            "released scene and actor");
        Check(panel.Misses==0,"pointer misses="+panel.Misses);
        Debug.Log("[Venues2K] Finish faults="+faults);
        Application.Quit(faults==0?0:4);
    }

    IEnumerator IntegratedRoundTrip(Action<bool,string> check)
    {
        var args=Environment.GetCommandLineArgs();
        int index=Array.IndexOf(args,"-integrated-2k-check");
        if(index<0||index+1>=args.Length||!Directory.Exists(args[index+1])||!CanUseLocalRunnerForProof())
            throw new InvalidOperationException("Existing capture directory and local character data required");
        string path=args[index+1];
        var ids=Courses.Keys.OrderBy(x=>x).ToArray();
        check(Screen.width==2560&&Screen.height==1440,$"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType}");
        panel.Show();
        yield return null;
        IEnumerator Change(string target)
        {
            int option=Array.IndexOf(ids,target);
            if(option<0)throw new InvalidOperationException("Missing option "+target);
            int from=Array.IndexOf(ids,selected)/8,to=option/8;
            var previous=hanshin;
            var climate=hanshinClimate;
            var model=walker;
            panel.Click("Tracks");
            yield return null;
            while(from!=to)
            {
                panel.Click(from<to?"Next":"Prev");
                from+=from<to?1:-1;
                yield return null;
            }
            panel.Click("Option"+option);
            yield return null;
            yield return null;
            check(course&&selected==target&&!previous&&!climate&&!walking&&surface==null&&walker==null,
                "selector -> "+target+" released previous state (leaving walk="+(model!=null)+")");
        }
        foreach(var id in new[]{"10001","10008","10103","10007","10006","10009"})
        {
            if(id!=selected)yield return Change(id);
            bool sap=id=="10001";
            bool owner=sap?NaturalPreview&&details.ClimateActive&&!hanshin:
                HanshinNativeActive&&hanshin.Tokyo==(id=="10006")&&hanshin.Chukyo==(id=="10007")&&
                hanshin.Kyoto==(id=="10008")&&hanshin.Kawasaki==(id=="10103");
            check(selected==id&&owner&&FindObjectsOfType<HanshinDetail>(true).Length==(sap?0:1)&&
                FindObjectsOfType<HanshinClimate>(true).Length==(sap?0:1),"single venue "+VenueLabel(false));
            if(!owner)yield break;
            if(!sap)
            {
                HanshinNativeToggle();yield return null;
                check(!hanshin&&!hanshinClimate&&!VenueEnabled(id)&&course,"F8 stock");
                HanshinNativeToggle();yield return null;yield return null;
                check(HanshinNativeActive&&FindObjectsOfType<HanshinClimate>(true).Length==1,"F8 enhanced");
            }
            panel.Click("Explore");yield return null;
            panel.Click("Walk");yield return null;
            if(!walking||walker==null||!walker.Animated||surface==null||!walkerPlaced)
                throw new InvalidOperationException("Animated walker missing at "+id);
            panel.Click("Back");yield return null;
            var loaded=course;
            var role=walker;
            var initial=feet;
            ToggleRace();
            float peak=0;
            for(int tick=0;tick<150;tick++)
            {
                MoveWalk(Vector2.up,1f/60);
                peak=Mathf.Max(peak,walkSpeed);
                if(tick%30==29){Place();yield return null;}
            }
            float moved=Vector3.Distance(initial,feet);
            check(moved>18&&peak>9&&walker.Animated&&walker.CanRace,
                $"animated run={moved:F2}m peak={peak:F2}m/s spots={ActiveWalkSpots.Length} from={initial:F2} to={feet:F2}");
            for(int tick=0;tick<100;tick++)MoveWalk(Vector2.zero,1f/60);
            foreach(int w in new[]{1,2,3,0})
            {
                panel.Click("Weather"+w);
                float start=Time.realtimeSinceStartup;
                do{yield return null;Place();}while(Time.realtimeSinceStartup-start<(sap?1.5f:2.3f));
                for(int tick=0;tick<75;tick++)MoveWalk(Vector2.zero,1f/30);
                var state=sap?(Vector3)Shader.GetGlobalVector("_SapporoWeather"):hanshinClimate.Climate;
                bool match=w==0?state.sqrMagnitude<.001f:w==1?state.x>.75f&&state.y<.01f&&state.z<.01f:
                    w==2?state.y>.98f&&state.z<.01f:state.z>.98f&&state.y<.01f;
                check(match&&DisplayWeather==w&&course==loaded&&walking&&walker==role&&role.Animated,
                    $"weather={w} sky={state:F3} face={RunnerFaceGain():F4}");
                yield return SharedRunnerShot(path,id+"-"+w,w!=0);
                check((role.KyotoMask!=null)==(id=="10008")&&
                    (sap||(hanshinClimate.RunnerMaskDraws>0)==(id=="10103")),"runner mask "+w);
            }
            if(id=="10009")
            {
                check(Mathf.Abs(surface.MudFactorAt(feet)-.38f)<.01f,"turf straight");
                panel.Click("Explore");yield return null;
                panel.Click("Travel1");yield return null;
                panel.Click("Back");yield return null;
                var dirtStart=feet;
                bool dirt=walkSpot==1;
                for(int tick=0;tick<150;tick++)
                {
                    MoveWalk(Vector2.up,1f/60);
                    dirt&=surface.MudFactorAt(feet)>.95f;
                    if(tick%30==29){Place();yield return null;}
                }
                float distance=Vector3.Distance(dirtStart,feet);
                check(dirt&&distance>18,$"dirt straight={distance:F2}m from={dirtStart:F2} to={feet:F2}");
                yield return SharedRunnerShot(path,"10009-dirt");
            }
        }
        // Leave Kyoto in stock mode while visiting both other new courses.
        yield return Change("10008");
        HanshinNativeToggle();yield return null;
        yield return Change("10007");check(ChukyoActive,"independent Chukyo enhancement");
        yield return Change("10103");check(KawasakiActive,"independent Kawasaki enhancement");
        yield return Change("10008");check(!hanshin&&!hanshinClimate&&!enhancedKyoto,"Kyoto still stock");
        HanshinNativeToggle();yield return null;
        check(KyotoActive,"Kyoto restored");
        yield return Change("10001");
        check(NaturalPreview&&details.ClimateActive&&!hanshin&&!hanshinClimate,"Sapporo return");
    }
}
