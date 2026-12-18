using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// Construit la version web (WebGL) du jeu.
/// Le jeu se crée tout seul au lancement : la scène ne contient qu'une caméra.
/// Utilisé par GitHub Actions (game-ci) et utilisable à la main : menu Brumeval > Construire la version web.
public static class BuildScript
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string OutputPath = "build/WebGL/brumeval";

    [MenuItem("Brumeval/Construire la version web")]
    public static void BuildWebGL()
    {
        EnsureScene();

        PlayerSettings.productName = "Les Veilleurs de Brumeval";
        PlayerSettings.companyName = "Nicolas Bernardini";
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.runInBackground = false;
        // GitHub Pages ne sert pas les en-têtes de compression : on livre les fichiers non compressés.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.memorySize = 512;

        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = OutputPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        Debug.Log("Build WebGL : " + report.summary.result + " (" + report.summary.totalSize / (1024 * 1024) + " Mo)");
        if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }

    static void EnsureScene()
    {
        if (File.Exists(ScenePath)) return;
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        var c = cam.AddComponent<Camera>();
        c.orthographic = true;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(0.04f, 0.06f, 0.08f);
        cam.AddComponent<AudioListener>();
        cam.transform.position = new Vector3(0, 0, -10);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
    }
}
