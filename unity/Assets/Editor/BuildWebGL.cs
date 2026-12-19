using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Marszm80.StarSugarRush.EditorTools
{
    /// <summary>菜单 MARSZM80/Build WebGL：自动创建引导场景并构建 WebGL 产物到 source/play/star-sugar-rush/unity-build。</summary>
    public static class BuildWebGL
    {
        [MenuItem("MARSZM80/Build WebGL")]
        public static void Build()
        {
            const string sceneDir = "Assets/Scenes";
            const string scenePath = "Assets/Scenes/Main.unity";
            Directory.CreateDirectory(sceneDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Bootstrap Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

            PlayerSettings.companyName = "MARSZM80";
            PlayerSettings.productName = "StarSugarRush";
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.runInBackground = true;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.template = "PROJECT:Portal";

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../source/play/star-sugar-rush/unity-build"));
            if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
            Directory.CreateDirectory(outDir);
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.Exception("[MARSZM80] WebGL build failed: " + report.summary.result);
            Debug.Log("[MARSZM80] WebGL build succeeded -> " + outDir);
        }
    }
}
