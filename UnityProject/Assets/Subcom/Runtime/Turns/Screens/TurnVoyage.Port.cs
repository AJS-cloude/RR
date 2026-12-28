using System;
using Subcom.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        // 알림 점도 같은 좌표를 읽어 버튼 배치를 바꿔도 따라간다.
        private static readonly Rect VPortGearButton = new(22, 884, 176, 96);
        private static readonly Rect VPortBookButton = new(212, 884, 176, 96);
        private static readonly Rect VPortShopButton = new(402, 884, 176, 96);

        private void VRender()
        {
            VC(0, 0, 600, 1200, VInk);
            if (vCover)
            {
                VCover();
                return;
            }
            switch (leaf)
            {
                case Leaf.Collection: VCollection(); return;
                case Leaf.Difficulty: VDifficulty(); return;
                case Leaf.Tutorial: VFirst(); return;
                case Leaf.AfterFirst: VFirstResult(); return;
                case Leaf.Outfit: case Leaf.ConfirmGear: VEquipment(); return;
                case Leaf.Locker: case Leaf.Recycle: VLocker(); return;
                case Leaf.Relics: VRelics(); return;
                case Leaf.Supplies: VPotions(); return;
                case Leaf.ConfirmExit: VSettlement(true); return;
                case Leaf.Continue: VResume(); return;
                case Leaf.ConfirmSail: VConfirmSail(); return;
                case Leaf.PortShop: VPortShop(); return;
                case Leaf.ConfirmBuy: VConfirmBuy(); return;
                case Leaf.Ad: VAd(); return;
                case Leaf.Home: VPort(); return;
                case Leaf.Payout: VPayoutPage(); return;
                case Leaf.Settings: VSettings(); return;
                case Leaf.SpecialEntry: VSpecialEntry(); return;
            }
            switch (run.Phase)
            {
                case VoyagePhase.Port: VPort(); break;
                case VoyagePhase.Map: VMap(); break;
                case VoyagePhase.FirstChoice: VPick(); break;
                case VoyagePhase.Reward: VReward(); break;
                case VoyagePhase.Relic: VRelicPick(); break;
                case VoyagePhase.Claim: VClaim(); break;
                case VoyagePhase.Shop: VMarket(); break;
                case VoyagePhase.Carry: VCarry(); break;
                case VoyagePhase.Rest: VCamp(); break;
                case VoyagePhase.Event: VHappening(); break;
                case VoyagePhase.Result: VSettlement(false); break;
            }
        }

        private void VPortrait(float center, float top, float h)
        {
            float w = h * 1038 / 1516;
            float left = center - w / 2;
            int frame = RunArtwork.BreathingFrame(vClock);
            float y = top - RunArtwork.BreathingLift(frame) / uiScale;
            if (armorTier >= 4)
            {
                VPic(VI(armorTier == 5 ? "FeverAura" : "GuardAura"), center - h / 2, top, h, h,
                    ScaleMode.ScaleToFit, new Color(1, 1, 1, .65f + .18f * Mathf.Sin(vClock * 3)));
            }
            if (armorTier == 0)
            {
                VPic(vRun.Breathing[frame], left, top, w, h);
                return;
            }
            int coat = armorTier / 2;
            if (coat == 2)
            {
                VPic(vRun.JacketBack, left + w * 237 / 1009, y + h * 191 / 1474, w * 243 / 1009, h * 389 / 1474);
            }
            const float upper = 831f / 1516;
            float lower = 1 - upper + 4 / (uiScale * h);
            GUI.DrawTextureWithTexCoords(VR(left, top + h * (1 - lower), w, h * lower),
                vRun.Engineer, new Rect(0, 0, 1, lower));
            GUI.DrawTextureWithTexCoords(VR(left, y, w, h * upper), vRun.Engineer, new Rect(0, 1 - upper, 1, upper));
            VPic(vRun.Jackets[coat], left + w * 270 / 1009, y + h * 325 / 1474, w * 469 / 1009, h * 263 / 1474);
        }

        // 폭을 맞춘 항구 그림을 세로로 옮겨 규루의 발이 광장 바닥에 닿게 자른다.
        private void VHarbor(float top, float height, float feet)
        {
            const float ground = .68f;
            Texture2D harbor = vRun.Lobby;
            float full = 600f * harbor.height / harbor.width;
            float skip = Mathf.Clamp(ground - (feet - top) / full, 0, 1 - height / full);
            GUI.DrawTextureWithTexCoords(VR(0, top, 600, height), harbor,
                new Rect(0, 1 - skip - height / full, 1, height / full));
        }

        private void VPort()
        {
            VPic(vRun.Lobby, 0, 95, 600, 1105, ScaleMode.ScaleAndCrop);
            VPic(vRun.Title, 87, 117, 426, 172);
            // 도달 보상 띠 자리를 내도록 규루를 조금 작게 세운다.
            VPic(vBattle.Shadow, 169, 738, 262, 39);
            VPortrait(300, 277, 512);
            VPic(vUi.Veil, 0, 825, 600, 375, ScaleMode.StretchToFill, VInk);
            VMilestoneBand();
            VT(26, 0, 185, 95, StoryBook.Line("port.title"), 32, VWhite, TextAnchor.MiddleLeft);
            VC(0, 93, 600, 3, VGold);
            // 보석은 항구·장비·정산에서 같은 오른쪽 위에 둔다.
            VGemChip();
            VWide(VR(300, 16, 118, 64), VR(300, 0, 118, 96), "무기 체험", OpenDeck, VMint, 20);
            // 설정은 그림(80×64)보다 넓은 80×80을 판정으로 쓴다.
            VB(212, 16, 80, 64, "설정", null, false, true, VMint, 20);
            VLink(212, 8, 80, 80, "설정", VShowSettings);
            // 항해 중에 연 메인에서는 장비와 컬렉션을 바꿀 수 없다.
            bool sailing = run.Active;
            Rect gearButton = VPortGearButton;
            Rect bookButton = VPortBookButton;
            VB(gearButton.x, gearButton.y, gearButton.width, gearButton.height, "　  내 장비", () => Go(Leaf.Outfit),
                false, !sailing, VMint, 24);
            VPic(vEquipment.ArmorIcon(Mathf.Max(1, armorTier)), gearButton.x + 8, 908, 48, 48);
            VB(bookButton.x, bookButton.y, bookButton.width, bookButton.height, "　  컬렉션", () => Go(Leaf.Collection),
                false, !sailing, VMint, 24);
            VPic(vRun.Treasure, bookButton.x + 8, 908, 48, 48);
            // 상점은 첫 승리 뒤에 연다. 읽기 전용 기록에서는 사도 저장되지 않으므로 막는다.
            Rect shopButton = VPortShopButton;
            bool shopOpen = !sailing && run.TutorialDone && !vReadOnly;
            VB(shopButton.x, shopButton.y, shopButton.width, shopButton.height, "　  상점", VOpenPortShop,
                false, shopOpen, VMint, 24);
            VPic(vUi.ShopIcon, shopButton.x + 12, 908, 48, 48, ScaleMode.ScaleToFit, shopOpen ? Color.white : VMute);
            string message = StoryBook.Line(run.TutorialDone ? "port.ready" : "port.new");
            if (sailing)
            {
                message = "진행 중인 항해가 저장되어 있습니다.";
            }
            if (vReadOnly)
            {
                message = "저장 파일 손상 · 원본을 보존하고 있습니다";
            }
            Color messageColor = vReadOnly ? VRed : VWhite;
            if (!sailing && !vReadOnly && run.TutorialDone)
            {
                string growth = VGrowth(out bool gear);
                if (growth != null)
                {
                    message = growth;
                    messageColor = VMint;
                    // 알림이 가리키는 버튼의 오른쪽 위 모서리에 점을 찍는다.
                    Rect target = gear ? gearButton : bookButton;
                    VP(target.xMax - 30, target.y + 8, 22, 22, VGold, VInk);
                }
            }
            VP(22, 997, 556, 68, VInk, VLine);
            VT(37, 998, 526, 65, message, 22, messageColor);
            if (sailing)
            {
                VFoot("항해 이어하기", () => Go(Leaf.Continue));
            }
            else
            {
                VFoot(run.TutorialDone ? "출항 준비" : TrainingSaved ? "훈련 이어하기" : "첫 항해 시작", () =>
                {
                    if (run.TutorialDone)
                    {
                        Go(Leaf.Collection);
                    }
                    else
                    {
                        StartFirstVoyage();
                    }
                }, !vReadOnly);
            }
            VPic(vRun.CoverCrest, 83, 1101, 60, 60, ScaleMode.ScaleToFit, VInk);
        }

        private void VGemChip()
        {
            VP(430, 16, 154, 64, VInk, VGold);
            VPic(vUi.Gem, 440, 24, 42, 48);
            VT(486, 16, 90, 64, $"{run.Coins:N0}", 26, VGold);
        }

        // 지금 바로 할 수 있는 성장 하나. 없으면 null이다. gear는 내 장비에서 하는 일인지다.
        private string VGrowth(out bool gear)
        {
            gear = true;
            int slot = -1;
            for (int i = 0; i < 3; i++)
            {
                if (run.Equipped[i] >= 0 && run.EnhanceChance(i) > 0 && run.Materials >= run.EnhanceCost(i) &&
                    (slot < 0 || run.EnhanceCost(i) < run.EnhanceCost(slot)))
                {
                    slot = i;
                }
            }
            if (slot >= 0)
            {
                return $"지금 가능  ·  {Voyage.SlotNames[slot]} 강화 (재료 {run.EnhanceCost(slot)})";
            }
            gear = false;
            for (int code = 0; code < 36; code++)
            {
                if (run.CanUnlock(code))
                {
                    return $"지금 가능  ·  {Gear.Names[code]} 새 속성 해금 (조각 {run.ShardCost(code)})";
                }
            }
            return null;
        }

        // 첫 도달 보상은 난이도별이라 마지막으로 고른 난이도의 이름을 함께 쓴다.
        private void VMilestoneBand()
        {
            VP(22, 788, 556, 88, VInk, VLine);
            int next = run.NextMilestone;
            string head = next < 0 ? (run.PendingMilestoneGems > 0 ? "도달 보상은 정산할 때 받습니다" :
                    $"{VDiff[run.Difficulty]} 도달 보상을 모두 받았습니다") :
                $"다음 보상  {VDiff[run.Difficulty]} {Voyage.MilestoneFloor(next)}층 · 보석 {Voyage.MilestoneGems(next)}";
            VT(34, 791, 380, 32, head, 22, VGold, TextAnchor.MiddleLeft);
            VT(424, 791, 142, 32, $"최고 {run.BestFloor}층", 21, VWhite, TextAnchor.MiddleRight);
            VC(50, 832, 460, 10, VSlate);
            VC(50, 832, 460 * Mathf.Clamp01(run.BestFloor / (float)Voyage.FinalFloor), 10, VMint);
            for (int i = 0; i < Voyage.MilestoneCount; i++)
            {
                int floor = Voyage.MilestoneFloor(i);
                float x = 50 + 460f * floor / Voyage.FinalFloor;
                bool claimed = run.MilestonePaid(i);
                bool reached = next < 0 || i < next;
                Color color = reached ? VMint : i == next ? VGold : VMute;
                VC(x - 3, 826, 6, 22, color);
                VT(x - 55, 848, 110, 26, claimed ? $"{floor}층 받음" : reached ? $"{floor}층 도달" : $"{floor}층", 21, color);
            }
        }

        private void VFirst()
        {
            VHarbor(100, 584, 412);
            VHeader("첫 항해", () => Go(), "01 / 02");
            VPortrait(300, 112, 300);
            VP(18, 420, 564, 650, VSlate, VGold);
            VPic(vEquipment.WeaponIcon(2), 47, 432, 118, 102);
            string element = VElements[(int)run.StarterElement];
            VT(184, 432, 370, 56, element + " 권총  ·  T1", 31, VGold, TextAnchor.MiddleLeft);
            VT(184, 488, 370, 40, "시작 무기   /   잔탄 5발", 22, VWhite, TextAnchor.MiddleLeft);
            VC(44, 534, 510, 2, VLine);
            // 첫 항해에서 져서 다시 출항하면 도입 대사를 바꾼다.
            string intro = StoryBook.Line(run.RunId > 0 ? "first.retry" : "first.intro");
            VT(32, 540, 536, 30, VSpoken("speaker.gyuru", intro), 20, VGold);
            VT(32, 570, 536, 30, StoryBook.Line("first.element", (int)run.StarterElement), 20, VGold);
            VC(44, 604, 510, 2, VLine);
            string[] flow = StoryBook.Lines("first.flow");
            for (int i = 0; i < flow.Length; i++)
            {
                VT(32, 610 + i * 32, 536, 32, flow[i], 20);
            }
            VC(44, 710, 510, 2, VLine);
            string[] runes = StoryBook.Lines("first.runes");
            // 룬 그림과 한 단어 효과를 한 줄 표로 보인다. 자세한 수치는 전투의 ? 창에 있다.
            for (int i = 0; i < runes.Length && i < VRunes.Length; i++)
            {
                VPic(VI(VRunes[i]), 50 + i * 104, 744, 84, 84);
                VT(40 + i * 104, 844, 104, 44, runes[i], 30, VGold);
            }
            string[] shapes = StoryBook.Lines("first.shapes");
            for (int i = 0; i < shapes.Length; i++)
            {
                VT(32, 944 + i * 34, 536, 34, shapes[i], 20, VMint);
            }
            VT(32, 1018, 536, 42, "아래 버튼을 눌러 출항하세요. 첫 승리 후 활 또는 샷건을 얻습니다.", 20, VMint);
            VFoot("권총을 들고 출항", () =>
            {
                vDifficulty = 0;
                vWeapon = 2;
                vElement = (int)run.StarterElement;
#if TURN_FLOW_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
                Sail(1219);
#else
                Sail(Environment.TickCount);
#endif
            }, !vReadOnly);
        }

        private void VPick()
        {
            VHeader("첫 승리", null, "02 / 02");
            VPic(vRun.Lobby, 0, 101, 600, 364, ScaleMode.ScaleAndCrop);
            VPic(vBattle.Victory, 108, 135, 384, 152);
            VPic(vRun.Treasure, 205, 252, 190, 200);
            VT(17, 471, 566, 82, "함께 항해할 무기를 고르세요", 31);
            bool picked = vChoice >= 0;
            for (int i = 0; i < 2; i++)
            {
                int code = i == 0 ? 10 : 0;
                float x = 20 + i * 286;
                bool active = vChoice == code;
                VP(x, 580, 268, 330, VSlate, active ? VGold : VLine);
                VPic(vEquipment.WeaponIcon(code), x + 38, 600, 189, 155);
                VT(x + 10, 761, 248, 50, i == 0 ? "바람 활" : "물 샷건", 29, active ? VGold : VWhite);
                VT(x + 12, 823, 244, 53, i == 0 ? "한 적에 집중" : "여러 적을 공격", 21, VMute);
                VT(x + 12, 872, 244, 32, active ? "선택됨" : "눌러서 선택", 19, active ? VGold : VMute);
                if (active)
                {
                    VCheck(x + 213, 591, 44);
                }
                VLink(x, 580, 268, 330, "무기" + code, () => vChoice = code);
            }
            VT(30, 938, 540, 97, StoryBook.Line(picked ? "pick.ready" : "pick.text"), 22, VMint);
            VFoot(picked ? Gear.Names[vChoice] + " 장착 확정" : "무기를 먼저 고르세요", () =>
            {
                if (Done(run.ChooseFirst(vChoice)))
                {
                    vChoice = -1;
                    Go(Leaf.AfterFirst);
                }
            }, picked);
        }

        private void VFirstResult()
        {
            VHeader("장착 완료");
            VHarbor(100, 542, 626);
            VPortrait(300, 146, 480);
            VT(24, 678, 552, 63, "나의 첫 무기 조합", 34, VGold);
            VWeaponBar(780);
            VT(21, 916, 558, 114, StoryBook.Line("equipped.text"), 22);
            VFoot("전투 보상 확인", () => Go());
        }

        private void VCollection()
        {
            VHeader("무기 컬렉션", () => Go(), $"보석 {run.Coins}");
            VKeepOwnedChoice();
            int kind = vWeapon % 12;
            for (int i = 0; i < 12; i++)
            {
                int k = i;
                int x = 21 + i % 6 * 94;
                int y = 131 + i / 6 * 94;
                bool owned12 = run.Owns(i) || run.Owns(i + 12) || run.Owns(i + 24);
                VP(x, y, 87, 87, VSlate, kind == i ? VGold : VLine);
                VPic(vEquipment.WeaponIcon(i), x + 7, y + 8, 73, 71, ScaleMode.ScaleToFit,
                    owned12 ? Color.white : new Color(.35f, .35f, .4f, 1));
                if (!owned12)
                {
                    VPic(VI("Lock"), x + 47, y + 47, 36, 36);
                    continue;
                }
                VLink(x, y, 87, 87, "종류" + i, () => VChooseKind(k));
            }
            VPic(vEquipment.WeaponIcon(vWeapon), 38, 341, 158, 141);
            var shown = new TurnWeapon(vWeapon, (Element)vElement);
            int known15 = run.KnownCount(kind) + run.KnownCount(kind + 12) + run.KnownCount(kind + 24);
            VT(210, 331, 366, 52, Gear.Names[vWeapon], 32, VGold, TextAnchor.MiddleLeft);
            VT(210, 383, 366, 40, $"{shown.AttackInfo} · {shown.AmmoInfo}", 20, VWhite, TextAnchor.MiddleLeft);
            VT(210, 424, 366, 40, $"조각 {run.Shards[kind]}개  ·  등록 {known15}/15{(run.Complete(kind) ? "  수집 완료" : "")}", 20, VMute, TextAnchor.MiddleLeft);
            for (int row = 0; row < 3; row++)
            {
                int code = row * 12 + kind;
                bool has = run.Owns(code);
                VB(20 + row * 189, 484, 180, 80, has ? $"T{row + 1}   {run.KnownCount(code)}/5" : $"T{row + 1}  잠김", () => vWeapon = code,
                    code == vWeapon, has);
            }
            for (int i = 0; i < 5; i++)
            {
                int e = i;
                bool known = run.Known(vWeapon, (Element)e);
                int x = 22 + i * 113;
                VP(x, 584, 104, 142, VSlate, e == vElement ? VGold : VLine);
                VPic(VI(VRunes[e]), x + 17, 591, 70, 74, ScaleMode.ScaleToFit, known ? Color.white : Color.gray);
                if (!known)
                {
                    VPic(VI("Lock"), x + 49, 631, 46, 44);
                }
                VT(x + 6, 668, 92, 51, VElements[i], 22, known ? VWhite : VMute);
                if (known)
                {
                    VLink(x, 584, 104, 142, "속성" + e, () => vElement = e);
                }
            }
            bool owned = run.Known(vWeapon, (Element)vElement);
            int price = run.StartCost(vWeapon);
            VT(20, 736, 560, 48, owned ? $"{VElements[vElement]} 속성   ·   출항 비용 {(price == 0 ? "무료" : price + " 보석")}" :
                "잠긴 조합입니다. 항해 중 획득해 등록하세요.", 23, owned ? VMint : VMute);
            VT(20, 786, 560, 40, shown.SkillInfo, 19, VWhite);
            if (run.Complete(kind))
            {
                VB(23, 843, 239, 80, "3조각 → 보석 10", () => VExchange(kind, -1), false, run.Shards[kind] >= 3);
                if (vTransfer == kind)
                {
                    vTransfer = (kind + 1) % 12;
                }
                VB(274, 843, 302, 80, Gear.Names[vTransfer] + "   ›", () => vTransfer = (vTransfer + 1) % 12);
                VB(274, 939, 302, 84, "3조각 → 선택 조각 1", () => VExchange(kind, vTransfer), false, run.Shards[kind] >= 3);
                VT(17, 935, 245, 81, "상위 출항비 50% 할인", 22, VGold);
            }
            else
            {
                VB(24, 840, 552, 84, $"미등록 속성 무작위 해금  ·  조각 {run.ShardCost(vWeapon)}",
                    () => VExchange(kind, -2), false, run.CanUnlock(vWeapon));
                VT(20, 936, 560, 78, run.Direct[vWeapon] ? "같은 종류의 무기끼리 조각을 공유합니다." : "먼저 이 티어의 무기를 직접 획득하세요.", 21, VMute);
            }
            VFoot(!run.TutorialDone ? "첫 항해 먼저 시작" : run.Coins < price ? "보석 부족" : "난이도 선택",
                () =>
                {
                    if (run.TutorialDone)
                    {
                        Go(Leaf.Difficulty);
                    }
                    else
                    {
                        StartFirstVoyage();
                    }
                }, !vReadOnly && (!run.TutorialDone || owned && run.Coins >= price));
        }

        // 저장에 없는 조합이 선택된 상태로 남지 않게 한다. 권총은 어느 속성이든 하나는 보유한다.
        private void VKeepOwnedChoice()
        {
            if (!run.Owns(vWeapon))
            {
                vWeapon = 2;
            }
            for (int e = 0; !run.Known(vWeapon, (Element)vElement) && e < 5; e++)
            {
                if (run.Known(vWeapon, (Element)e))
                {
                    vElement = e;
                }
            }
        }

        private void VChooseKind(int kind)
        {
            int code = kind + vWeapon / 12 * 12;
            for (int tier = 0; !run.Owns(code) && tier < 3; tier++)
            {
                code = kind + tier * 12;
            }
            if (run.Owns(code))
            {
                vWeapon = code;
                VKeepOwnedChoice();
            }
        }

        private void VExchange(int kind, int target)
        {
            if (target == -2 ? run.Unlock(vWeapon) : run.Exchange(kind, target))
            {
                SaveGame();
                Tell(target == -2 ? "새 속성을 등록했습니다" : "조각 교환 완료");
            }
        }

        // 0이면 출항한 적 없는 기록이다.
        private int VLastWeapon => (run.LastLoadout - 1) / 5;

        // 정산 결과에서 같은 조합·난이도로 바로 나간다. 보석이 모자라면 컬렉션에서 다시 고르게 한다.
        private void VRetry()
        {
            if (run.Phase != VoyagePhase.Result || run.LastLoadout <= 0)
            {
                return;
            }
            int code = VLastWeapon;
            var element = (Element)((run.LastLoadout - 1) % 5);
            int difficulty = run.Difficulty;
            if (!Done(run.Home()))
            {
                return;
            }
            vWeapon = code;
            vElement = (int)element;
            // 첫 승리 전에는 항해 시작 규칙대로 시작 권총과 쉬움만 쓴다.
            vDifficulty = run.TutorialDone ? difficulty : 0;
            if (run.Coins < run.StartCost(code) || (run.TutorialDone && !run.Known(code, element)))
            {
                Go(Leaf.Collection);
                return;
            }
            Sail(Environment.TickCount);
        }

        private void VDifficulty()
        {
            VHeader("출항 준비", () => Go(Leaf.Collection));
            VPic(vRun.Lobby, 0, 100, 600, 315, ScaleMode.ScaleAndCrop);
            VP(70, 187, 460, 153, VInk, VGold);
            VPic(vEquipment.WeaponIcon(vWeapon), 89, 207, 118, 112);
            VT(215, 206, 294, 60, VElements[vElement] + " " + Gear.Names[vWeapon], 28, VWhite);
            VT(215, 267, 294, 45, "출항 비용   " + run.StartCost(vWeapon) + " 보석", 21, VGold);
            VT(22, 433, 556, 73, "항해 난이도", 32, VWhite);
            vDifficulty = Mathf.Clamp(vDifficulty, 0, run.UnlockedDifficulty);
            for (int i = 0; i < 4; i++)
            {
                int d = i;
                bool open = d <= run.UnlockedDifficulty;
                string reward = d == 0 ? "기본 보상" : "추가 보상";
                string terms = open ? reward : $"잠김 · {VDiff[d - (d > 0 ? 1 : 0)]} 완주 필요";
                string size = $"{8 - d} × {8 - d}";
                // 자물쇠 자리를 비우고 세 열을 맞추려고 VB 대신 직접 그린다. 누름 제목과 색은 VB와 같다.
                string title = $"{VDiff[d]}     {size}       {terms}";
                float y = 528 + d * 120;
                bool chosen = vDifficulty == d;
                Color edge = chosen ? VGold : VMint;
                bool held = vHeld && VReachable(title) && VR(26, y, 548, 98).Contains(vPressed);
                bool filled = open && (chosen || held);
                Color ink = VMute;
                if (open)
                {
                    ink = filled ? VInk : edge;
                }
                VP(26, y, 548, 98, filled ? edge : VSlate, open ? edge : VLine);
                VT(100, y, 100, 98, VDiff[d], 26, ink, TextAnchor.MiddleLeft);
                VT(208, y, 82, 98, size, 24, ink, TextAnchor.MiddleLeft);
                // 기록이 있는 열린 행만 두 줄로 나눈다. 둘째 줄도 선택 배경에서 읽히는 ink를 쓴다.
                string record = null;
                if (open && run.ClearedAt(d))
                {
                    record = "완주";
                }
                else if (open && run.BestReach(d) > 0)
                {
                    record = $"{run.BestReach(d)}층 도달";
                }
                if (record == null)
                {
                    VT(304, y, 260, 98, terms, 22, ink, TextAnchor.MiddleLeft);
                }
                else
                {
                    VT(304, y + 8, 260, 46, terms, 22, ink, TextAnchor.MiddleLeft);
                    VT(304, y + 52, 260, 38, record, 20, ink, TextAnchor.MiddleLeft);
                }
                if (open)
                {
                    VLink(26, y, 548, 98, title, () => vDifficulty = d);
                }
                else
                {
                    VPic(VI("Lock"), 42, y + 27, 44, 44);
                }
            }
            VT(22, 1010, 556, 48, $"{Voyage.FinalFloor}층을 완주하면 다음 난이도가 열립니다.", 20, VMute);
            VFoot("출항 확정", () => Sail(Environment.TickCount));
        }
    }
}
