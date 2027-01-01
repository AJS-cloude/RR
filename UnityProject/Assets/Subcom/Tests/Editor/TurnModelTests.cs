using NUnit.Framework;
using Subcom.Realtime;
using Subcom.Turns;
using UnityEngine;

namespace Subcom.Tests
{
    /// <summary>턴제 모델을 실제 저장에 쓰는 JsonUtility로 왕복한다. 규칙별 사례는 tools/TurnChecks가 맡는다.</summary>
    public sealed partial class TurnModelTests
    {
        private static TurnBattle NewBattle(int seed, int difficulty, TurnFight kind = TurnFight.Normal, bool tutorial = false)
        {
            TurnWeapon[] weapons = { new TurnWeapon(2), new TurnWeapon(12) };
            return TurnBattle.Create(seed, difficulty, 3, kind, 100, 100, weapons, new[] { 0, -1, 4 }, 0, tutorial);
        }

        private static TurnBattle Reload(TurnBattle battle)
        {
            string saved = JsonUtility.ToJson(battle);
            TurnBattle copy = JsonUtility.FromJson<TurnBattle>(saved);
            Assert.That(copy.IsValid(), Is.True, "복원한 전투가 유효해야 한다");
            Assert.That(JsonUtility.ToJson(copy), Is.EqualTo(saved));
            return copy;
        }

        // 확인창과 첫 항해 유도를 포함해 다음에 가능한 입력 하나를 넣는다.
        private static void Act(TurnBattle battle)
        {
            if (battle.TutorialStep == 0)
            {
                Assert.That(battle.Select(0), Is.True);
            }
            else if (battle.FeverPrompt)
            {
                Assert.That(battle.EndTurn(), Is.True);
            }
            else
            {
                Assert.That(battle.Swap(battle.HintA, battle.HintB), Is.True);
            }
        }

        private static Voyage Reload(Voyage run)
        {
            Assert.That(run.IsValid(), Is.True, "저장 전 " + run.Phase);
            string saved = JsonUtility.ToJson(run);
            Voyage copy = JsonUtility.FromJson<Voyage>(saved);
            Assert.That(copy.IsValid(), Is.True, "저장 후 " + run.Phase);
            Assert.That(JsonUtility.ToJson(copy), Is.EqualTo(saved));
            return copy;
        }

        [Test]
        public void RecordSavedMidTutorialBeforeStoryFieldsStillLoads()
        {
            Voyage run = new Voyage();
            Assert.That(run.Start(1219), Is.True);
            // 새 항목이 생기기 전의 저장 모양으로 만든다.
            string saved = System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(run),
                "\"SeenTips\":0,?", "").Replace(",}", "}");
            Assert.That(saved, Does.Not.Contain("SeenTips"));
            Voyage old = JsonUtility.FromJson<Voyage>(saved);
            Assert.That(old.IsValid(), Is.True);
            Assert.That(old.Win() && old.ChooseFirst(0), Is.True);
        }

        // 속성 칸이 어디든 켜진 이전 기록은 보유로 읽고, 없는 항목(속성)은 무시한다.
        [Test]
        public void ElementRecordConvertsOnce()
        {
            Voyage old = JsonUtility.FromJson<Voyage>("{\"TutorialDone\":true,\"Coins\":4,\"StarterRoll\":2," +
                "\"Shards\":[0,0,5,0,0,0,0,0,0,0,2,0]}");
            old.Registered[14 * 5 + 3] = true;
            Assert.That(old.IsValid(), Is.True);
            Assert.That(old.Owns(14), Is.True);
            old.RetireElements();
            Assert.That(old.Coins, Is.EqualTo(27), "조각 7개는 보석 23개");
            string converted = JsonUtility.ToJson(old);
            old.RetireElements();
            Assert.That(JsonUtility.ToJson(old), Is.EqualTo(converted), "두 번 바꿔도 같다");
            Assert.That(Reload(old).Owns(14), Is.True);
        }

        // 룬 항목이 없는 기록은 빈 룬과 기본 칸으로 읽는다.
        [Test]
        public void RecordWithoutRunesGetsBaseSockets()
        {
            Voyage run = new Voyage { TutorialDone = true };
            Assert.That(run.Start(1219), Is.True);
            string saved = System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(run),
                "\"(Pouch|Sockets)\":\\{[^{}]*\\},?|\"WeaponSockets\":0,?", "").Replace(",}", "}");
            Assert.That(saved, Does.Not.Contain("Sockets"));
            Assert.That(saved, Does.Not.Contain("Pouch"));
            Voyage old = JsonUtility.FromJson<Voyage>(saved);
            old.FitLimits();
            Assert.That(old.IsValid(), Is.True);
            Assert.That(old.Weapons[0].Sockets.Ids.Length, Is.EqualTo(RuneRules.StartPistolSockets));
            Assert.That(old.Pouch.Runes, Is.Empty);
            Reload(old);
        }

        [Test]
        public void RunesSurviveVoyageAndBattleSaves()
        {
            Voyage run = new Voyage { TutorialDone = true };
            Rune rune = run.Pouch.Gain(Element.Water, 2, false);
            Assert.That(run.SetStartRune(2, 0, rune.Id) && run.Start(1219), Is.True);
            Voyage copy = Reload(run);
            Assert.That(copy.Weapons[0].Sockets.Ids[0], Is.EqualTo(rune.Id));

            TurnBattle battle = TurnBattle.Create(1219, 0, 1, TurnFight.Normal, copy.Hp, copy.MaxHp,
                copy.BattleWeapons(), copy.Potions, 0, false, copy.BattleBonuses());
            TurnBattle restored = Reload(battle);
            Assert.That(restored.Weapons[0].Main, Is.EqualTo(Element.Water));
            Assert.That(restored.Weapons[0].Extra[(int)Element.Water], Is.EqualTo(8));
        }

        // S5: 보스 룬의 선택 대기, 첫 통과 룬, 항구 상점의 오늘 룬을 단계마다 저장했다 읽어도 한 번만 받는다.
        [Test]
        public void RuneSourcesSurviveSavesAtEveryStep()
        {
            Voyage run = new Voyage { TutorialDone = true, Coins = 100 };
            Assert.That(run.Start(1219), Is.True);
            run.Phase = VoyagePhase.Fight;
            run.Stop = StopKind.Boss;
            run.Floor = run.Reached = Voyage.SectionFloors;
            Assert.That(run.Win(), Is.True);
            Assert.That(run.Packs[0].Runes[0].RuneOther, Is.GreaterThan(0), "보스는 둘 중 하나");
            int other = run.Packs[0].Runes[0].RuneOther - 1;

            run = Reload(run);
            Assert.That(run.SelectPack(0), Is.True);
            run = Reload(run);
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Relic));
            Assert.That(run.ChooseRelic(-1), Is.True);
            run = Reload(run);
            Assert.That(run.Pending.RuneOther, Is.EqualTo(other + 1), "원소 선택 대기가 남는다");
            Assert.That(run.Accept(1) && !run.Accept(1), Is.True);
            run = Reload(run);
            Assert.That(run.Pouch.Runes.Count, Is.EqualTo(1));
            Assert.That(RuneRules.Code(run.Pouch.Runes[0].Element, run.Pouch.Runes[0].Tier), Is.EqualTo(other));
            Assert.That(run.Pouch.Runes[0].Place, Is.EqualTo(RunePlace.Bag));

            Assert.That(run.Settle(false), Is.True);
            run = Reload(run);
            Assert.That(run.MilestoneRunes.Count, Is.EqualTo(1), "10층 첫 통과 룬");
            Assert.That(run.Pouch.Count(RunePlace.Storage), Is.EqualTo(2));

            Assert.That(run.Home() && run.OpenPortShop(100), Is.True);
            run = Reload(run);
            int left = run.Coins - Voyage.PortRunePrice(run.PortRune - 1);
            Assert.That(run.BuyPortRune(run.PortStockId, 0), Is.True);
            run = Reload(run);
            Assert.That(run.PortRunesBought, Is.EqualTo(1), "산 개수가 남는다");
            Assert.That(run.BuyPortRune(run.PortStockId, 0), Is.False, "같은 요청은 한 번");
            Assert.That(run.Coins, Is.EqualTo(left));
            Assert.That(run.Pouch.Count(RunePlace.Storage), Is.EqualTo(3));
        }

        // S5: 첫 항해의 시작 룬 둘과 세 번째를 고를 권리가 저장에 남는다.
        [Test]
        public void StarterRunesSurviveSave()
        {
            Voyage run = new Voyage();
            Assert.That(run.Start(9) && run.Win() && run.ChooseFirst(10), Is.True);
            run = Reload(run);
            Assert.That(run.StarterRunePending, Is.True);
            Assert.That(run.Pouch.Count(RunePlace.Storage), Is.EqualTo(2));
        }

        [Test]
        public void TrainingCannotBeLostAndEndsWithFever()
        {
            TurnBattle b = TurnBattle.CreateTraining(100);
            Assert.That(b.Select(0), Is.True);
            for (int i = 0; i < 3; i++)
            {
                Assert.That(b.Swap(b.HintA, b.HintB), Is.True, "안내한 교환 " + i);
            }
            Assert.That(b.Finished, Is.False);
            Assert.That(b.Turn, Is.EqualTo(2));
            Assert.That(b.CanFever, Is.True, "적 차례 뒤에 게이지를 채운다");
            Assert.That(b.InFever, Is.False);
            Assert.That(b.Tick(30), Is.False, "버튼을 누르기 전에는 시간이 흐르지 않는다");

            Assert.That(b.StartFever(), Is.True);
            Assert.That(b.Tick(30), Is.True);
            Assert.That(b.Finished, Is.False);
            Assert.That(b.CanFever, Is.True, "아무것도 맞추지 않았으면 다시 채운다");

            Assert.That(b.StartFever() && b.Swap(b.HintA, b.HintB), Is.True);
            Assert.That(b.Finished, Is.False, "쌓는 동안에는 끝나지 않는다");
            b.Tick(30);
            Assert.That(b.Won, Is.True, "일괄 공격으로 끝난다");

            TurnBattle weak = TurnBattle.CreateTraining(100);
            weak.SkipTutorial();
            weak.Hp = 1;
            for (int i = 0; i < 12; i++)
            {
                weak.EndTurn();
            }
            Assert.That(weak.Lost, Is.False);
            Assert.That(weak.Hp, Is.EqualTo(1));
        }

        [Test]
        public void TrainingIsOnlyForARecordThatNeverFinishedTheTutorial()
        {
            Voyage run = new Voyage();
            Assert.That(run.NeedsTraining, Is.True);
            run.Trained = true;
            Assert.That(run.NeedsTraining, Is.False);

            // 훈련 항목이 없던 저장은 안내를 마쳤으면 훈련을 보지 않는다.
            run.Trained = false;
            run.TutorialDone = true;
            string saved = System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(run),
                "\"Trained\":false,?", "").Replace(",}", "}");
            Assert.That(saved, Does.Not.Contain("Trained"));
            Assert.That(JsonUtility.FromJson<Voyage>(saved).NeedsTraining, Is.False);
        }

        [Test]
        public void StoryDataCoversEveryScreenLine()
        {
            // 열쇠마다 화면이 읽는 줄 수가 정해져 있다.
            var counts = new (string key, int lines)[]
            {
                ("port.title", 1), ("port.new", 1), ("port.ready", 1), ("port.card", 4), ("first.intro", 1),
                ("first.retry", 1), ("first.weapon", 1), ("first.flow", 3), ("first.runes", 5), ("first.shapes", 2), ("tip.aim", 2),
                ("tip.map", 2), ("speaker.gyuru", 1), ("speaker.shop", 1), ("map.floor11", 1), ("map.floor21", 1),
                ("boss.win", 3),
                ("fight.finish", 2), ("fight.brightOnly", 1),
                ("guide.start", 2), ("guide.pick", 2), ("guide.pack", 2), ("guide.route", 2), ("pick.ready", 1),
                ("fight.target", 2), ("fight.water", 2), ("fight.wind", 2), ("fight.free", 2), ("fight.after", 2),
                ("fight.hintOnly", 1), ("fight.needTarget", 1), ("fight.noMatch", 1), ("pick.text", 1),
                ("equipped.text", 1), ("tip.shop", 2), ("tip.rest", 2), ("tip.gate", 2), ("tip.event", 2),
                ("tip.relic", 2), ("tip.potion", 2), ("tip.fever", 2), ("tip.fever.prompt", 1), ("tip.heavy", 2),
                ("tip.skill", 2), ("tip.empty", 2), ("tip.full", 2), ("tip.shuffle", 2), ("tip.elite", 2),
                ("tip.special", 2), ("tip.debuff", 2), ("tip.phase", 2), ("tip.lose", 2), ("tip.clear", 2),
                ("tip.bomb", 2), ("tip.immune", 2), ("tip.storm", 2),
                ("fight.runes", 2), ("fight.intent", 2), ("fight.end", 2), ("fight.island", 2), ("fight.fever", 2),
                ("help.basics", 3), ("help.shape", 3), ("help.fever", 2),
                ("event.title", 7), ("event.text", 7), ("event.action", 7), ("event.pass", 1)
            };
            foreach ((string key, int lines) in counts)
            {
                Assert.That(StoryBook.Lines(key).Length, Is.EqualTo(lines), key);
                foreach (string text in StoryBook.Lines(key))
                {
                    // 화면 글자는 자동 줄바꿈을 하지 않는 곳이 있다. 실제 잘림은 화면에서 확인한다.
                    foreach (string row in text.Split('\n'))
                    {
                        Assert.That(row.Length, Is.InRange(1, 34), key + ": " + row);
                    }
                }
            }
            // FEVER 초 자리표시자는 화면이 값을 채우는 줄에만 둔다. 다른 줄에 옮기면 원문이 그대로 보인다.
            Assert.That(StoryBook.Line("tip.fever", 1), Does.Contain("{0}"));
            foreach (string text in new[]
                { StoryBook.Line("tip.fever"), StoryBook.Line("tip.fever.prompt"),
                  StoryBook.Line("fight.fever"), StoryBook.Line("fight.fever", 1) })
            {
                Assert.That(text, Does.Not.Contain("{0}"));
            }
            for (int floor = 1; floor <= Voyage.FinalFloor; floor++)
            {
                Assert.That(StoryBook.Region(floor), Is.Not.Empty, floor + "층");
            }
        }

        [Test]
        public void FirstVoyageSurvivesSaveAtEveryStep()
        {
            Voyage run = Reload(new Voyage());
            Assert.That(run.Start(1219, 0, 0), Is.False, "첫 항해는 시작 권총만");
            Assert.That(run.Start(1219), Is.True);
            run = Reload(run);
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Fight));
            Assert.That(run.Win(), Is.True);
            run = Reload(run);
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.FirstChoice));
            Assert.That(run.ChooseFirst(10), Is.True);
            run = Reload(run);
            Assert.That(run.TutorialDone && run.Owns(10) && run.Weapons.Count == 2, Is.True);
            Assert.That(run.SelectPack(0), Is.True);
            run = Reload(run);
            // 첫 묶음에 포션이 있으면 빈 칸에 바로 들어가므로 지도까지 이어진다.
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Map));
            int coins = run.Coins;
            int expected = run.Conversion(false) + run.Performance;
            Assert.That(run.Settle(false), Is.True);
            run = Reload(run);
            Assert.That(run.Coins, Is.EqualTo(coins + expected));
            Assert.That(run.Settle(false), Is.False, "정산은 항해당 한 번");
            Assert.That(run.Home(), Is.True);
            run = Reload(run);
            Assert.That(run.Phase == VoyagePhase.Port && run.TutorialDone && run.Coins == coins + expected, Is.True);
        }

        [Test]
        public void NextDifficultyOpensOnlyAfterFinishingTheVoyage()
        {
            Voyage run = new Voyage { TutorialDone = true };
            Assert.That(run.Start(5, 1), Is.False, "잠긴 난이도로는 출항할 수 없다");
            Assert.That(run.Start(5), Is.True);
            run.Floor = run.Reached = run.CompletedFloor = 10;
            Assert.That(run.Settle(false), Is.True);
            Assert.That(run.UnlockedDifficulty, Is.EqualTo(0), "중간에 끝낸 항해");
            Assert.That(run.Home() && run.Start(5), Is.True);
            run.Floor = run.Reached = run.CompletedFloor = Voyage.FinalFloor;
            Assert.That(run.Settle(false), Is.True);
            Assert.That(run.UnlockedDifficulty, Is.EqualTo(1));
            run = Reload(run);
            Assert.That(run.OpenedDifficulty, Is.True, "저장 뒤에도 안내할 수 있다");

            Assert.That(run.Home() && run.Start(5), Is.True);
            Assert.That(run.OpenedDifficulty, Is.False, "다음 출항에서 지운다");
            run.Floor = run.Reached = run.CompletedFloor = Voyage.FinalFloor;
            Assert.That(run.Settle(false), Is.True);
            Assert.That(run.Cleared, Is.True);
            Assert.That(run.OpenedDifficulty, Is.False, "재완주는 새 해금이 아니다");

            string old = JsonUtility.ToJson(run).Replace("\"OpenedDifficulty\":", "\"Removed\":");
            Voyage copy = JsonUtility.FromJson<Voyage>(old);
            Assert.That(copy.IsValid() && !copy.OpenedDifficulty, Is.True, "이전 저장");
        }

        // 새 필드가 없는 저장은 마지막 항해의 층과 완주만 읽고 다음 출항 전에 옮긴다.
        [TestCase(17, false)]
        [TestCase(30, true)]
        public void OldSaveKeepsLastVoyageRecordThroughNextStart(int floor, bool cleared)
        {
            Voyage run = new Voyage { TutorialDone = true, UnlockedDifficulty = 2 };
            Assert.That(run.Start(5), Is.True);
            run.Floor = run.Reached = run.CompletedFloor = floor;
            Assert.That(run.Settle(false), Is.True);
            string old = System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(run),
                "\"(DifficultyBest|DifficultyClears)\":", "\"Removed\":");
            run = JsonUtility.FromJson<Voyage>(old);
            run.FitLimits();
            Assert.That(run.IsValid(), Is.True);

            Assert.That(run.Home() && run.Start(6, 1), Is.True);
            run = Reload(run);

            Assert.That(run.BestReach(0), Is.EqualTo(floor));
            Assert.That(run.ClearedAt(0), Is.EqualTo(cleared));
            Assert.That(run.ClearedAt(1), Is.False);
            Assert.That(run.BestReach(1), Is.EqualTo(0));
        }

        [Test]
        public void OnlyRegisteredWeaponsAreOwned()
        {
            Voyage run = new Voyage();
            for (int code = 0; code < 36; code++)
            {
                Assert.That(run.Owns(code), Is.EqualTo(code == 2), "장비 " + code);
            }
        }

        [Test]
        public void SectionMapMatchesTheStopsOffered()
        {
            Voyage run = new Voyage { TutorialDone = true };
            Assert.That(run.Start(77), Is.True);
            string[] shown = new string[11];
            for (int floor = 1; floor <= 10; floor++)
            {
                shown[floor] = string.Join(",", run.MapStops(floor));
            }
            for (int floor = 1; floor <= 10; floor++)
            {
                run = Reload(run);
                // 선택지는 그 층 전체가 아니라 현재 칸에서 이어지는 칸(최대 2곳)이다.
                string[] row = shown[floor].Split(',');
                int[] next = run.NextNodes();
                Assert.That(next.Length, Is.InRange(1, 2), floor + "층");
                Assert.That(run.Routes.Length, Is.EqualTo(next.Length), floor + "층");
                for (int i = 0; i < next.Length; i++)
                {
                    Assert.That(run.Routes[i].ToString(), Is.EqualTo(row[next[i]]), floor + "층");
                }
                if (floor == 10)
                {
                    Assert.That(run.Enter(0) && run.Phase == VoyagePhase.Rest, Is.True, "보스 앞 휴식");
                    Assert.That(run.Rest(false), Is.True);
                }
                int node = run.NextNodes()[run.Routes.Length - 1];
                StopKind chosen = run.Routes[run.Routes.Length - 1];
                Assert.That(run.Enter(run.Routes.Length - 1), Is.True);
                Assert.That(run.Stop, Is.EqualTo(chosen));
                Assert.That(run.Step(floor), Is.EqualTo(node));
                Leave(run);
            }
            Assert.That(run.NextFloor, Is.EqualTo(11));
            Assert.That(run.Routes, Is.EqualTo(Voyage.Chart(77, 11).Stops[0]));
        }

        [Test]
        public void SaveWithoutStepsKeepsOfferedStops()
        {
            Voyage run = new Voyage { TutorialDone = true };
            Assert.That(run.Start(77), Is.True);
            run.Routes = new[] { StopKind.Normal, StopKind.Rest, StopKind.Shop };
            // 필드 순서와 무관하게 Steps가 없는 저장을 만든다.
            string old = JsonUtility.ToJson(run).Replace("\"Steps\":", "\"Removed\":");
            Assert.That(old.Contains("Steps"), Is.False);
            Voyage copy = JsonUtility.FromJson<Voyage>(old);
            Assert.That(copy.IsValid(), Is.True);
            Assert.That(copy.Routes, Is.EqualTo(run.Routes));
            Assert.That(copy.Enter(2), Is.True);
            Assert.That(copy.Stop, Is.EqualTo(StopKind.Shop));
        }

        // 2026-12-23 사용자 결정: 보스 앞에서는 층에 넣지 않는 휴식을 반드시 거친다.
        private static Voyage BeforeBossMap(int boss)
        {
            Voyage run = new Voyage { TutorialDone = true };
            Assert.That(run.Start(77), Is.True);
            run.Floor = run.Reached = run.CompletedFloor = boss - 1;
            run.Routes = new[] { StopKind.Boss };
            run.Hp = 30;
            return run;
        }

        [TestCase(10)]
        [TestCase(20)]
        [TestCase(30)]
        public void BossIsEnteredOnlyAfterResting(int boss)
        {
            Voyage run = BeforeBossMap(boss);
            Assert.That(run.Enter(0), Is.True);
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Rest));
            Assert.That(run.Floor, Is.EqualTo(boss - 1), "휴식은 층에 넣지 않는다");
            Assert.That(run.Reached, Is.EqualTo(boss - 1));
            Assert.That(run.Hp, Is.EqualTo(50), "도착 회복");
            run = Reload(run);
            Assert.That(run.Hp, Is.EqualTo(50), "재접속으로 다시 회복하지 않는다");
            Assert.That(run.Rest(false), Is.True);
            run = Reload(run);
            Assert.That(run.NextFloor, Is.EqualTo(boss));
            Assert.That(run.Routes, Is.EqualTo(new[] { StopKind.Boss }));
            Assert.That(run.Enter(0), Is.True);
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Fight));
            Assert.That(run.Floor, Is.EqualTo(boss));
            Assert.That(run.Stop, Is.EqualTo(StopKind.Boss));
            Assert.That(Voyage.FinalFloor, Is.EqualTo(30));
        }

        // 9층이 전투였을 때와 상점처럼 완료 층이 남지 않는 거래였을 때를 모두 확인한다.
        [TestCase(9)]
        [TestCase(8)]
        public void ReturningFromBossFightDoesNotRestAgain(int completed)
        {
            Voyage run = BeforeBossMap(10);
            run.CompletedFloor = completed;
            Assert.That(run.Enter(0) && run.Phase == VoyagePhase.Rest && run.Rest(true), Is.True);
            Assert.That(run.Enter(0) && run.BackToMap(), Is.True);
            run = Reload(run);
            int hp = run.Hp;
            Assert.That(run.Enter(0), Is.True);
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Fight));
            Assert.That(run.Hp, Is.EqualTo(hp));
        }

        [Test]
        public void NewVoyageRestsBeforeBossAgain()
        {
            Voyage run = BeforeBossMap(10);
            Assert.That(run.Enter(0) && run.Phase == VoyagePhase.Rest && run.Rest(false), Is.True);
            Assert.That(run.Settle(false) && run.Home() && run.Start(77), Is.True);
            run.Floor = run.Reached = run.CompletedFloor = 9;
            run.Routes = new[] { StopKind.Boss };
            Assert.That(run.Enter(0), Is.True);
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Rest));
        }

        [Test]
        public void SaveBeforeBossWithoutGateRests()
        {
            // 필드 순서와 무관하게 휴식 기록이 없는 이전 저장을 만든다.
            string old = JsonUtility.ToJson(BeforeBossMap(10)).Replace("\"GateFloor\":", "\"Removed\":");
            Voyage run = JsonUtility.FromJson<Voyage>(old);
            Assert.That(run.IsValid(), Is.True);
            Assert.That(run.Enter(0), Is.True);
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Rest));
        }

        [Test]
        public void SaveReturnedFromBossFightKeepsFloorsWhileResting()
        {
            // 9층 거래를 마치고 보스전에서 지도로 돌아온 이전 기록이다.
            Voyage run = BeforeBossMap(10);
            run.Floor = run.CompletedFloor = 8;
            run.Frontier = 9;
            run.Reached = 10;
            Assert.That(run.Enter(0), Is.True);
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Rest));
            run = Reload(run);
            Assert.That(run.NextFloor, Is.EqualTo(10), "9층을 다시 지나지 않는다");
            Assert.That(run.Rest(false), Is.True);
            run = Reload(run);
            Assert.That(run.Enter(0) && run.Stop == StopKind.Boss && run.Floor == 10, Is.True);
        }

        [Test]
        public void FirstSectionKeepsElitesAndSpecialsAfterFloorThree()
        {
            for (int seed = -200; seed < 800; seed++)
            {
                SeaSection section = Voyage.Chart(seed, 1, 1);
                SeaSection old = Voyage.Chart(seed, 1, 0);
                int[] counts = new int[7];
                int[] before = new int[7];
                for (int i = 0; i < Voyage.SectionFloors; i++)
                {
                    Assert.That(section.Stops[i].Length, Is.EqualTo(old.Stops[i].Length), "칸 수 " + seed);
                    foreach (StopKind stop in section.Stops[i])
                    {
                        counts[(int)stop]++;
                        if (i < 3)
                        {
                            Assert.That(stop, Is.Not.EqualTo(StopKind.Elite).And.Not.EqualTo(StopKind.Special),
                                $"시드 {seed} {i + 1}층");
                        }
                    }
                    foreach (StopKind stop in old.Stops[i])
                    {
                        before[(int)stop]++;
                    }
                }
                Assert.That(counts, Is.EqualTo(before), "종류별 수 " + seed);
            }
        }

        [Test]
        public void SaveWithoutNewFieldsKeepsItsMap()
        {
            Voyage run = new Voyage { TutorialDone = true };
            Assert.That(run.Start(77), Is.True);
            string old = System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(run),
                "\"(ChartRule|BestFloor|LastLoadout|Milestones|MilestoneBonus|DifficultyBest|DifficultyClears)\":",
                "\"Removed\":");
            Voyage copy = JsonUtility.FromJson<Voyage>(old);
            Assert.That(copy.IsValid(), Is.True);
            Assert.That(copy.ChartRule + copy.BestFloor + copy.LastLoadout + copy.Milestones, Is.EqualTo(0));
            Assert.That(copy.DifficultyBest, Is.EqualTo(new int[Voyage.DifficultyCount]));
            Assert.That(copy.DifficultyClears, Is.EqualTo(0));
            for (int floor = 1; floor <= 10; floor++)
            {
                Assert.That(copy.MapStops(floor), Is.EqualTo(Voyage.Chart(77, 1, 0).Stops[floor - 1]));
            }
        }

        // 2026-12-23 사용자 결정: 새 항해는 구간의 4~9번째 층 칸 수를 고정한다.
        [TestCase(1)]
        [TestCase(11)]
        [TestCase(21)]
        public void MiddleFloorsHaveFixedNodeCounts(int first)
        {
            int[] expected = { 3, 4, 5, 5, 4, 3 };
            for (int seed = -200; seed < 800; seed++)
            {
                SeaSection section = Voyage.Chart(seed, first);
                SeaSection old = Voyage.Chart(seed, first, 1);
                for (int i = 0; i < 3; i++)
                {
                    Assert.That(section.Stops[i].Length, Is.EqualTo(old.Stops[i].Length), $"시드 {seed} {i + 1}번째");
                }
                for (int i = 3; i < 9; i++)
                {
                    Assert.That(section.Stops[i].Length, Is.EqualTo(expected[i - 3]), $"시드 {seed} {i + 1}번째");
                }
                Assert.That(section.Stops[9], Is.EqualTo(new[] { StopKind.Boss }));
                for (int i = 0; i < 9; i++)
                {
                    var reached = new bool[section.Stops[i + 1].Length];
                    foreach (int[] targets in section.Links[i])
                    {
                        Assert.That(targets.Length, Is.InRange(1, 2), $"시드 {seed} 연결");
                        foreach (int target in targets)
                        {
                            reached[target] = true;
                        }
                    }
                    Assert.That(reached, Has.All.True, $"시드 {seed} {i + 2}번째 고립");
                }
                foreach (int rest in new[] { 2, 5, 8 })
                {
                    Assert.That(section.Stops[rest], Has.Member(StopKind.Rest), $"시드 {seed}");
                }
            }
        }

        [Test]
        public void VoyageInProgressKeepsItsChartRule()
        {
            Voyage run = new Voyage { TutorialDone = true };
            Assert.That(run.Start(77), Is.True);
            Assert.That(run.ChartRule, Is.EqualTo(Voyage.NewChartRule));
            run.ChartRule = 1;
            Voyage copy = JsonUtility.FromJson<Voyage>(JsonUtility.ToJson(run));
            Assert.That(copy.IsValid(), Is.True);
            for (int floor = 1; floor <= 10; floor++)
            {
                Assert.That(copy.MapStops(floor), Is.EqualTo(Voyage.Chart(77, 1, 1).Stops[floor - 1]));
            }
            copy.ChartRule = Voyage.NewChartRule + 1;
            Assert.That(copy.IsValid(), Is.False);
        }

        [Test]
        public void MilestoneGemsArePaidOncePerDifficulty()
        {
            Voyage run = new Voyage { TutorialDone = true };
            int[] expected = { 5 + 10, 0, 15 };
            int[] reached = { 20, 20, 30 };
            for (int i = 0; i < reached.Length; i++)
            {
                Assert.That(run.Start(77), Is.True);
                run.Reached = run.Floor = reached[i];
                int coins = run.Coins;
                Assert.That(run.PendingMilestoneGems, Is.EqualTo(expected[i]));
                Assert.That(run.Settle(false), Is.True);
                Assert.That(run.MilestoneBonus, Is.EqualTo(expected[i]));
                Assert.That(run.Coins, Is.EqualTo(coins + run.Earned + expected[i]));
                Assert.That(run.BestFloor, Is.EqualTo(reached[i]));
                run = Reload(run);
                Assert.That(run.Home(), Is.True);
            }
            Assert.That(run.NextMilestone, Is.EqualTo(-1));
        }

        [Test]
        public void FirstTierWeaponCostsSixtyAndUp()
        {
            Voyage run = new Voyage { TutorialDone = true };
            Assert.That(run.Start(77), Is.True);
            run.Routes = new[] { StopKind.Shop };
            Assert.That(run.Enter(0), Is.True);
            int checkedItems = 0;
            foreach (Product item in run.Stock)
            {
                if (item.Kind == ProductKind.Weapon && item.Code < 12)
                {
                    Assert.That(item.BasePrice, Is.EqualTo(60 + item.Code));
                    checkedItems++;
                }
            }
            Assert.That(checkedItems, Is.GreaterThan(0));
        }

        [TestCase(1, 2, 4, 2, 0, 0, "수문장")]
        [TestCase(10, 3, 7, 3, 0, 0, "수문장")]
        [TestCase(20, 4, 10, 5, 10, 0, "수문장")]
        [TestCase(30, 5, 14, 7, 0, 10, "수문장")]
        public void FloorScalesRunesAndSectionTraits(int floor, int water, int fire, int lightning,
            int shieldPercent, int reduction, string boss)
        {
            TurnBattle battle = TurnBattle.Create(5, 0, floor, TurnFight.Boss, 100, 100,
                new[] { new TurnWeapon(2) }, new[] { -1, -1, -1 }, 0);
            Assert.That(battle.WaterArmor, Is.EqualTo(water));
            Assert.That(battle.FireDamage, Is.EqualTo(fire));
            Assert.That(battle.LightningDamage, Is.EqualTo(lightning));
            TurnEnemy enemy = battle.Enemies[0];
            Assert.That(enemy.Shield, Is.EqualTo(enemy.MaxHp * shieldPercent / 100));
            Assert.That(enemy.Reduction, Is.EqualTo(reduction));
            Assert.That(enemy.Name, Is.EqualTo(boss));
            Reload(battle);
        }

        // 들어간 칸을 끝내고 지도로 돌아온다.
        private static void Leave(Voyage run)
        {
            switch (run.Phase)
            {
                case VoyagePhase.Shop:
                    Assert.That(run.LeaveShop(), Is.True);
                    break;
                case VoyagePhase.Event:
                    Assert.That(run.EventChoice(false), Is.True);
                    break;
                case VoyagePhase.Rest:
                    Assert.That(run.Rest(false), Is.True);
                    break;
                default:
                    Assert.That(run.Win() && run.SelectPack(0), Is.True);
                    if (run.Phase == VoyagePhase.Relic)
                    {
                        Assert.That(run.ChooseRelic(0), Is.True);
                    }
                    while (run.Phase == VoyagePhase.Claim)
                    {
                        Assert.That(run.Accept(0), Is.True);
                    }
                    break;
            }
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Map));
        }

        [Test]
        public void ShopAndRestSurviveSave()
        {
            Voyage run = new Voyage { TutorialDone = true };
            Assert.That(run.Start(77), Is.True);
            run.Routes = new[] { StopKind.Shop };
            Assert.That(run.Enter(0), Is.True);
            run = Reload(run);
            Assert.That(run.Stock.Count, Is.EqualTo(10));
            Assert.That(run.LockStock(0) && run.LeaveShop(), Is.True);
            run = Reload(run);
            Assert.That(run.Phase == VoyagePhase.Map && run.Carried.Count == 1, Is.True);
            run.Routes = new[] { StopKind.Rest };
            Assert.That(run.Enter(0), Is.True);
            run = Reload(run);
            Assert.That(run.Rest(true), Is.True);
            run = Reload(run);
            Assert.That(run.AttackPercent, Is.EqualTo(10));
        }
    }
}
