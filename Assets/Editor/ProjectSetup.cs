using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 프로젝트를 처음 열 때 게임 장면(Main)을 자동으로 만들고 열어 줍니다.
// 위쪽 메뉴의 [Survivor > Rebuild Main Scene] 으로 언제든 다시 만들 수 있어요.
[InitializeOnLoad]
public static class ProjectSetup
{
    const string ScenePath = "Assets/Scenes/Main.unity";

    static ProjectSetup()
    {
        EditorApplication.delayCall += AutoSetupOnce;
    }

    static void AutoSetupOnce()
    {
        if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;

        if (!File.Exists(ScenePath))
        {
            BuildScene();
            return;
        }

        // 아무 장면도 열려 있지 않으면 Main 장면을 열어 줌
        var active = EditorSceneManager.GetActiveScene();
        if (string.IsNullOrEmpty(active.path) && !active.isDirty)
        {
            EditorSceneManager.OpenScene(ScenePath);
        }
        EnsureBuildSettings();
    }

    [MenuItem("Survivor/Rebuild Main Scene")]
    public static void BuildScene()
    {
        Directory.CreateDirectory("Assets/Scenes");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.15f, 0.17f, 0.2f);
        camGo.transform.position = new Vector3(0f, 0f, -10f);
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CameraFollow>();

        var gmGo = new GameObject("GameManager");
        gmGo.AddComponent<GameManager>();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();

        EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
        PlayerSettings.productName = "Survivor Prototype";
        AssetDatabase.SaveAssets();

        Debug.Log("[Survivor] Main 장면을 만들었습니다. 위쪽 ▶ 버튼을 눌러 플레이하세요!");
    }

    static void EnsureBuildSettings()
    {
        foreach (var s in EditorBuildSettings.scenes)
            if (s.path == ScenePath) return;

        var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        list.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    // 명령줄 확인용: Unity -batchmode -executeMethod ProjectSetup.BatchSetup
    public static void BatchSetup()
    {
        BuildScene();
    }
}
