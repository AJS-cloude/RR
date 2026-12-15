using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Subcom.Editor
{
    /// <summary>기존 씬을 우선 열고, 없는 경우에만 첫 실행용 씬을 만듭니다.</summary>
    [InitializeOnLoad]
    public static class FirstPlayableSetup
    {
        static FirstPlayableSetup()
        {
            if (!Application.isBatchMode)
            {
                EditorApplication.delayCall += () =>
                {
                    if (!EditorApplication.isPlayingOrWillChangePlaymode && string.IsNullOrEmpty(UnityEngine.SceneManagement.SceneManager.GetActiveScene().path))
                    {
                        EnsureScene();
                    }
                };
            }
        }

        [MenuItem("Subcom/Open First Playable")]
        public static void EnsureScene()
        {
            const string path = "Assets/Scenes/FirstPlayable.unity";
            if (File.Exists(path))
            {
                if (!Application.isBatchMode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    EditorSceneManager.OpenScene(path);
                }

                return;
            }

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.035f, 0.055f, 0.09f);
            camera.transform.position = new Vector3(0, 0, -10);
            new GameObject("Subcom First Playable", typeof(PrototypeRunner));
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, path);
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            PlayerSettings.defaultScreenWidth = 600;
            PlayerSettings.defaultScreenHeight = 1000;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(path, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("SUBCOM_FIRST_PLAYABLE_READY");
        }
    }
}
