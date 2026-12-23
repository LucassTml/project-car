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
        PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.companyName = "Oficina Kawaii"; PlayerSettings.productName = "Oficina Kawaii"; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true; PlayerSettings.gpuSkinning = true; PlayerSettings.enableFrameTimingStats = true;
        var ps = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); var h = ps.FindProperty("activeInputHandler"); if (h != null) h.intValue = 0; ps.ApplyModifiedPropertiesWithoutUndo();
        if (!System.IO.File.Exists(Scene)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Press Play: Boot.cs builds the world"); EditorSceneManager.SaveScene(s, Scene); } EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) }; if (!System.IO.File.Exists("Assets/Resources/PostProcessResources.asset")) AssetDatabase.CopyAsset("Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset", "Assets/Resources/PostProcessResources.asset"); GirlBaker.Bake(); AssetDatabase.SaveAssets();
    }
    [MenuItem("Oficina/Build Windows game")] public static void Build()
    {
        Setup(); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, target = BuildTarget.StandaloneWindows64, locationPathName = "Build/OficinaKawaii.exe", options = System.Environment.GetEnvironmentVariable("FINAL") == "1" ? BuildOptions.CompressWithLz4HC : BuildOptions.None }); Debug.Log("[build] " + r.summary.result + " errors=" + r.summary.totalErrors + " size=" + r.summary.totalSize / 1048576 + "MB"); if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
    }
}
