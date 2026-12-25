#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;

// Optional installation smoke check. Exits BEFORE any game database/config/UI
// is initialized. An ordinary launch takes the original application path unchanged.
internal static class SapporoWeatherBuildProbe
{
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern IntPtr GetCurrentProcess();
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    static extern bool TerminateProcess(IntPtr self,uint code);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
    static void Check()
    {
        var a=Environment.GetCommandLineArgs();
        if(Array.IndexOf(a,"-sapporo-weather-startup-check")<0)return;
        bool racing=Array.IndexOf(a,"-sapporo-race")>=0;
        bool exploring=Array.IndexOf(a,"-sapporo-explore")>=0;
        int result=1;
        string route=racing?"race":exploring?"explore":"missing";
        try
        {
            var shader=Resources.Load<Shader>("SapporoStudy/RunnerWeather");
            var clock=new SapporoRunnerWeather.Coat();
            for(int i=0;i<200;i++)clock.Advance(2,.02f,.12f,1);
            bool success=(racing || exploring) && shader && shader.isSupported && clock.Wet==1 && clock.Mud>.9f;
            result=success?0:2;
            var output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Sapporo-CharacterWeather-QA"));
            Directory.CreateDirectory(output);
            File.WriteAllText(Path.Combine(output,"launch-"+route+".txt"),
                (success?"PASS":"FAIL")+" startup preflight, before any game scene.\nroute="+route+"\ndata="+Application.dataPath+
                "\nshader="+(shader?shader.name:"missing")+"\ngraphics="+SystemInfo.graphicsDeviceType+"\n");
        }
        // No Unity scene or user data is open in this explicitly requested probe.
        // ExitProcess/Environment.Exit may wait indefinitely for Unity graphics
        // worker shutdown during BeforeSplashScreen, so end only this probe.
        finally{TerminateProcess(GetCurrentProcess(),(uint)result);}
    }
}
#endif
