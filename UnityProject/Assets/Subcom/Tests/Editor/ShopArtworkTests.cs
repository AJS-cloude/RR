using NUnit.Framework;
using Subcom.Realtime;
using UnityEditor;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed class ShopArtworkTests
    {
        private RunArtwork art;

        [SetUp]
        public void LoadArtwork()
        {
            art = Resources.Load<RunArtwork>("RunArtwork");
            Assert.That(art, Is.Not.Null);
        }

        [Test]
        public void MerchantAndSceneryShareTheTenFrameCycle()
        {
            Assert.That(art.MerchantFrames, Has.Length.EqualTo(10));
            Assert.That(art.ShopFrames, Has.Length.EqualTo(10));
            Assert.That(art.MerchantFrames[0], Is.EqualTo(art.Merchant));
            Assert.That(art.ShopFrames[0], Is.EqualTo(art.Shop));
            for (int i = 0; i < 10; i++)
            {
                AssertImage(art.MerchantFrames[i], $"Characters/Shop/Merchant/character{i + 1:D2}");
                AssertImage(art.ShopFrames[i], $"Backgrounds/Shop/Scenery/background{i + 1:D2}");
                Assert.That(RunArtwork.ShopFrame(i / 5d), Is.EqualTo(i));
                Assert.That(RunArtwork.ShopFrame((i + .99d) / 5d), Is.EqualTo(i));
            }
            Assert.That(RunArtwork.ShopFrame(2), Is.Zero);
            AssertImage(art.Counter, "Backgrounds/Shop/Scenery/counter");
        }

        [Test]
        public void RestUsesThreeCampfireFramesAtSevenFps()
        {
            Assert.That(art.Campfire, Has.Length.EqualTo(3));
            for (int i = 0; i < 3; i++)
            {
                AssertImage(art.Campfire[i], $"UI/Rest/Campfire{i}");
                Assert.That(RunArtwork.CampfireFrame(i / 7d), Is.EqualTo(i));
                Assert.That(RunArtwork.CampfireFrame((i + .99d) / 7d), Is.EqualTo(i));
            }
            Assert.That(RunArtwork.CampfireFrame(3d / 7), Is.Zero);
            AssertImage(art.Heart, "Shared/Icons/Control/heart");
            AssertImage(art.Nodes[0], "UI/Lobby/Icons/Map/battle");
        }

        [Test]
        public void RelicsFollowRunProgressOrder()
        {
            string[] images =
            {
                "Shared/Icons/Game/bullet", "Shared/Icons/Game/vest", "Items/Relics/Plate",
                "Shared/Icons/Game/scope", "Shared/Icons/Game/extra", "Shared/Icons/Game/pouch",
                "Shared/Icons/Game/aid", "Items/Amplifiers/AmplifierWind", "Items/Amplifiers/AmplifierWater",
                "Items/Amplifiers/AmplifierEarth", "Items/Amplifiers/AmplifierFire", "Items/Amplifiers/AmplifierLightning"
            };
            Assert.That(art.RelicIcons, Has.Length.EqualTo(RunProgress.RelicNames.Length));
            Assert.That(art.RelicIcons, Has.Length.EqualTo(images.Length));
            for (int i = 0; i < images.Length; i++)
            {
                AssertImage(art.RelicIcons[i], images[i]);
            }
        }

        [Test]
        public void InventoryAndRewardsUseTheOriginalIcons()
        {
            AssertImage(art.Bag, "Shared/Icons/Game/Bag");
            AssertImage(art.Sell, "Shared/Icons/Game/sell");
            AssertImage(art.Replay, "Shared/Icons/Control/replay");
            AssertImage(art.Sanctuary, "Backgrounds/Battle/sanctuary");
            AssertImage(art.Icons[4], "Shared/Icons/Map/cache");
            BattleArtwork battle = Resources.Load<BattleArtwork>("BattleArtwork");
            AssertImage(battle.Resume, "UI/Shop/Icons/Game/play");
            Assert.That(battle.Potions, Has.Length.EqualTo(RunProgress.PotionNames.Length));
            string[] potions = { "Life", "Ammo", "ElixirWind", "ElixirWater", "ElixirEarth", "ElixirFire", "ElixirLightning" };
            for (int i = 0; i < potions.Length; i++)
            {
                AssertImage(battle.Potions[i], "Items/Potions/" + potions[i]);
            }
        }

        private static void AssertImage(Texture2D image, string name)
        {
            Assert.That(image, Is.Not.Null, name);
            Assert.That(AssetDatabase.GetAssetPath(image), Is.EqualTo($"Assets/Subcom/Art/{name}.png"));
        }
    }
}
