using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class HanshinIntegratedBuild {
 public static void Windows()=>Build("CourseViewer-Integrated-InfieldLinks");
 public static void Windows2K()=>Build("Racecourses-2K");
 static void Build(string folder){
 const BuildTarget target=BuildTarget.StandaloneWindows64;
 var graphics=PlayerSettings.GetGraphicsAPIs(target);
 bool automatic=PlayerSettings.GetUseDefaultGraphicsAPIs(target);
 bool timing=PlayerSettings.enableFrameTimingStats;
 string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../.."));
 string output=Path.Combine(root,folder,"UmaViewer.exe");
 try{
   PlayerSettings.SetUseDefaultGraphicsAPIs(target,false);
   PlayerSettings.enableFrameTimingStats=true;
   PlayerSettings.SetGraphicsAPIs(target,new[]{GraphicsDeviceType.Direct3D11,GraphicsDeviceType.Direct3D12});
   var report=BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),output,target,BuildOptions.None);
   if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Native selector build: "+report.summary.result);
   Debug.Log((folder=="Racecourses-2K"?"[Integrated2K] ":"[TokyoBuild] ")+output);
 }finally{
   PlayerSettings.SetGraphicsAPIs(target,graphics);PlayerSettings.SetUseDefaultGraphicsAPIs(target,automatic);PlayerSettings.enableFrameTimingStats=timing;
 }
 }
}
