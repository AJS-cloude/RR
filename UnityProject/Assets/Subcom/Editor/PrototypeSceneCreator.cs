using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Subcom.Editor
{
    public static class PrototypeSceneCreator
    {
        [MenuItem("Subcom/Create Prototype Scene")]
        public static void Create()
        {
            // 기존 씬을 보존하고 저장되지 않은 새 씬만 생성합니다.
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.backgroundColor = new Color(0.06f, 0.07f, 0.10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.transform.position = new Vector3(0, 0, -10);
            new GameObject("Subcom Prototype", typeof(PrototypeRunner));
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = GameObject.Find("Subcom Prototype");
            Debug.Log("Save this new scene as Assets/Scenes/Prototype.unity, then press Play.");
        }
    }
}
