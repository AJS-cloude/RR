using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Subcom.Tests
{
    /// <summary>턴제 단일 실행판의 씬 목록과 이전 씬의 재생성을 방지합니다.</summary>
    public sealed class TurnOnlyEntryTests
    {
        [Test]
        public void DefaultBuildContainsOnlyDeckAndTurnVoyage()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            Assert.That(scenes, Is.EqualTo(new[]
            {
                "Assets/Scenes/GyuruDeck.unity",
                "Assets/Scenes/TurnVoyage.unity"
            }), "기본 빌드에서 아트 검수 씬과 기존 실시간 씬을 제외해야 합니다.");
        }

        [Test]
        public void LegacyGameplaySceneIsAbsent()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/FirstPlayable.unity"),
                Is.Null, "이전 실시간 씬을 에디터가 자동으로 다시 생성해서는 안 됩니다.");
            Assert.That(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/TurnVoyage.unity"),
                Is.Not.Null);
        }
    }
}
