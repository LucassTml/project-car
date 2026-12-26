using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Builder
{
    const string Scene = "Assets/Main.unity";
    [MenuItem("Oficina/Set up project")] public static void Setup()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.companyName = "Oficina Kawaii"; PlayerSettings.productName = "Oficina Kawaii"; PlayerSettings.bundleVersion = Updater.Version; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true; PlayerSettings.gpuSkinning = true; PlayerSettings.enableFrameTimingStats = true;
        // DirectX 11 only: Unity 6000.3 crashes in D3D12ScratchAllocator::DestroyScratch when it presents a frame (built-in pipeline).
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var h = ps.FindProperty("activeInputHandler"); if (h != null) h.intValue = 0; ps.ApplyModifiedPropertiesWithoutUndo();
        if (!System.IO.File.Exists(Scene)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Press Play: Boot.cs builds the world"); EditorSceneManager.SaveScene(s, Scene); } EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) }; if (!System.IO.File.Exists("Assets/Resources/PostProcessResources.asset")) AssetDatabase.CopyAsset("Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset", "Assets/Resources/PostProcessResources.asset"); GirlBaker.Bake(); AssetDatabase.SaveAssets();
    }
    [MenuItem("Oficina/Build Windows game")] public static void Build()
    { if (System.Environment.GetEnvironmentVariable("REBUILD") == "1") { AssetDatabase.ImportAsset("Assets/Resources/Girls", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate); AssetDatabase.SaveAssets(); }
        Setup(); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, target = BuildTarget.StandaloneWindows64, locationPathName = "Build/OficinaKawaii.exe", options = System.Environment.GetEnvironmentVariable("FINAL") == "1" ? BuildOptions.CleanBuildCache /* not compressed on purpose: the update button can then reuse everything that did not change */ : System.Environment.GetEnvironmentVariable("REBUILD") == "1" ? BuildOptions.CleanBuildCache : BuildOptions.None }); Debug.Log("[build] " + r.summary.result + " errors=" + r.summary.totalErrors + " size=" + r.summary.totalSize / 1048576 + "MB"); if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
