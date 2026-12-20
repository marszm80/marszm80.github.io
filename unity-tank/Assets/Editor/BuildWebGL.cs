using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Marszm80.SteelVanguard.EditorTools
{
    /// <summary>菜单 MARSZM80/Build Tank WebGL：自动创建引导场景并构建 WebGL 产物到 source/play/steel-vanguard/unity-build。</summary>
    public static class BuildWebGL
    {
        static void EnsureUiImport()
        {
            const string dir = "Assets/Resources/UI";
            if (!Directory.Exists(dir)) return;
            foreach (var file in Directory.GetFiles(dir, "*.png", SearchOption.AllDirectories))
            {
                string path = file.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(path) as TextureImporter;
                if (imp == null) continue;
                bool changed = false;
                if (!imp.alphaIsTransparency) { imp.alphaIsTransparency = true; changed = true; }
                if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
                if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; changed = true; }
                if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; changed = true; }
                if (imp.textureCompression != TextureImporterCompression.Uncompressed) { imp.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
                if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; changed = true; }
                if (changed)
                {
                    imp.SaveAndReimport();
                    Debug.Log("[MARSZM80] ui import updated " + path);
                }
            }
        }

        static void EnsureFontImport()
        {
            const string dir = "Assets/Resources/Fonts";
            if (!Directory.Exists(dir)) return;
            foreach (var file in Directory.GetFiles(dir, "*.ttf"))
            {
                string path = file.Replace('\\', '/');
                var imp = AssetImporter.GetAtPath(path) as TrueTypeFontImporter;
                if (imp == null) continue;
                if (imp.fontTextureCase != FontTextureCase.Dynamic)
                {
                    imp.fontTextureCase = FontTextureCase.Dynamic;
                    imp.SaveAndReimport();
                }
            }
        }

        static void EnsureMat(string path, string shaderName)
        {
            if (File.Exists(path)) return;
            var sh = Shader.Find(shaderName);
            if (sh == null)
            {
                Debug.LogWarning("[MARSZM80] built-in shader not found: " + shaderName);
                return;
            }
            var m = new Material(sh) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(m, path);
            Debug.Log("[MARSZM80] created material " + path + " (" + shaderName + ")");
        }

        static void EnsureMats()
        {
            const string dir = "Assets/Resources/Mats";
            Directory.CreateDirectory(dir);
            EnsureMat(dir + "/Toon.mat", "MARSZM80/Toon");
            EnsureMat(dir + "/UnlitV.mat", "MARSZM80/UnlitVertex");
            EnsureMat(dir + "/Glow.mat", "MARSZM80/Glow");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("MARSZM80/Build Tank WebGL")]
        public static void Build()
        {
            EnsureUiImport();
            EnsureFontImport();
            EnsureMats();
            const string sceneDir = "Assets/Scenes";
            const string scenePath = "Assets/Scenes/Main.unity";
            Directory.CreateDirectory(sceneDir);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Bootstrap Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.027f, 0.043f, 0.086f, 1f);
            cam.orthographic = true;
            camGo.AddComponent<AudioListener>();
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };

            PlayerSettings.companyName = "MARSZM80";
            PlayerSettings.productName = "SteelVanguard";
            PlayerSettings.colorSpace = ColorSpace.Gamma;
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.template = "PROJECT:Portal";

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../source/play/steel-vanguard/unity-build"));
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
                throw new System.Exception("[MARSZM80] Tank WebGL build failed: " + report.summary.result);
            Debug.Log("[MARSZM80] Tank WebGL build succeeded -> " + outDir);
        }
    }
}
