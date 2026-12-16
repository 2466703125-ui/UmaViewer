using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class SapporoBuild
{
    public static void Windows()
    {
        var folder = Environment.GetCommandLineArgs().Contains("-test-player") ? "Model-Test" : "RaceViewer";
        var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../..", folder, "UmaViewer.exe"));
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(),
            locationPathName = output, target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Sapporo build failed: " + report.summary.result);
    }
}
