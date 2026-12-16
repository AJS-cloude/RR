using NUnit.Framework;
using Subcom.Realtime;
using UnityEditor;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed class InterfaceArtworkTests
    {
        [Test]
        public void SharedFramesAndIconsResolveInsideSubcomArt()
        {
            InterfaceArtwork art = Resources.Load<InterfaceArtwork>("InterfaceArtwork");
            Assert.That(art, Is.Not.Null);
            foreach (var field in typeof(InterfaceArtwork).GetFields())
            {
                if (field.FieldType == typeof(Texture2D))
                {
                    Texture2D texture = (Texture2D)field.GetValue(art);
                    Assert.That(texture, Is.Not.Null, field.Name);
                    Assert.That(AssetDatabase.GetAssetPath(texture), Does.StartWith("Assets/Subcom/Art/"), field.Name);
                }
            }
            Assert.That(art.Jewels, Has.Length.EqualTo(5));
            Assert.That(art.Jewels, Has.None.Null);
        }

        [Test]
        public void PanelAndGaugeArtKeepTheirOriginalSliceProportions()
        {
            InterfaceArtwork art = Resources.Load<InterfaceArtwork>("InterfaceArtwork");
            Texture2D[] frames = { art.Action, art.ActionDown, art.Teal, art.Disabled, art.Modal, art.Card,
                art.Navy, art.Board, art.Socket, art.Focus, art.Frame };
            foreach (Texture2D frame in frames)
            {
                Assert.That(frame.width, Is.EqualTo(96), frame.name);
                Assert.That(frame.height, Is.EqualTo(96), frame.name);
            }
            Texture2D[] gauges = { art.MeterTrack, art.Health, art.Magic, art.EnemyHealth, art.BossHealth };
            foreach (Texture2D gauge in gauges)
            {
                Assert.That(gauge.width, Is.EqualTo(36), gauge.name);
                Assert.That(gauge.height, Is.EqualTo(24), gauge.name);
            }
        }

        [Test]
        public void EveryPotionGradeUsesTheSameSevenNamesAndIcons()
        {
            BattleArtwork art = Resources.Load<BattleArtwork>("BattleArtwork");
            for (int grade = 0; grade < 5; grade++)
            {
                for (int type = 0; type < 7; type++)
                {
                    int decoded = RunProgress.PotionType(grade * 7 + type);
                    Assert.That(decoded, Is.EqualTo(type));
                    Assert.That(RunProgress.PotionNames[decoded], Is.Not.Empty);
                    Assert.That(art.Potions[decoded], Is.Not.Null);
                }
            }
        }
    }
}
