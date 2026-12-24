using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StorybookFarm.Ledge
{
    public static partial class LedgeBuild
    {
        // -executeMethod StorybookFarm.Ledge.LedgeBuild.Windows
        public static void Windows()
        {
            var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Artifacts/Kafeneio/Kafeneio.exe")); Directory.CreateDirectory(Path.GetDirectoryName(output)); var before = Swap();
            string product = PlayerSettings.productName; var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone); var mode = PlayerSettings.fullScreenMode; var idle = PlayerSettings.runInBackground;
            try
            {
                PlayerSettings.productName = "Kafeneio ston gremo"; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.runInBackground = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = output, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Coffee house: " + report.summary.result);
                Debug.Log("[Ledge] built " + output + ", " + report.summary.totalSize / 1048576 + " MB");
            }
            finally { PlayerSettings.productName = product; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, backend); PlayerSettings.fullScreenMode = mode; PlayerSettings.runInBackground = idle; Restore(before); }
        }
    }
}
