using System.Collections.Generic;
using System.IO;
using TapedLoaded.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TapedLoaded.EditorTools
{
    /// <summary>
    /// 메뉴 한 번으로 플레이 가능한 씬을 만든다. 씬 파일을 손으로 커밋하지 않아도 되게 하려는 것이다.
    /// </summary>
    public static class PrototypeSceneMenu
    {
        // 메뉴 이름에 '&'를 쓰면 윈도우 메뉴에서 단축키 표시로 먹히므로 레포 이름을 쓴다.
        private const string MenuRoot = "Taped-Loaded/";
        private const string SceneFolder = "Assets/Scenes";
        private const string ScenePath = SceneFolder + "/Prototype.unity";

        [MenuItem(MenuRoot + "Create Prototype Scene", false, 0)]
        public static void CreatePrototypeScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            UrpSetup.EnsureConfigured();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var mainCamera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
            mainCamera.orthographic = true;
            mainCamera.orthographicSize = 9f;
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = new Color(0.08f, 0.075f, 0.07f);
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            new GameObject("Game").AddComponent<GameBootstrapper>();

            Directory.CreateDirectory(SceneFolder);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            AddToBuildSettings(ScenePath);

            Debug.Log($"[Taped & Loaded] 프로토타입 씬을 만들었어요: {ScenePath}. Play를 누르세요.");
        }

        [MenuItem(MenuRoot + "Open Prototype Scene", false, 1)]
        public static void OpenPrototypeScene()
        {
            if (!File.Exists(ScenePath))
            {
                CreatePrototypeScene();
                return;
            }

            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        private static void AddToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == path) return;
            }

            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
