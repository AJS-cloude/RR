using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Subcom.Editor
{
    /// <summary>열린 씬이 없으면 시작 화면인 메인(TurnVoyage)을 연다.</summary>
    [InitializeOnLoad]
    public static class StartSceneSetup
    {
        private const string Path = "Assets/Scenes/TurnVoyage.unity";

        static StartSceneSetup()
        {
            if (Application.isBatchMode)
            {
                return;
            }
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                    string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                {
                    EditorSceneManager.OpenScene(Path);
                }
            };
        }
    }
}
