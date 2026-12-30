using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Subcom.Turns;
using UnityEngine.TestTools;
using UnityEngine;

namespace Subcom.Tests
{
    public sealed partial class TurnVoyageSceneTests
    {
        // 기획서 Ver0.1 16.4의 터치 규격 검사. 한 변 80이 기준이고, 작게 두기로 한 항목만 따로 적는다.
        private static float LeastTouch(string title)
        {
            if (title.StartsWith("아이템") || title.StartsWith("후보"))
            {
                return 62;
            }
            return title.StartsWith("옵션") ? 68 : 80;
        }

        private IEnumerator CheckTouch(string name, string wait)
        {
            yield return WaitForButton(t => t.StartsWith(wait));
            yield return Shoot("touch-" + name);
            var small = new List<string>();
            foreach (var action in Actions)
            {
                string title = name == "Outfit" && action.area.height == 68 ? "옵션" : action.title;
                if (Mathf.Min(action.area.width, action.area.height) < LeastTouch(title) - .01f)
                {
                    small.Add($"{action.title} {action.area}");
                }
                foreach (var other in Actions)
                {
                    // 보상 묶음의 정보는 묶음 안에서 먼저 판정한다.
                    bool inside = action.title.StartsWith("묶음") || other.title.StartsWith("묶음");
                    if (other.area != action.area && !inside && other.area.Overlaps(action.area))
                    {
                        small.Add($"겹침 {action.title} {action.area} / {other.title} {other.area}");
                    }
                }
            }
            Assert.That(small, Is.Empty, name);
        }

        private Voyage AtStop(StopKind stop)
        {
            Voyage voyage = UseVoyage(false);
            voyage.Routes = new[] { stop };
            Assert.That(voyage.Enter(0), Is.True, stop.ToString());
            Show("Main");
            return voyage;
        }

        [UnityTest]
        public IEnumerator PortScreensHaveLargeTouchAreas()
        {
            var voyage = new Voyage { TutorialDone = true, Coins = 100 };
            voyage.MarkSeen(StoryTip.Port);
            for (int slot = 0; slot < 3; slot++)
            {
                voyage.Inventory.Add(new Outfit { Slot = slot, Grade = 4, Options = new[] { 0, 1, 2 }, Locked = new bool[3] });
            }
            voyage.Inventory.Add(new Outfit { Slot = 3, Grade = 4, Granted = true });
            voyage.Inventory.Add(new Outfit { Slot = 4, Grade = 4, Options = new[] { 0, 1, 2 }, Locked = new bool[3] });
            voyage.Equipped[0] = 0;
            voyage.Equipped[3] = 3;
            Write("run", voyage);
            Show("Main");
            yield return CheckTouch("Port", "설정");
            Show("Collection");
            yield return CheckTouch("Collection", "‹");
            Show("Difficulty");
            yield return CheckTouch("Difficulty", "‹");
            Show("Outfit");
            yield return CheckTouch("Outfit", "‹");
            Show("Locker");
            yield return CheckTouch("Locker", "‹");
            Show("Settings");
            yield return CheckTouch("Settings", "안내 다시 보기");
        }

        [UnityTest]
        public IEnumerator VoyageScreensHaveLargeTouchAreas()
        {
            Voyage voyage = UseVoyage(true);
            Show("Main");
            yield return CheckTouch("Shop", "상품1");
            Press(t => t == "정보");
            yield return CheckTouch("ItemInfo", "×");

            AtStop(StopKind.Rest);
            yield return CheckTouch("Rest", "공격력");
            AtStop(StopKind.Event);
            yield return CheckTouch("Event", "지나치기");

            voyage = UseVoyage(false);
            Show("Main");
            yield return CheckTouch("Map", "+");
            Show("Continue");
            yield return CheckTouch("Continue", "항해 종료");
            voyage.Potions[0] = 0;
            Show("Supplies");
            yield return CheckTouch("Supplies", "가방0");

            for (int i = 0; i < 4; i++)
            {
                var pack = new RewardPack { Gold = 40, Coins = i == 3 ? 5 : 0 };
                pack.Items.Add(new Product { Kind = ProductKind.Weapon, Code = i });
                pack.Items.Add(new Product { Kind = ProductKind.Potion, Code = i });
                pack.Relics.AddRange(new[] { i, i + 4, i + 8 });
                voyage.Packs.Add(pack);
            }
            voyage.Phase = VoyagePhase.Reward;
            Show("Main");
            yield return CheckTouch("Reward", "묶음3");
        }

        [UnityTest]
        public IEnumerator MapToggleSwitchesBetweenAllAndHere()
        {
            UseVoyage(false);
            Show("Main");
            yield return Click("전체");
            yield return WaitForButton(t => t == "현재");
            Assert.That(Actions.Exists(a => a.title == "전체"), Is.False);
            yield return Click("현재");
            yield return WaitForButton(t => t == "전체");
        }

        [UnityTest]
        public IEnumerator FightControlsFitAndTallScreenWidensBoard()
        {
            EnterFight();
            foreach (float extra in new[] { 0f, 39f, 40f, 140f })
            {
                SetExtraHeight(extra);
                string label = "E=" + extra;
                Rect board = FightArea("FightBoardRect");
                Assert.That(board.width, Is.EqualTo(extra >= 40 ? 600 : 560), label);
                Assert.That(board.yMax, Is.EqualTo(1096 + extra), label);
                var upper = new List<Rect> { StaticRect("FightStatusRect") };
                for (int i = 0; i < 6; i++)
                {
                    upper.Add(StaticCall("FightWeaponRect", i));
                }
                // 윗줄 룬을 누르다 무기 창이 열리지 않게 띄운다.
                Assert.That(board.y - (StaticCall("FightWeaponRect", 0).yMax + UpperShift),
                    Is.GreaterThanOrEqualTo(16 - .01f), label);
                upper.Add(StaticRect("FightShuffleRect"));
                upper.Add(StaticRect("FightFeverRect"));
                var all = new List<Rect> { board };
                foreach (Rect part in upper)
                {
                    Rect moved = part;
                    moved.y += UpperShift;
                    all.Add(moved);
                }
                for (int i = 0; i < 5; i++)
                {
                    Rect potion = StaticCall("FightPotionRect", i);
                    Assert.That(potion.width >= 76 && potion.height >= 80, Is.True, label);
                    potion.y += extra;
                    all.Add(potion);
                }
                Rect end = StaticRect("FightEndRect");
                end.y += extra;
                all.Add(end);
                for (int i = 0; i < all.Count; i++)
                {
                    Assert.That(all[i].xMin >= 0 && all[i].xMax <= 600 && all[i].yMax <= 1200 + extra, Is.True, label);
                    for (int j = i + 1; j < all.Count; j++)
                    {
                        Assert.That(all[i].Overlaps(all[j]), Is.False, $"{label} {all[i]} {all[j]}");
                    }
                }

                // 그린 칸의 한가운데를 누르면 그 칸이 골라져야 한다.
                foreach (int cell in new[] { 0, Battle.Size - 1, Battle.Board.Length - 1 })
                {
                    Write("fightChosen", -1);
                    Rect tile = RectOf("FightCellRect", cell);
                    Tap(board.position + tile.center);
                    Assert.That(Read("fightChosen"), Is.EqualTo(cell), label);
                }
            }
            Write("fightChosen", -1);
            yield return null;
        }

        private static Rect StaticCall(string method, int index) =>
            (Rect)typeof(TurnVoyage).GetMethod(method,
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
                .Invoke(null, new object[] { index });

        private object TipNow => typeof(TurnVoyage).GetMethod("VTip", Hidden).Invoke(runner, null);

        [UnityTest]
        public IEnumerator FightTipsFollowWhatThePlayerMeets()
        {
            EnterFight();
            // 마지막 순서의 조준 안내는 AimText 쪽에서 따로 검사한다.
            Run.MarkSeen(StoryTip.Aim);
            Assert.That(TipNow, Is.Null, "T1 권총에는 스킬이 없다");
            Battle.Weapons[0].Code += 12;
            Assert.That(TipNow, Is.EqualTo(StoryTip.Skill));
            Battle.Weapons[0].Ammo = 0;
            Assert.That(TipNow, Is.EqualTo(StoryTip.Empty), "급한 안내가 먼저다");
            Write("fightAutoShuffled", true);
            Assert.That(TipNow, Is.EqualTo(StoryTip.Shuffle));
            Battle.MovePenalty = 1;
            Assert.That(TipNow, Is.EqualTo(StoryTip.Debuff));
            Battle.Kind = TurnFight.Elite;
            Assert.That(TipNow, Is.EqualTo(StoryTip.Elite));
            Invoke("VNoteTip");
            Assert.That(Run.Seen(StoryTip.Elite), Is.True);
            Assert.That(TipNow, Is.EqualTo(StoryTip.Debuff), "하나를 본 뒤 다음 것이 이어진다");
            Battle.Kind = TurnFight.Special;
            Assert.That(TipNow, Is.EqualTo(StoryTip.Special));
            Battle.TutorialStep = 3;
            Assert.That(TipNow, Is.Null, "첫 항해에는 띄우지 않는다");
            Battle.TutorialStep = -1;
            Battle.Kind = TurnFight.Normal;
            yield return null;
        }

        [UnityTest]
        public IEnumerator SettlementTipsMatchTheResult()
        {
            Voyage voyage = UseVoyage(false);
            Assert.That(voyage.Settle(false), Is.True);
            Show("Main");
            voyage.Defeated = true;
            Assert.That(TipNow, Is.EqualTo(StoryTip.Lose));
            yield return WaitForButton(t => t.Contains("항구") || t.Contains("출항"));
            yield return Shoot("touch-Lose");
            voyage.Defeated = false;
            Assert.That(TipNow, Is.Null, "중간 정산에는 안내가 없다");

            voyage = UseVoyage(false);
            voyage.Floor = voyage.Reached = voyage.CompletedFloor = Voyage.FinalFloor;
            Assert.That(voyage.Settle(false), Is.True);
            Show("Main");
            Assert.That(voyage.UnlockedDifficulty, Is.EqualTo(voyage.Difficulty + 1));
            Assert.That(TipNow, Is.EqualTo(StoryTip.Clear));

            // 이미 다음 난이도가 열린 뒤의 재완주는 해금 번호가 같아도 새 해금이 아니다.
            voyage = UseVoyage(false);
            voyage.UnlockedDifficulty = 1;
            voyage.Floor = voyage.Reached = voyage.CompletedFloor = Voyage.FinalFloor;
            Assert.That(voyage.Settle(false), Is.True);
            Show("Main");
            Assert.That(voyage.Cleared, Is.True);
            Assert.That(TipNow, Is.Null, "새로 열린 난이도가 없으면 말하지 않는다");
        }
    }
}
