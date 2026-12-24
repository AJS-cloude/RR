using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        [UnityTest]
        public IEnumerator SkyChangesAtEachSection()
        {
            MethodInfo sky = typeof(TurnVoyage).GetMethod("VSky", Hidden);
            (int floor, string name)[] cases =
            {
                (0, "CloudIsles"), (1, "CloudIsles"), (10, "CloudIsles"), (11, "StormBelt"), (20, "StormBelt"),
                (21, "StarHeights"), (30, "StarHeights"), (31, "StarHeights")
            };
            foreach ((int floor, string name) in cases)
            {
                var texture = (Texture2D)sky.Invoke(runner, new object[] { floor });
                Assert.That(texture.name, Is.EqualTo(name), floor + "층");
            }
            Show("Tutorial");
            yield return Shoot("sky_first");
            Voyage voyage = UseVoyage(false);
            foreach (StoryTip tip in System.Enum.GetValues(typeof(StoryTip)))
            {
                voyage.MarkSeen(tip);
            }
            Show("AfterFirst");
            yield return Shoot("sky_result");
            voyage.Phase = VoyagePhase.Port;
            Show("Main");
            yield return Shoot("sky_port");
            voyage.Phase = VoyagePhase.Map;
            foreach (int floor in new[] { 1, 11, 21 })
            {
                voyage.Floor = floor;
                Show("Main");
                yield return Shoot("sky_map" + floor);
            }
            Call("MapShowAll");
            yield return Shoot("sky_mapall");
            voyage.Phase = VoyagePhase.Event;
            Show("Main");
            yield return Shoot("sky_event");
        }

        [UnityTest]
        public IEnumerator DeckKeepsChosenFaceThroughAttackAndTurns()
        {
            Call("OpenDeck");
            yield return WaitForScene("GyuruDeck");
            var deck = Object.FindAnyObjectByType<GyuruDeck>();
            foreach (string face in new[] { "Focus", "Laugh", "Surprise" })
            {
                DeckCall(deck, "ChangeExpression");
                Assert.That(DeckValue(deck, "expression").ToString(), Is.EqualTo(face));
                yield return Shoot("face_" + face);
                DeckCall(deck, "PreviewAttack");
                Assert.That(DeckValue(deck, "expression").ToString(), Is.EqualTo(face), "공격 중");
                yield return Shoot("face_attack_" + face);
                float limit = Time.realtimeSinceStartup + 5;
                while ((bool)DeckValue(deck, "attacking") && Time.realtimeSinceStartup < limit)
                {
                    yield return null;
                }
                Assert.That(DeckValue(deck, "attacking"), Is.False);
                Assert.That(DeckValue(deck, "expression").ToString(), Is.EqualTo(face), "공격 뒤");
            }
            for (int i = 0; i < 4; i++)
            {
                DeckCall(deck, "Turn");
            }
            Assert.That(DeckValue(deck, "expression").ToString(), Is.EqualTo("Surprise"), "한 바퀴 돌아온 뒤");
            DeckCall(deck, "CloseDeck");
            yield return WaitForScene("TurnVoyage");
            runner = Object.FindAnyObjectByType<TurnVoyage>();
        }
    }
}
