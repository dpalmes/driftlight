using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Driftlight.EditorTools
{
    /// <summary>
    /// Generates the project's assets and builds the WebGL player, so the
    /// whole game can be produced from a clean checkout with one command:
    ///   ./build.sh
    /// Also available in the editor under the Driftlight menu.
    /// </summary>
    public static class DriftlightBuild
    {
        const string ScenePath = "Assets/Scenes/Main.unity";
        const string OutputPath = "Builds/WebGL";

        [MenuItem("Driftlight/Set Up Assets")]
        public static void SetUpAssets()
        {
            Directory.CreateDirectory("Assets/Resources/Materials");

            SaveMeshes();
            MakeMaterial("Floor", new Color(0.16f, 0.15f, 0.2f), Color.black, 0f);
            MakeMaterial("Player", Color.white, new Color(1f, 0.85f, 0.6f) * 2.2f, 0.5f);
            MakeMaterial("Shade", new Color(0.04f, 0.035f, 0.07f), Color.black, 0.6f);
            MakeMaterial("Eye", Color.black, new Color(1f, 0.15f, 0.45f) * 3f, 0f);
            MakeMaterial("Ember", new Color(1f, 0.6f, 0.15f), new Color(1f, 0.55f, 0.1f) * 2.5f, 0.3f);
            MakeMaterial("Rim", Color.black, new Color(0.15f, 0.75f, 0.9f) * 1.6f, 0f);

            if (AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/Resources/GameConfig.asset") == null)
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<GameConfig>(), "Assets/Resources/GameConfig.asset");

            EnsureScene();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Copies Unity's built-in primitive meshes into Resources so the game can
        /// use them without GameObject.CreatePrimitive (which adds colliders and so
        /// keeps the physics module in the build).
        /// </summary>
        static void SaveMeshes()
        {
            Directory.CreateDirectory("Assets/Resources/Meshes");
            foreach (var type in new[] { PrimitiveType.Sphere, PrimitiveType.Cube, PrimitiveType.Cylinder })
            {
                string path = $"Assets/Resources/Meshes/{type}.asset";
                if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) continue;
                var temp = GameObject.CreatePrimitive(type);
                var copy = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
                Object.DestroyImmediate(temp);
                AssetDatabase.CreateAsset(copy, path);
            }
        }

        static void MakeMaterial(string name, Color albedo, Color emission, float smoothness)
        {
            string path = $"Assets/Resources/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool urp = GraphicsSettings.defaultRenderPipeline != null;
            var shader = Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard");
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.shader = shader;
            mat.color = albedo;
            mat.SetFloat(urp ? "_Smoothness" : "_Glossiness", smoothness);
            if (!urp)
            {
                // No environment reflections: in a dark arena they show up as a grey sheen.
                mat.SetFloat("_GlossyReflections", 0f);
                mat.EnableKeyword("_GLOSSYREFLECTIONS_OFF");
            }
            if (emission.maxColorComponent > 0f)
            {
                // The keyword must be set on the asset, or the emissive shader
                // variant is stripped from the WebGL build and nothing glows.
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                mat.DisableKeyword("_EMISSION");
            }
            EditorUtility.SetDirty(mat);
        }

        static void EnsureScene()
        {
            var scene = File.Exists(ScenePath)
                ? EditorSceneManager.OpenScene(ScenePath)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Fog lives in the scene so the build keeps the fog shader variants.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.016f, 0.016f, 0.03f);
            RenderSettings.fogStartDistance = 26f;
            RenderSettings.fogEndDistance = 48f;
            RenderSettings.skybox = null;

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath)!);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        [MenuItem("Driftlight/Build WebGL")]
        public static void BuildWebGL()
        {
            SetUpAssets();

            PlayerSettings.companyName = "Driftlight";
            PlayerSettings.productName = "Driftlight";
            PlayerSettings.runInBackground = false;
            PlayerSettings.WebGL.template = "PROJECT:Responsive";
            // Gzip with decompression fallback runs on any static host (itch.io,
            // Vercel, GitHub Pages) without configuring Content-Encoding headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            });

            var summary = report.summary;
            Debug.Log($"[Driftlight] Build {summary.result}: {summary.totalSize / (1024f * 1024f):0.0} MB, " +
                      $"{summary.totalErrors} errors, {summary.totalTime.TotalSeconds:0}s → {OutputPath}");

            if (Application.isBatchMode)
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
