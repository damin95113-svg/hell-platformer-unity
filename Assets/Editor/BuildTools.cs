using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
// Build: Unity.exe -batchmode -quit -nographics -projectPath . -executeMethod BuildTools.BuildWin -logFile build.log
public static class BuildTools
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    [MenuItem("Hell/Make scene")]
    public static void MakeScene()
    {
        Directory.CreateDirectory("Assets/Scenes");
        if (!File.Exists(ScenePath)) { var sc = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); EditorSceneManager.SaveScene(sc, ScenePath); }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        var gs = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
        var so = new SerializedObject(gs); var arr = so.FindProperty("m_AlwaysIncludedShaders");
        arr.ClearArray(); // rebuilt every time so a bad entry cannot stick
        foreach (var name in new[] { "Sprites/Default" })
        {
            var sh = Shader.Find(name); bool has = false;
            for (int i = 0; i < arr.arraySize; i++) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh) has = true;
            if (!has && sh) { arr.InsertArrayElementAtIndex(arr.arraySize); arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh; }
        }
        so.ApplyModifiedProperties(); AssetDatabase.SaveAssets();
    }
    [MenuItem("Hell/Build Windows")]
    public static void BuildWin()
    {
        MakeScene();
        PlayerSettings.productName = "Sacramental Rush"; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = true;
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = "Build/SacramentalRush.exe", target = BuildTarget.StandaloneWindows64 });
        Report(r);
    }
    const string WebFont = "Assets/Resources/Fonts/NotoSansKR-Regular.otf";
    // Web: Unity.exe -batchmode -quit -nographics -projectPath . -buildTarget WebGL -executeMethod BuildTools.BuildWeb -webOut <folder> -logFile build-web.log
    [MenuItem("Hell/Build Web")]
    public static void BuildWeb()
    {
        MakeScene();
        // without it every Korean label is blank in a browser
        if (AssetDatabase.LoadAssetAtPath<Font>(WebFont) == null) { Debug.LogError("BUILD missing Korean web font " + WebFont); EditorApplication.Exit(1); return; }
        var args = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(args, "-webOut");
        string output = i >= 0 && i + 1 < args.Length ? args[i + 1] : "Build/Web";
        PlayerSettings.productName = "Sacramental Rush"; PlayerSettings.defaultWebScreenWidth = 960; PlayerSettings.defaultWebScreenHeight = 540;
        // plain local HTTP sends no Content-Encoding header, so ship the files uncompressed
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        Report(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = output, target = BuildTarget.WebGL }));
    }
    static void Report(UnityEditor.Build.Reporting.BuildReport r)
    {
        Debug.Log("BUILD RESULT " + r.summary.result + " errors=" + r.summary.totalErrors);
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
