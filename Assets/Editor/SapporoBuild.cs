using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class SapporoBuild
{
    public static void Windows()
    {
        var args = Environment.GetCommandLineArgs();
        var folder = args.Contains("-character-weather-player") ? "Sapporo-CharacterWeather" : args.Contains("-test-player") ? "Model-Test" : "RaceViewer";
        var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../..", folder, "UmaViewer.exe"));
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
        const BuildTarget target=BuildTarget.StandaloneWindows64;
        bool automatic=PlayerSettings.GetUseDefaultGraphicsAPIs(target);
        var original=PlayerSettings.GetGraphicsAPIs(target);
        try
        {
            // The automatic D3D11 build omits DXR shader bytecode even if
            // -force-d3d12 selects a ray tracing device at launch.
            PlayerSettings.SetUseDefaultGraphicsAPIs(target,false);
            PlayerSettings.SetGraphicsAPIs(target,new[]{GraphicsDeviceType.Direct3D11, GraphicsDeviceType.Direct3D12});
            Debug.Log("[DXR build] "+string.Join(", ", PlayerSettings.GetGraphicsAPIs(target)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray(),
                locationPathName = output, target = BuildTarget.StandaloneWindows64,
                // A restored comparison player can have older resources than Unity's build cache.
                options = args.Contains("-rebuild-player") ? BuildOptions.CleanBuildCache : BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Sapporo build failed: " + report.summary.result);
            var notices = Directory.CreateDirectory(Path.Combine(Path.GetDirectoryName(output), "Notices"));
            var shaders = Path.Combine(Application.dataPath, "ThirdParty", "Sapporo");
            foreach (var license in Directory.GetFiles(shaders, "*.LICENSE.txt"))
                File.Copy(license, Path.Combine(notices.FullName, Path.GetFileName(license)), true);
        }
        finally
        {
            PlayerSettings.SetGraphicsAPIs(target,original);
            PlayerSettings.SetUseDefaultGraphicsAPIs(target,automatic);
        }
    }
}
