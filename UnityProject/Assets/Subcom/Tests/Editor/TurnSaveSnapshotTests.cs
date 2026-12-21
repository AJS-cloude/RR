using System;
using System.Reflection;
using NUnit.Framework;
using Subcom.Realtime;
using Subcom.Turns;
using UnityEngine;

namespace Subcom.Tests
{
    /// <summary>흐름도 09 / 스토리보드 H12: 저장된 전투의 판이 유효해야 복원 후보가 된다.</summary>
    public sealed class TurnSaveSnapshotTests
    {
        [Serializable]
        private sealed class SaveRecord
        {
            public int format = 1;
            public long revision;
            public int speed = 1;
            public string route;
            public string action;
        }

        private static bool CanRestore(string json)
        {
            MethodInfo read = typeof(TurnVoyage).GetMethod("VTryRead",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(read, Is.Not.Null);
            object[] args = { json, null, null };
            return (bool)read.Invoke(null, args);
        }

        private static string Save(Voyage route, TurnBattle fight, long revision)
        {
            return JsonUtility.ToJson(new SaveRecord
            {
                revision = revision,
                route = JsonUtility.ToJson(route),
                action = fight == null ? "" : JsonUtility.ToJson(fight)
            });
        }

        [Test]
        public void CompleteFightSnapshotIsAccepted()
        {
            var route = new Voyage();
            Assert.That(route.Start(1219), Is.True);
            Assert.That(route.Phase, Is.EqualTo(VoyagePhase.Fight));
            var start = route.Weapons[0];
            TurnBattle fight = TurnBattle.Create(9, route.Difficulty, route.Floor,
                TurnFight.Normal, route.Hp, route.MaxHp,
                new[] { new TurnWeapon(start.Code, start.Element, start.Charge) },
                route.Potions, route.Fever, tutorial: true);
            Assert.That(fight.IsValid(), Is.True, "the baseline fight must be a valid checkpoint");

            Assert.That(CanRestore(Save(route, fight, 1)), Is.True);
            Assert.That(CanRestore(Save(route, null, 2)), Is.False,
                "a newer route without its fight must not hide an older intact slot");

            fight.Floor++;
            Assert.That(CanRestore(Save(route, fight, 3)), Is.False,
                "a fight from a different floor must not replace the current fight");
        }

        [Test]
        public void PortSnapshotDoesNotRequireFightData()
        {
            var route = new Voyage();
            Assert.That(route.IsValid(), Is.True);
            Assert.That(CanRestore(Save(route, null, 1)), Is.True);
        }
    }
}
