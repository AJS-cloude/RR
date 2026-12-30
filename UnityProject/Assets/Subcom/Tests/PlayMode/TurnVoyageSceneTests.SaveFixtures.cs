using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine;
using UnityEngine.TestTools;

namespace Subcom.Tests
{
    // format 1 저장의 고정 표본. 저장 구조를 바꾼 뒤에도 이 파일들의 값이 남아야 한다.
    // 표본은 저장 칸의 원문이며 다시 만들거나 고치지 않는다. format 2·3으로 바뀌는 값만 기대값에 적용한다.
    public sealed partial class TurnVoyageSceneTests
    {
        private static readonly string[] FixtureNames =
        {
            "port", "map", "shop", "claim", "carry", "carried", "rest", "event", "reward", "relic",
            "firstchoice", "result", "fever", "decided", "training"
        };

        private static string FixturePath(string name) =>
            Path.Combine(Application.dataPath, "Subcom/Tests/PlayMode/Fixtures/Format1", name + ".json");

        // 아래 형식은 format 1의 필드 이름을 고정해 둔 것이다. 현재 모델을 따라 바꾸지 않는다.
        [Serializable]
        private sealed class KeptRecord
        {
            public int format;
            public int speed;
            public bool calm;
            public string route;
            public string action;
            public string training;
        }

        [Serializable]
        private sealed class KeptDrill
        {
            public string fight;
        }

        [Serializable]
        private sealed class KeptItem
        {
            public int Code;
        }

        // 표본이 비어 있지 않은지 확인할 때만 읽는다. 보존 비교는 저장 원문의 모든 항목을 쓴다.
        [Serializable]
        private sealed class KeptContent
        {
            public int Phase;
            public bool TutorialDone;
            public int Coins;
            public int Materials;
            public int BestFloor;
            public int LastLoadout;
            public List<KeptItem> Inventory;
            public int[] Equipped;
            public int[] Levels;
            public List<KeptItem> Weapons;
            public List<KeptItem> PortGear;
            public List<KeptItem> Packs;
            public List<KeptItem> Carried;
        }

        [UnityTest]
        public IEnumerator Format1RecordKeepsWealthGearAndWeapons(
            [ValueSource(nameof(FixtureNames))] string name)
        {
            Assert.That(File.Exists(FixturePath(name)), Is.True, "표본 없음 " + name);
            string raw = File.ReadAllText(FixturePath(name));
            KeptRecord record = JsonUtility.FromJson<KeptRecord>(raw);
            Assert.That(record.format, Is.EqualTo(1));
            AssertFixtureContent(name, JsonUtility.FromJson<KeptContent>(record.route));

            PlayerPrefs.SetString(testKey + "0", raw);
            PlayerPrefs.DeleteKey(testKey + "1");
            PlayerPrefs.DeleteKey(testKey + "Format1");
            yield return LoadScene();

            Assert.That(Read("vReadOnly"), Is.False);
            Assert.That(PlayerPrefs.HasKey(testKey + "Rejected"), Is.False);
            Assert.That(PlayerPrefs.GetString(testKey + "Format1"), Is.EqualTo(raw), "이전 형식 원문 보존");
            Assert.That(Read("speed"), Is.EqualTo(record.speed));
            Assert.That(Read("fightCalm"), Is.EqualTo(record.calm));
            // 확정된 전투는 읽자마자 결과를 반영해 저장한다.
            if (name != "decided")
            {
                Assert.That(PlayerPrefs.GetString(testKey + "0"), Is.EqualTo(raw), "읽기만으로 다시 쓰지 않는다");
                Assert.That(PlayerPrefs.GetString(testKey + "1"), Is.Empty);
            }
            AssertFixtureState(name, record);
            string converted = JsonUtility.ToJson(Run);

            runner.enabled = false;
            Assert.That(Call("SaveGame"), Is.True);
            yield return LoadScene();
            AssertFixtureState(name, record);
            Assert.That(JsonUtility.ToJson(Run), Is.EqualTo(converted), "다시 읽어도 지급은 한 번");
            Assert.That(PlayerPrefs.GetString(testKey + "Format1"), Is.EqualTo(raw));
        }

        // 옛 조각 [4,0,9]의 합 13개는 보석 43개가 된다. 훈련과 첫 선택 표본은 조각이 없다.
        // 출항비는 2티어 소총(LastLoadout 72) 20, 시작 권총 0이다.
        [UnityTest]
        public IEnumerator Format2ActiveVoyageSettlesOnce()
        {
            var voyage = new Voyage { TutorialDone = true, Coins = 4 };
            Assert.That(voyage.Start(77), Is.True);
            voyage.Shards[0] = 7;
            Write("run", voyage);
            Assert.That(Call("SaveGame"), Is.True);
            string saved = PlayerPrefs.GetString(testKey + ((long)Read("generation") % 2));
            string raw = saved.Replace("\"format\":3", "\"format\":2");
            Assert.That(raw, Is.Not.EqualTo(saved));
            var control = JsonUtility.FromJson<Voyage>(JsonUtility.ToJson(voyage));
            Assert.That(control.Settle(false), Is.True);
            int expected = control.Coins + 23;

            runner.enabled = false;
            PlayerPrefs.SetString(testKey + "0", raw);
            PlayerPrefs.DeleteKey(testKey + "1");
            for (int launch = 0; launch < 3; launch++)
            {
                yield return LoadScene();
                Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result), "실행 " + launch);
                Assert.That(Run.Coins, Is.EqualTo(expected), "실행 " + launch);
                Assert.That(Run.UpdateNotice, Is.True, "확인 전에는 다시 보인다");
                Assert.That(PlayerPrefs.GetString(testKey + "Format2"), Is.EqualTo(raw), "이전 형식 원문 보존");
                runner.enabled = false;
                // 첫 실행은 저장하지 않고 닫아 같은 원문을 두 번 변환한다.
                if (launch == 1)
                {
                    Assert.That(Call("SaveGame"), Is.True);
                }
            }
        }

        // 전투 중이던 표본은 전투와 보상을 마친 뒤 정산한다. 그때까지 정산 대기가 저장된다.
        [UnityTest]
        public IEnumerator Format1FightFinishesThenSettlesOnce(
            [Values("reward", "relic", "firstchoice", "fever", "decided")] string name)
        {
            PlayerPrefs.SetString(testKey + "0", File.ReadAllText(FixturePath(name)));
            PlayerPrefs.DeleteKey(testKey + "1");
            yield return LoadScene();
            runner.enabled = false;
            if (name == "fever")
            {
                Battle.Won = true;
                Call("SettleBattle");
            }
            Assert.That(Run.UpdatePending, Is.True);
            Assert.That(Call("SaveGame"), Is.True);
            yield return LoadScene();
            runner.enabled = false;
            Assert.That(Run.UpdatePending, Is.True, "중간에 다시 열어도 대기");

            int coins = Run.Coins;
            coins += FinishRewards(Run);
            int fee = name == "firstchoice" ? 0 : 20;
            int expected = coins + Run.Earned + Run.MilestoneBonus + fee;
            Assert.That(Run.UpdatePending, Is.False);
            Assert.That(Run.Coins, Is.EqualTo(expected), "정산과 반환");
            Assert.That(Call("SaveGame"), Is.True);
            for (int launch = 0; launch < 2; launch++)
            {
                yield return LoadScene();
                runner.enabled = false;
                Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result));
                Assert.That(Run.UpdatePending, Is.False);
                Assert.That(Run.Coins, Is.EqualTo(expected), "반환 1회");
                Assert.That(Run.UpdateNotice, Is.True, "확인 전에는 다시 보인다");
                Assert.That(Run.UpdateRefund, Is.EqualTo(fee));
                Assert.That(Call("SaveGame"), Is.True);
            }
        }

        [UnityTest]
        public IEnumerator Format2FightContinuesThenSettlesOnce([Values(false, true)] bool defeat)
        {
            var voyage = new Voyage { TutorialDone = true, Coins = 25 };
            voyage.Registered[14 * 5] = true;
            Assert.That(voyage.Start(77, 0, 14), Is.True);
            voyage.Routes = new[] { StopKind.Normal };
            Assert.That(voyage.Enter(0), Is.True);
            Write("run", voyage);
            Call("BeginBattle");
            Assert.That(Call("SaveGame"), Is.True);
            string saved = PlayerPrefs.GetString(testKey + ((long)Read("generation") % 2));
            string raw = saved.Replace("\"format\":3", "\"format\":2");
            Assert.That(raw, Is.Not.EqualTo(saved));

            runner.enabled = false;
            PlayerPrefs.SetString(testKey + "0", raw);
            PlayerPrefs.DeleteKey(testKey + "1");
            for (int launch = 0; launch < 2; launch++)
            {
                yield return LoadScene();
                runner.enabled = false;
                Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Fight), "실행 " + launch);
                Assert.That(Battle, Is.Not.Null, "전투를 이어 한다");
                Assert.That(Run.UpdatePending, Is.True);
                Assert.That(Run.Coins, Is.EqualTo(5), "끝나기 전에는 돌려주지 않는다");
                Assert.That(Call("SaveGame"), Is.True);
            }

            if (defeat)
            {
                Battle.Hp = 0;
                Battle.Lost = true;
            }
            else
            {
                Battle.Won = true;
            }
            Call("SettleBattle");
            int coins = 5;
            if (!defeat)
            {
                Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Reward));
                // 화면의 보상 확정 경로는 정산 뒤 지급 결과로 넘어간다. 안내가 함께 남아야 한다.
                RewardPack pack = Run.Packs[0];
                pack.Items.Clear();
                pack.Relics.Clear();
                pack.Runes.Clear();
                coins += pack.Coins;
                Write("vPack", 0);
                Call("ConfirmPack");
                Assert.That(Leaf, Is.EqualTo("Payout"));
            }
            int expected = coins + Run.Earned + Run.MilestoneBonus + 20;
            Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result));
            Assert.That(Run.Defeated, Is.EqualTo(defeat));
            Assert.That(Run.Coins, Is.EqualTo(expected));
            Assert.That(Run.UpdateNotice, Is.True, "정산한 뒤에 안내");
            Assert.That(Run.UpdateRefund, Is.EqualTo(20));
            // 화면은 컴포넌트가 켜져 있어야 그려진다.
            runner.enabled = true;
            yield return WaitForButton(t => t == "확인");
            Assert.That(Actions.Count, Is.EqualTo(1), "지급 결과나 결과 화면의 버튼은 막는다");
            yield return Shoot(defeat ? "update-notice-defeat" : "update-notice-victory");

            // 확인 전에 다시 켜면 결과 화면 위에 또 뜬다.
            runner.enabled = false;
            Assert.That(Call("SaveGame"), Is.True);
            yield return LoadScene();
            yield return WaitForButton(t => t == "확인");
            MenuTap(new Vector2(5, 5));
            Assert.That(Run.UpdateNotice, Is.True, "창밖을 눌러도 닫히지 않는다");
            MenuTap(Actions.Find(a => a.title == "확인").area.center);
            Assert.That(Run.UpdateNotice, Is.False);

            runner.enabled = false;
            yield return LoadScene();
            yield return WaitForButton(t => true);
            Assert.That(Run.UpdateNotice, Is.False, "확인한 뒤에는 뜨지 않는다");
            Assert.That(Actions.Exists(a => a.title == "확인"), Is.False);
            Assert.That(Run.Coins, Is.EqualTo(expected), "반환 1회");
        }

        [UnityTest]
        public IEnumerator BackConfirmsUpdateNoticeOnce()
        {
            var voyage = new Voyage { TutorialDone = true, UpdateNotice = true, UpdateRefund = 20 };
            Write("run", voyage);
            Assert.That(Call("SaveGame"), Is.True);
            string unread = PlayerPrefs.GetString(testKey + ((long)Read("generation") % 2));
            yield return WaitForButton(t => t == "확인");
            Write("vTapLock", 0f);
            Invoke("VPressBack");
            Assert.That(voyage.UpdateNotice, Is.False);
            AssertJustLocked();
            string read = PlayerPrefs.GetString(testKey + ((long)Read("generation") % 2));
            var same = typeof(TurnVoyage).GetMethod("VSameRecord",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.That(same.Invoke(null, new object[] { unread, read }), Is.True, "확인 여부만 다르면 같은 기록");
            yield return LoadScene();
            Assert.That(Run.UpdateNotice, Is.False, "확인이 저장된다");
        }

        // 남은 보상을 끝까지 받고 묶음에서 받은 보석을 돌려준다.
        private static int FinishRewards(Voyage run)
        {
            int gems = 0;
            while (run.Phase != VoyagePhase.Result)
            {
                if (run.Phase == VoyagePhase.FirstChoice)
                {
                    Assert.That(run.ChooseFirst(0), Is.True);
                }
                else if (run.Phase == VoyagePhase.Reward)
                {
                    gems += run.Packs[0].Coins;
                    Assert.That(run.SelectPack(0), Is.True);
                }
                else if (run.Phase == VoyagePhase.Relic)
                {
                    Assert.That(run.ChooseRelic(-1), Is.True);
                }
                else
                {
                    Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Claim), "보상 뒤에는 정산 화면이다");
                    Assert.That(run.Pending.Kind == ProductKind.Equipment ? run.Accept(1) : run.Decline(), Is.True);
                }
            }
            return gems;
        }

        private void AssertFixtureState(string name, KeptRecord record)
        {
            Dictionary<string, object> expected = Upgraded(record.route);
            var now = (Dictionary<string, object>)ParseJson(JsonUtility.ToJson(Run));
            var before = JsonUtility.FromJson<Voyage>(record.route);
            int gems = name == "training" || name == "firstchoice" ? 0 : 43;
            bool open = before.Phase == VoyagePhase.Fight || before.Phase == VoyagePhase.FirstChoice ||
                before.Phase == VoyagePhase.Reward || before.Phase == VoyagePhase.Relic ||
                (before.Phase == VoyagePhase.Claim && before.Buying < 0);
            Assert.That(Battle != null, Is.EqualTo(name == "fever"));
            Assert.That(Run.Shards, Is.All.Zero);
            Assert.That(Run.UpdatePending, Is.EqualTo(open));
            if (name == "decided")
            {
                // 승리를 반영해 보상 화면이 된다. 소유물과 보석은 조각 환산 말고는 그대로다.
                Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Reward));
                Assert.That(Run.Coins, Is.EqualTo(before.Coins + gems));
                AssertOwned(expected, now);
            }
            else if (!before.Active || open)
            {
                expected["Coins"] = (before.Coins + gems).ToString();
                expected["Shards"] = now["Shards"];
                AssertKept(expected, now, "");
                if (name == "fever")
                {
                    object fight = ParseJson(record.action);
                    DropRetired(fight);
                    AssertKept(fight, ParseJson(JsonUtility.ToJson(Battle)), "battle");
                }
            }
            else
            {
                // 전투 밖의 항해는 바로 정산되므로 소유물만 원문과 비교한다.
                AssertOwned(expected, now);
                before.UpgradeGear();
                before.FitLimits();
                Assert.That(before.Settle(false), Is.True);
                Assert.That(Run.Phase, Is.EqualTo(VoyagePhase.Result));
                Assert.That(Run.Defeated, Is.False);
                Assert.That(Run.SettlementId, Is.EqualTo(Run.RunId));
                Assert.That(Run.BestFloor, Is.EqualTo(before.BestFloor));
                Assert.That(Run.Coins, Is.EqualTo(before.Coins + 20 + gems), "정산과 출항비 반환은 한 번");
            }
            if (name == "training")
            {
                // fight는 문자열 안의 JSON이라 글자로 비교하지 않고 꺼내서 항목별로 비교한다.
                string drill = (string)Read("vDrill");
                var flags = (Dictionary<string, object>)ParseJson(record.training);
                flags.Remove("fight");
                AssertKept(flags, ParseJson(drill), "training");
                string fight = JsonUtility.FromJson<KeptDrill>(record.training).fight;
                // 다시 저장하면 훈련 전투를 새 구조로 쓰므로 없어진 항목은 양쪽에서 뺀다.
                object expectedFight = ParseJson(fight);
                object keptFight = ParseJson(JsonUtility.FromJson<KeptDrill>(drill).fight);
                DropRetired(expectedFight);
                DropRetired(keptFight);
                AssertKept(expectedFight, keptFight, "drill");
                Call("BeginTraining");
                AssertKept(expectedFight, ParseJson(JsonUtility.ToJson(Battle)), "battle");
            }
        }

        private static void AssertOwned(Dictionary<string, object> expected, Dictionary<string, object> now)
        {
            foreach (string field in new[]
            {
                "Materials", "Inventory", "Equipped", "Levels", "Registered", "Direct", "PortGear"
            })
            {
                AssertKept(expected[field], now[field], field);
            }
        }

        // format 3에서 없어진 항목이다.
        private static void DropRetired(object value)
        {
            if (value is Dictionary<string, object> fields)
            {
                fields.Remove("Element");
                fields.Remove("StarterRoll");
                foreach (object child in fields.Values)
                {
                    DropRetired(child);
                }
            }
            else if (value is List<object> items)
            {
                foreach (object child in items)
                {
                    DropRetired(child);
                }
            }
        }

        // format 1의 값에 장비 5부위 변환과 없어진 항목 제거를 적용한 기대값. 그 밖의 항목은 원문 그대로다.
        private static Dictionary<string, object> Upgraded(string route)
        {
            var fields = (Dictionary<string, object>)ParseJson(route);
            DropRetired(fields);
            var levels = (List<object>)fields["Levels"];
            levels.Add(levels[0]);
            levels.Add(levels[0]);

            var equipped = (List<object>)fields["Equipped"];
            var inventory = (List<object>)fields["Inventory"];
            int chest = int.Parse((string)equipped[0]);
            object grade = null;
            if (chest >= 0)
            {
                grade = ((Dictionary<string, object>)inventory[chest])["Grade"];
            }
            else
            {
                // 착용이 없으면 보유한 방어구 중 가장 높은 등급을 따른다. 등급은 한 자리 숫자다.
                foreach (Dictionary<string, object> gear in inventory)
                {
                    if ((string)gear["Slot"] == "0" &&
                        (grade == null || string.CompareOrdinal((string)gear["Grade"], (string)grade) > 0))
                    {
                        grade = gear["Grade"];
                    }
                }
            }
            if (grade == null)
            {
                equipped.Add("-1");
                equipped.Add("-1");
            }
            else
            {
                foreach (string slot in new[] { "3", "4" })
                {
                    equipped.Add(inventory.Count.ToString());
                    inventory.Add(new Dictionary<string, object>
                    {
                        { "Slot", slot }, { "Grade", grade }, { "Options", new List<object>() },
                        { "Locked", new List<object>() }, { "Granted", "true" }
                    });
                }
            }

            Renumber((List<object>)fields["Stock"]);
            Renumber((List<object>)fields["Carried"]);
            foreach (Dictionary<string, object> pack in (List<object>)fields["Packs"])
            {
                Renumber((List<object>)pack["Items"]);
            }
            return fields;
        }

        // 장비 상품 번호는 부위 + 5 × 등급이 된다.
        private static void Renumber(List<object> items)
        {
            foreach (Dictionary<string, object> item in items)
            {
                if ((string)item["Kind"] != ((int)ProductKind.Equipment).ToString())
                {
                    continue;
                }
                var gear = (Dictionary<string, object>)item["Gear"];
                item["Code"] = (int.Parse((string)gear["Slot"]) + 5 * int.Parse((string)gear["Grade"])).ToString();
            }
        }

        // 표본의 모든 항목이 같은 이름과 값으로 남았는지 본다. 뒤에 항목이 늘어나는 것은 허용한다.
        private static void AssertKept(string expected, string actual) =>
            AssertKept(ParseJson(expected), ParseJson(actual), "");

        private static void AssertKept(object expected, object actual, string path)
        {
            if (expected is Dictionary<string, object> fields)
            {
                var now = (Dictionary<string, object>)actual;
                foreach (KeyValuePair<string, object> field in fields)
                {
                    Assert.That(now.ContainsKey(field.Key), Is.True, "사라진 항목 " + path + "." + field.Key);
                    AssertKept(field.Value, now[field.Key], path + "." + field.Key);
                }
                return;
            }
            if (expected is List<object> items)
            {
                var now = (List<object>)actual;
                Assert.That(now.Count, Is.EqualTo(items.Count), path);
                for (int i = 0; i < items.Count; i++)
                {
                    AssertKept(items[i], now[i], path + "[" + i + "]");
                }
                return;
            }
            Assert.That(actual, Is.EqualTo(expected), path);
        }

        private static object ParseJson(string json)
        {
            int at = 0;
            return ParseJson(json, ref at);
        }

        // JsonUtility가 공백 없이 쓴 문자열만 읽는다. 값은 원문 그대로의 글자로 비교한다.
        private static object ParseJson(string json, ref int at)
        {
            if (json[at] == '{')
            {
                var fields = new Dictionary<string, object>();
                at++;
                while (json[at] != '}')
                {
                    string key = (string)ParseJson(json, ref at);
                    at++;
                    fields.Add(key.Trim('"'), ParseJson(json, ref at));
                    at += json[at] == ',' ? 1 : 0;
                }
                at++;
                return fields;
            }
            if (json[at] == '[')
            {
                var items = new List<object>();
                at++;
                while (json[at] != ']')
                {
                    items.Add(ParseJson(json, ref at));
                    at += json[at] == ',' ? 1 : 0;
                }
                at++;
                return items;
            }
            int start = at;
            if (json[at] == '"')
            {
                for (at++; json[at] != '"'; at++)
                {
                    at += json[at] == '\\' ? 1 : 0;
                }
                at++;
            }
            else
            {
                while (at < json.Length && ",}]".IndexOf(json[at]) < 0)
                {
                    at++;
                }
            }
            return json.Substring(start, at - start);
        }

        // 표본이 비어 있으면 보존 비교가 뜻이 없으므로 내용을 먼저 확인한다.
        private static void AssertFixtureContent(string name, KeptContent kept)
        {
            if (name == "training" || name == "firstchoice")
            {
                Assert.That(kept.Coins, Is.EqualTo(12));
                Assert.That(kept.Materials, Is.EqualTo(5));
                Assert.That(kept.TutorialDone, Is.False);
                Assert.That(kept.Phase,
                    Is.EqualTo((int)(name == "training" ? VoyagePhase.Port : VoyagePhase.FirstChoice)));
                return;
            }

            Assert.That(kept.Phase, Is.EqualTo((int)FixturePhase(name)));
            Assert.That(kept.Materials, Is.EqualTo(97));
            Assert.That(kept.BestFloor, Is.GreaterThanOrEqualTo(22));
            Assert.That(kept.Inventory.Count, Is.EqualTo(4));
            Assert.That(kept.Equipped, Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(kept.Levels, Is.EqualTo(new[] { 7, 3, 12 }));
            Assert.That(kept.PortGear.Count, Is.EqualTo(3));
            if (name != "result")
            {
                Assert.That(kept.Weapons.Count, Is.EqualTo(name == "port" ? 0 : name == "claim" ? 6 :
                    name == "map" ? 2 : 1));
            }
            if (name != "port")
            {
                Assert.That(kept.LastLoadout, Is.EqualTo(14 * 5 + 1 + (int)Subcom.Realtime.Element.Water));
            }
            if (name == "reward" || name == "relic")
            {
                Assert.That(kept.Packs.Count, Is.GreaterThan(0));
            }
            if (name == "carried")
            {
                Assert.That(kept.Carried.Count, Is.EqualTo(2));
            }
        }

        private static VoyagePhase FixturePhase(string name)
        {
            switch (name)
            {
                case "port": return VoyagePhase.Port;
                case "shop": return VoyagePhase.Shop;
                case "claim": return VoyagePhase.Claim;
                case "carry": return VoyagePhase.Carry;
                case "rest": return VoyagePhase.Rest;
                case "event": return VoyagePhase.Event;
                case "reward": return VoyagePhase.Reward;
                case "relic": return VoyagePhase.Relic;
                case "result": return VoyagePhase.Result;
                case "fever":
                case "decided": return VoyagePhase.Fight;
                default: return VoyagePhase.Map;
            }
        }
    }
}
