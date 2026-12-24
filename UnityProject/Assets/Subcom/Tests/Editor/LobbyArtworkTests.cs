using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed class LobbyArtworkTests
    {
        [Test]
        public void StartupCoverUsesOriginalTitleArtwork()
        {
            RunArtwork art = Resources.Load<RunArtwork>("RunArtwork");
            Assert.That(art, Is.Not.Null);
            AssertGuid(art.Cover, "6b6a41cde67562c4ca701b0633f7f7a1", "cover");
            AssertGuid(art.CoverCrest, "8b1a0c090a25fa74eb2b41744e95c18c", "Crest");
            AssertGuid(art.CoverTitle, "ba0cbc59c3592044f8ed95d7d46eb646", "룬의 항로");
            AssertGuid(art.CoverEnglishTitle, "502a57589e1c44f4dbecd874dec1e9a0", "Rune Voyage");
            AssertGuid(art.CoverTagline, "b73fa045f967795488c3dbe76455fcbb", "다섯 원소로 여는 모험");
            AssertGuid(art.CoverStart, "de2833ca66cb7fd46b1771e2b4a694a5", "시작하기");
        }

        [Test]
        public void MainAndEquipmentUseDistinctOriginalBackgrounds()
        {
            RunArtwork art = Resources.Load<RunArtwork>("RunArtwork");
            Assert.That(art, Is.Not.Null);
            AssertGuid(art.Lobby, "593ce9b94df352e6960587a01d100d9b", "SkyHarbor");
            AssertGuid(art.EquipmentPort, "fc1a1881300fc57498d41fad0d22c88c", "Port");
            AssertGuid(art.Engineer, "07d565bfa55ed4f4880b0250d05a06f9", "BreathingBase");
        }

        [Test]
        public void SkiesFollowFloorSections()
        {
            RunArtwork art = Resources.Load<RunArtwork>("RunArtwork");
            Assert.That(art.Skies, Has.Length.EqualTo(3));
            AssertGuid(art.Skies[0], "65a6d22f0203a7e03cfef2c814267748", "CloudIsles");
            AssertGuid(art.Skies[1], "530717eedd309427b5ae4c957a6f742d", "StormBelt");
            AssertGuid(art.Skies[2], "4858b3e17d421b36f200ee229af69f75", "StarHeights");
            AssertGuid(art.GemRelaunch, "f01fab67c86a38e18e26c612ab660902", "GemRelaunch");
        }

        [Test]
        public void BreathingUsesOriginalFullBodyPosesInOrder()
        {
            RunArtwork art = Resources.Load<RunArtwork>("RunArtwork");
            // V5.2 원화 0737~0741은 02가 빠진 다섯 자세입니다.
            const string pose01 = "5fbdaae90ed4b0c4996772d1faa3e5ac";
            const string pose03 = "ba4b826fee975454699188af7c094edb";
            const string pose04 = "76682a804b030c346913704c3d4ce3da";
            const string pose05 = "4b212efd704a5da4284076b55de551a3";
            const string pose06 = "f02a949e6fcf5f144a0cace4f9214c9f";
            string[] sequence = { pose01, pose01, pose03, pose04, pose05, pose06, pose05, pose04, pose03, pose01 };
            Assert.That(art.Breathing, Has.Length.EqualTo(sequence.Length));
            for (int frame = 0; frame < sequence.Length; frame++)
            {
                AssertGuid(art.Breathing[frame], sequence[frame], $"Breathing[{frame}]");
            }
        }

        [Test]
        public void BreathingHoldsPeakForThreeFramesAndRepeatsEvery3200Milliseconds()
        {
            int[] lifts = { 0, 0, 1, 2, 3, 3, 3, 2, 1, 0 };
            for (int frame = 0; frame < lifts.Length; frame++)
            {
                double start = frame * .32d;
                Assert.That(RunArtwork.BreathingFrame(start), Is.EqualTo(frame), $"시작 {frame}");
                Assert.That(RunArtwork.BreathingFrame(start + .319d), Is.EqualTo(frame), $"유지 {frame}");
                Assert.That(RunArtwork.BreathingLift(frame), Is.EqualTo(lifts[frame]), $"높이 {frame}");
                Assert.That(RunArtwork.BreathingFrame(3.2d + start + .16d), Is.EqualTo(frame), $"반복 {frame}");
            }
            Assert.That(RunArtwork.BreathingFrame(3.2d), Is.Zero);
        }

        [Test]
        public void JacketLayersUseTierOrderAndSeparateTierThreeBack()
        {
            RunArtwork art = Resources.Load<RunArtwork>("RunArtwork");
            Assert.That(art.Jackets, Has.Length.EqualTo(3));
            AssertGuid(art.Jackets[0], "26f99fe68fdae4f429cbc50fb5642c29", "Body_T1");
            AssertGuid(art.Jackets[1], "356ef939149e22948ba2313e7585d008", "Body_T2");
            AssertGuid(art.Jackets[2], "3ee4f7710c0e840459760e7444a21132", "Body_T3");
            AssertGuid(art.JacketBack, "a85cab1d3019d7e4e8fedbaed075af25", "Body_T3_Back");
        }

        private static void AssertGuid(Texture2D texture, string expected, string label)
        {
            Assert.That(texture, Is.Not.Null, label);
            string path = AssetDatabase.GetAssetPath(texture);
            Assert.That(AssetDatabase.AssetPathToGUID(path), Is.EqualTo(expected), label);
        }
    }
}
