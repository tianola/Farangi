using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StorybookFarm.Cliff
{
    // -executeMethod StorybookFarm.Cliff.CliffBuild.Windows
    public static class CliffBuild
    {
        private const string Folder = "Assets/Cliff/Resources/Cliff/", Scene = "Assets/Cliff/Cliff.unity";

        [MenuItem("Storybook Farm/Cliff day/Prepare")]
        public static void Prepare()
        {
            Make("Plain", "Universal Render Pipeline/Lit", m => { m.SetFloat("_Smoothness", .08f); m.SetFloat("_SpecularHighlights", 0f); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); });
            Make("Glow", "Universal Render Pipeline/Unlit", m => { });
            Make("Card", "Universal Render Pipeline/Unlit", m =>
            {
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", .5f); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0f);
                m.renderQueue = 2450; m.SetOverrideTag("RenderType", "TransparentCutout"); m.SetColor("_BaseColor", new Color(.8f, .8f, .8f)); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "person0.png"));
            });
            if (!File.Exists(Scene))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Cliff day").AddComponent<CliffGame>(); EditorSceneManager.SaveScene(scene, Scene);
            }
            AssetDatabase.SaveAssets();
        }

        private static void Make(string name, string shader, System.Action<Material> set)
        {
            var path = Folder + name + ".mat"; if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
            var made = new Material(Shader.Find(shader)) { name = name }; set(made); AssetDatabase.CreateAsset(made, path);
        }

        public static void Windows()
        {
            Prepare(); var output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Artifacts/Cliff-day/Gremopoli.exe")); Directory.CreateDirectory(Path.GetDirectoryName(output));
            string product = PlayerSettings.productName; var backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone); var mode = PlayerSettings.fullScreenMode; var idle = PlayerSettings.runInBackground;
            try
            {
                PlayerSettings.productName = "Gremopoli"; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.runInBackground = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = output, target = BuildTarget.StandaloneWindows64, options = BuildOptions.None });
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException("Cliff day: " + report.summary.result);
                Debug.Log("[Cliff] built " + output);
            }
            finally { PlayerSettings.productName = product; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, backend); PlayerSettings.fullScreenMode = mode; PlayerSettings.runInBackground = idle; AssetDatabase.SaveAssets(); }
        }
    }
}
