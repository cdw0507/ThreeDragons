using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ThreeDragons.EditorTools
{
    /// <summary>Builds the sideloadable Android APK used by GitHub Releases.</summary>
    public static class AndroidReleaseBuild
    {
        internal static void ApplyIcon()
        {
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/DragonIcon.png");
            if(!icon)throw new BuildFailedException("Missing DragonIcon.png");
            PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{icon});
            foreach(var kind in new[]{UnityEditor.Android.AndroidPlatformIconKind.Legacy,
                UnityEditor.Android.AndroidPlatformIconKind.Round}){
                var icons=PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android,kind);
                foreach(var entry in icons)entry.SetTexture(icon);
                PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android,kind,icons);
            }
        }

        [MenuItem("ThreeDragons/Build Android APK")]
        public static void BuildApk()
        {
            ApplyIcon();
            const string identifier = "com.cdw0507.threedragons";
            PlayerSettings.bundleVersion = "1.1.15";
            PlayerSettings.Android.bundleVersionCode = 17;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.companyName = "CDW";
            PlayerSettings.productName = "ThreeDragons";
            PlayerSettings.SetApplicationIdentifier(
                BuildTargetGroup.Android, identifier);
            PlayerSettings.SetScriptingBackend(
                BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.minSdkVersion =
                AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion =
                AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures =
                AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string version = string.IsNullOrEmpty(PlayerSettings.bundleVersion)
                ? "1.0" : PlayerSettings.bundleVersion;
            string outputDirectory = Path.Combine(projectRoot, "Builds", "Android");
            Directory.CreateDirectory(outputDirectory);
            string apkPath = Path.Combine(outputDirectory,
                "ThreeDragons-v" + version + ".apk");

            EditorBuildSettingsScene[] enabledScenes =
                System.Array.FindAll(EditorBuildSettings.scenes,
                    scene => scene.enabled);
            string[] scenes = System.Array.ConvertAll(enabledScenes,
                scene => scene.path);
            if (scenes.Length == 0)
                throw new BuildFailedException(
                    "No enabled scenes are configured for the Android build.");

            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException(
                    "Android APK build failed: " + report.summary.result);

            using (var zip = System.IO.Compression.ZipFile.OpenRead(apkPath))
                foreach (var lib in new[] { "libunity.so", "libil2cpp.so", "libmain.so" })
                    if (zip.GetEntry("lib/arm64-v8a/" + lib) == null)
                        throw new BuildFailedException("Missing ARM64 library: " + lib);

            Debug.Log("[ThreeDragons] Android APK ready: " + apkPath +
                " (" + report.summary.totalSize + " bytes)");
        }
    }
}
