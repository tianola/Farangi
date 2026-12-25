using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StorybookFarm.Rim
{
    public static partial class RimBuild
    {
        // -executeMethod StorybookFarm.Rim.RimBuild.Windows
        public static void Windows()
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Artifacts/Gonia/Gonia.exe")); Directory.CreateDirectory(Path.GetDirectoryName(output)); var before = Swap(); string product = PlayerSettings.productName; var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone); var mode = PlayerSettings.fullScreenMode; var idle = PlayerSettings.runInBackground;
            try
            {
                PlayerSettings.productName = "Gonia sto xeilos"; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.runInBackground = true; var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = output, target = BuildTarget.StandaloneWindows64, options = System.Environment.CommandLine.Contains("-rimClean") ? BuildOptions.CleanBuildCache : BuildOptions.None });
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Corner: " + report.summary.result); Debug.Log("[Rim] built " + output + ", " + report.summary.totalSize / 1048576 + " MB");
            }
            finally { PlayerSettings.productName = product; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, backend); PlayerSettings.fullScreenMode = mode; PlayerSettings.runInBackground = idle; Restore(before); }
        }
    }
}
