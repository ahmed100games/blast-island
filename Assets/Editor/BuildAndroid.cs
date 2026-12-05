// Blast Island - one-command Android APK build.
// Menu: Blast Island > Build Android APK.  CLI:
//   Unity -batchmode -quit -projectPath . -executeMethod BuildAndroid.BuildAPK -logFile build.log
// The keystore password is read from a 0600 file outside the project; it is never
// written into the project, the build output, or any log line here.
#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildAndroid
{
    const string Pkg = "ahmed100games.blastisland";
    // Keystore path and password file can be overridden for CI runners.
    static string Keystore => Environment.GetEnvironmentVariable("BLAST_KEYSTORE") ?? "/downloads/.build/blast-island-release.keystore";
    static string PassFile => Environment.GetEnvironmentVariable("BLAST_KEYPASS_FILE") ?? "/home/sandbox/.config/blast-island/keystore.pass";
    const string OutDir = "Builds/Android";

    static string OutPath()
    {
        bool arm64Only = Environment.GetEnvironmentVariable("BLAST_ARCH") == "arm64";
        bool mono = Environment.GetEnvironmentVariable("BLAST_BACKEND") == "mono";
        return Path.Combine(OutDir, (mono ? "blast-island-mono" : "blast-island") + (arm64Only ? "-arm64" : "") + ".apk");
    }

    // Entry point for CI: builds, then returns the APK path for the runner to upload.
    public static string BuildFromCI()
    {
        BuildAPK();
        string p = OutPath();
        if (!File.Exists(p)) throw new Exception("APK was not produced at " + p);
        return p;
    }

    [MenuItem("Blast Island/Build Android APK")]
    public static void BuildAPK()
    {
        string pass = Environment.GetEnvironmentVariable("BLAST_KEYPASS") ?? File.ReadAllText(PassFile).Trim();
        bool arm64Only = Environment.GetEnvironmentVariable("BLAST_ARCH") == "arm64";
        bool mono = Environment.GetEnvironmentVariable("BLAST_BACKEND") == "mono";

        PlayerSettings.companyName = "ahmed100games";
        PlayerSettings.productName = "Blast Island";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Pkg);
        PlayerSettings.bundleVersion = "1.0";
        PlayerSettings.Android.bundleVersionCode = 1;

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, mono ? ScriptingImplementation.Mono2x : ScriptingImplementation.IL2CPP);
        // Mono has no arm64 backend on Android, so a Mono build is always ARMv7.
        PlayerSettings.Android.targetArchitectures = mono
            ? AndroidArchitecture.ARMv7
            : (arm64Only ? AndroidArchitecture.ARM64 : (AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64));

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.forceInternetPermission = true;

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = Keystore;
        PlayerSettings.Android.keystorePass = pass;
        PlayerSettings.Android.keyaliasName = "blastisland";
        PlayerSettings.Android.keyaliasPass = pass;

        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) scenes = new[] { "Assets/Scenes/Main.unity" };

        Directory.CreateDirectory(OutDir);
        string outPath = OutPath();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outPath,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        });
        var s = report.summary;
        Debug.Log($"BUILD_RESULT {s.result} path={outPath} bytes={s.totalSize} errors={s.totalErrors} warnings={s.totalWarnings} time={s.totalTime}");
        if (s.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
#endif
