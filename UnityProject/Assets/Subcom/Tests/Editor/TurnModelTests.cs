using NUnit.Framework;
using Subcom.Realtime;
using Subcom.Turns;
using UnityEngine;

namespace Subcom.Tests
{
    /// <summary>턴제 모델을 실제 저장에 쓰는 JsonUtility로 왕복한다. 규칙별 사례는 tools/TurnChecks가 맡는다.</summary>
    public sealed class TurnModelTests
    {
        private static TurnBattle NewBattle(int seed, int difficulty, TurnFight kind = TurnFight.Normal, bool tutorial = false)
        {
            TurnWeapon[] weapons = { new TurnWeapon(2, Element.Fire), new TurnWeapon(12, Element.Wind) };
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

        [Test]
        public void BattleSurvivesSaveAtEveryInput([Values(0, 1, 2, 3)] int difficulty,
            [Values(TurnFight.Normal, TurnFight.Elite, TurnFight.Boss, TurnFight.Special)] TurnFight kind)
        {
            TurnBattle original = NewBattle(1219 + difficulty, difficulty, kind);
            TurnBattle restored = Reload(original);
            for (int input = 0; input < 400 && !original.Finished; input++)
            {
                Act(original);
                Act(restored);
                // 복원한 쪽에서 같은 입력을 이어도 판·난수·예고가 갈라지지 않아야 한다.
                Assert.That(JsonUtility.ToJson(restored), Is.EqualTo(JsonUtility.ToJson(original)), "입력 " + input);
                restored = Reload(original);
            }
            Assert.That(original.Finished, Is.True, "400입력 안에 승패가 나야 한다");
            Assert.That(original.Won, Is.Not.EqualTo(original.Lost));
        }

        [Test]
        public void InvalidSwapKeepsSavedState()
        {
            TurnBattle battle = NewBattle(7, 1);
            string before = JsonUtility.ToJson(battle);
            int size = battle.Size;
            int rejected = 0;
            for (int cell = 0; cell + 1 < size * size; cell++)
            {
                TurnBattle probe = JsonUtility.FromJson<TurnBattle>(before);
                if (cell % size == size - 1 || probe.Swap(cell, cell + 1))
                {
                    continue;
                }
                rejected++;
                Assert.That(JsonUtility.ToJson(probe), Is.EqualTo(before), "칸 " + cell);
            }
            Assert.That(rejected, Is.GreaterThan(0));
        }

        [Test]
        public void TutorialBattleEndsOnceAndStaysRestorable()
        {
            TurnBattle battle = NewBattle(555, 0, TurnFight.Normal, true);
            Assert.That(battle.Swap(battle.HintA, battle.HintB), Is.False, "적 선택 전 교환 금지");
            for (int input = 0; input < 400 && !battle.Finished; input++)
            {
                Act(battle);
            }
            Assert.That(battle.Finished, Is.True);
            TurnBattle finished = Reload(battle);
            Assert.That(finished.Won, Is.EqualTo(battle.Won));
            Assert.That(finished.Swap(finished.HintA, finished.HintB) || finished.EndTurn() || finished.Select(0), Is.False,
                "끝난 전투는 입력을 받지 않는다");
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
        public void FirstVoyageSurvivesSaveAtEveryStep()
        {
            Voyage run = Reload(new Voyage());
            Assert.That(run.Start(1219, 0, 0, Element.Water), Is.False, "첫 항해는 화염 권총만");
            Assert.That(run.Start(1219), Is.True);
            run = Reload(run);
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.Fight));
            Assert.That(run.Win(), Is.True);
            run = Reload(run);
            Assert.That(run.Phase, Is.EqualTo(VoyagePhase.FirstChoice));
            Assert.That(run.ChooseFirst(10), Is.True);
            run = Reload(run);
            Assert.That(run.TutorialDone && run.Known(10, Element.Wind) && run.Weapons.Count == 2, Is.True);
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
            Reload(run);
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
