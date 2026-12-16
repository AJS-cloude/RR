using NUnit.Framework;
using Subcom.Realtime;
using UnityEditor;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed class RouteArtworkTests
    {
        [TestCase(Element.Wind, "UI/Lobby/Icons/Gems/wind.png")]
        [TestCase(Element.Water, "Shared/Icons/Gems/water.png")]
        [TestCase(Element.Earth, "Shared/Icons/Gems/earth.png")]
        [TestCase(Element.Fire, "Shared/Icons/Gems/fire.png")]
        [TestCase(Element.Lightning, "Shared/Icons/Gems/lightning.png")]
        public void WheelAndDepartureUseTheSameElementOrder(Element element, string path)
        {
            InterfaceArtwork ui = Resources.Load<InterfaceArtwork>("InterfaceArtwork");
            Assert.That(ui.Jewels, Has.Length.EqualTo(5));
            AssertPath(ui.Jewels[(int)element], path);
        }

        [Test]
        public void DialUsesTheOriginalDownwardNeedleAndDepartureTemple()
        {
            RunArtwork run = Resources.Load<RunArtwork>("RunArtwork");
            InterfaceArtwork ui = Resources.Load<InterfaceArtwork>("InterfaceArtwork");
            AssertPath(run.Dial, "UI/Battle/Roulette/Dial.png");
            AssertPath(ui.Needle, "UI/Battle/Roulette/Needle.png");
            AssertPath(ui.Temple, "Backgrounds/Battle/temple.png");
            AssertPath(run.Icons[8], "Shared/Icons/Gems/star.png");
        }

        [Test]
        public void MapKeepsTheOriginalNodeAndLegendSymbols()
        {
            RunArtwork run = Resources.Load<RunArtwork>("RunArtwork");
            InterfaceArtwork ui = Resources.Load<InterfaceArtwork>("InterfaceArtwork");
            AssertPath(ui.Disc, "Shared/Shapes/Disc.png");
            AssertPath(ui.Orbit, "Shared/Shapes/Orbit.png");
            AssertPath(run.Nodes[(int)NodeKind.Battle], "UI/Lobby/Icons/Map/battle.png");
            AssertPath(run.Nodes[(int)NodeKind.Elite], "Shared/Icons/Map/elite.png");
            AssertPath(ui.ShopIcon, "Shared/Icons/Game/shop.png");
            Assert.That(run.Campfire[0].name, Is.EqualTo("Campfire0"));
            AssertPath(run.Icons[4], "Shared/Icons/Map/cache.png");
            AssertPath(run.Nodes[(int)NodeKind.Boss], "Shared/Icons/Map/boss.png");
        }

        private static void AssertPath(Texture2D texture, string relativePath)
        {
            Assert.That(AssetDatabase.GetAssetPath(texture), Is.EqualTo("Assets/Subcom/Art/" + relativePath));
        }
    }
}
