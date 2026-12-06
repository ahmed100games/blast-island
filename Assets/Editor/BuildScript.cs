// Blast Island - batch-mode helpers: scene setup + WebGL build.
// Run via: Unity -batchmode -nographics -executeMethod BlastIsland.EditorBuild.Setup / BuildWebGL
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlastIsland {
    public static class EditorBuild {
        static void EnsureResources() {
            Directory.CreateDirectory("Assets/Resources");
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Std.mat") == null) {
                var m = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(m, "Assets/Resources/Std.mat");
            }
            // force-include the legacy matte shaders the runtime uses via Shader.Find (else stripped -> magenta)
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/MatDiffuse.mat") == null) {
                var m = new Material(Shader.Find("Legacy Shaders/Diffuse"));
                AssetDatabase.CreateAsset(m, "Assets/Resources/MatDiffuse.mat");
            }
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/MatCutout.mat") == null) {
                var m = new Material(Shader.Find("Legacy Shaders/Transparent/Cutout/Diffuse"));
                AssetDatabase.CreateAsset(m, "Assets/Resources/MatCutout.mat");
            }
            // force-include the custom double-sided matte shaders used by the realistic nature set
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/MatDS.mat") == null) {
                var m = new Material(Shader.Find("BlastIsland/MatteDS"));
                AssetDatabase.CreateAsset(m, "Assets/Resources/MatDS.mat");
            }
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/MatCutoutDS.mat") == null) {
                var m = new Material(Shader.Find("BlastIsland/MatteCutoutDS"));
                AssetDatabase.CreateAsset(m, "Assets/Resources/MatCutoutDS.mat");
            }
            // force-include the self-illuminated diffuse shader used for the casual fighter models (fullbright toon look)
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/MatSelfIllum.mat") == null) {
                var m = new Material(Shader.Find("Unlit/Color"));
                AssetDatabase.CreateAsset(m, "Assets/Resources/MatSelfIllum.mat");
            }
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/MatSky.mat") == null) {
                var m = new Material(Shader.Find("BlastIsland/SkyGradient"));
                AssetDatabase.CreateAsset(m, "Assets/Resources/MatSky.mat");
            }
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/MatSea.mat") == null) {
                var m = new Material(Shader.Find("BlastIsland/SeaHaze"));
                AssetDatabase.CreateAsset(m, "Assets/Resources/MatSea.mat");
            }
            if (AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/MatSea.mat") == null) {
                var m = new Material(Shader.Find("BlastIsland/SeaHaze"));
                AssetDatabase.CreateAsset(m, "Assets/Resources/MatSea.mat");
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("BlastIsland/Setup Scene")]
        public static void Setup() {
            EnsureResources();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var go = new GameObject("GameController");
            go.AddComponent<GameController>();
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, "Assets/Scenes/Main.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true) };
            Debug.Log("BLAST_ISLAND_SETUP_OK");
        }

        public static void BuildWebGL() {
            Setup();
            // shrink il2cpp output so the emcc link fits the sandbox's 2GB RAM (link was OOM-killed)
            PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.WebGL, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.WebGL.emscriptenArgs = "-O0"; // wasm-opt at -O1/-O2 is what the OOM killer hits on this box; ship unoptimized wasm and optimize later on CI
            // memory wall on this 2GB box: the emcc/wasm-opt link is what the OOM killer hits, so cut the link input.
            string comp = System.Environment.GetEnvironmentVariable("BLAST_COMPRESS") ?? "";
            bool gz = comp == "gzip", br = comp == "brotli";
            PlayerSettings.WebGL.compressionFormat = br ? WebGLCompressionFormat.Brotli : gz ? WebGLCompressionFormat.Gzip : WebGLCompressionFormat.Disabled; // plain by default; gzip for the Workers 25 MiB cap; brotli for itch's upload cap
            PlayerSettings.WebGL.decompressionFallback = gz || br; // plain files; Cloudflare compresses on the wire
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.WebGL, ManagedStrippingLevel.Disabled); // no mark/strip pass: the linker's memory is what this 2GB box cannot spare
            var opts = new BuildPlayerOptions {
                scenes = new[] { "Assets/Scenes/Main.unity" },
                locationPathName = "Builds/WebGL",
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            // free editor memory before il2cpp/link: the 2GB sandbox OOM-kills Unity during UnityLinker otherwise
            UnityEditor.EditorUtility.UnloadUnusedAssetsImmediate(true);
            System.GC.Collect();
            System.GC.WaitForPendingFinalizers();
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log("BLAST_ISLAND_BUILD_RESULT " + report.summary.result);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }
    }
}
