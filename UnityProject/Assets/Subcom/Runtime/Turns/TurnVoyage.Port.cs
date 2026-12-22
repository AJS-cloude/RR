using System;
using Subcom.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private void VRender()
        {
            VC(0, 0, 600, 1200, VInk);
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
                case Leaf.ShopDetail: VDetail(); return;
                case Leaf.Ad: VAd(); return;
                case Leaf.Home: VPort(); return;
                case Leaf.Payout: VPayoutPage(); return;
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
                case VoyagePhase.Rest: case VoyagePhase.Event: VCamp(); break;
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

        private void VPort()
        {
            VPic(vRun.Lobby, 0, 95, 600, 1105, ScaleMode.ScaleAndCrop);
            VPic(vRun.Title, 87, 117, 426, 172);
            VPic(vBattle.Shadow, 169, 795, 262, 39);
            VPortrait(300, 277, 569);
            VPic(vUi.Veil, 0, 825, 600, 375, ScaleMode.StretchToFill, VInk);
            VT(26, 0, 185, 95, "항구 광장", 32, VWhite, TextAnchor.MiddleLeft);
            VPic(vUi.Gem, 299, 22, 44, 49);
            VT(345, 0, 116, 95, $"{run.Coins:N0}", 26, VGold);
            VC(0, 93, 600, 3, VGold);
            VB(466, 16, 118, 64, "무기 체험", OpenDeck, false, true, VMint, 20);
            // 항해 중에 연 메인에서는 장비와 컬렉션을 바꿀 수 없다.
            bool sailing = run.Active;
            VB(22, 884, 268, 96, "　 내 장비", () => Go(Leaf.Outfit), false, !sailing, VMint, 27);
            VPic(vEquipment.ArmorIcon(Mathf.Max(1, armorTier)), 43, 898, 66, 65);
            VB(310, 884, 268, 96, "　 컬렉션", () => Go(Leaf.Collection), false, !sailing, VMint, 27);
            VPic(vRun.Treasure, 328, 898, 64, 65);
            string message = run.TutorialDone ? "시작 무기를 골라 새로운 항로를 개척하세요." : "규루와 함께 첫 항해를 떠나세요.";
            if (sailing)
            {
                message = "진행 중인 항해가 저장되어 있습니다.";
            }
            if (vReadOnly)
            {
                message = "저장 파일 손상 · 원본을 보존하고 있습니다";
            }
            VP(22, 997, 556, 68, VInk, VLine);
            VT(37, 998, 526, 65, message, 22, vReadOnly ? VRed : VWhite);
            if (sailing)
            {
                VFoot("항해 이어하기", () => Go(Leaf.Continue));
            }
            else
            {
                VFoot(run.TutorialDone ? "출항 준비" : "첫 항해 시작", () =>
                    Go(run.TutorialDone ? Leaf.Collection : Leaf.Tutorial), !vReadOnly);
            }
            VPic(vRun.CoverCrest, 83, 1101, 60, 60, ScaleMode.ScaleToFit, VInk);
        }

        private void VFirst()
        {
            VPic(vRun.Lobby, 0, 100, 600, 584, ScaleMode.ScaleAndCrop);
            VHeader("첫 항해", () => Go(), "01 / 02");
            VPortrait(300, 138, 506);
            VP(18, 631, 564, 422, VSlate, VGold);
            VPic(vEquipment.WeaponIcon(2), 47, 659, 127, 110);
            VT(184, 654, 350, 62, "화염 권총  ·  T1", 31, VGold, TextAnchor.MiddleLeft);
            VT(184, 718, 350, 43, "시작 무기   /   잔탄 5발", 22, VWhite, TextAnchor.MiddleLeft);
            VC(44, 789, 510, 2, VLine);
            VT(41, 818, 517, 59, "적의 예고를 보고 먼저 공격할 적을 고르세요.", 23);
            VT(41, 882, 517, 59, "물 룬은 방어도를 올리고 바람 룬은 장전합니다.", 23, VMint);
            VT(41, 950, 517, 62, "첫 승리 후 활 또는 샷건을 얻습니다.", 22, VMute);
            VFoot("권총을 들고 출항", () =>
            {
                vDifficulty = 0;
                vWeapon = 2;
                vElement = 3;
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
                    VPic(VI("Complete"), x + 213, 591, 44, 44);
                }
                VLink(x, 580, 268, 330, "무기" + code, () => vChoice = code);
            }
            VT(30, 938, 540, 97, "선택한 무기를 2번 칸에 장착합니다.\n컬렉션에도 영구 등록됩니다.", 22, VMint);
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
            VPic(vRun.Lobby, 0, 100, 600, 542, ScaleMode.ScaleAndCrop);
            VPortrait(300, 146, 480);
            VT(24, 678, 552, 63, "나의 첫 무기 조합", 34, VGold);
            VWeaponBar(780, false);
            VT(21, 916, 558, 114, "다음 항해부터 등록한 무기로 출항할 수 있습니다.\n무기 순서는 항로에서 바꿀 수 있습니다.", 22);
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
            VT(210, 337, 366, 62, Gear.Names[vWeapon], 32, VGold, TextAnchor.MiddleLeft);
            VT(210, 398, 365, 47, $"조각 {run.Shards[kind]}개  ·  {(run.Complete(kind) ? "수집 완료" : "수집 중")}", 22, VMute, TextAnchor.MiddleLeft);
            for (int row = 0; row < 3; row++)
            {
                int code = row * 12 + kind;
                bool has = run.Owns(code);
                VB(20 + row * 189, 491, 180, 65, has ? $"T{row + 1}" : $"T{row + 1}  잠김", () => vWeapon = code,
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
            VT(20, 747, 560, 64, owned ? $"{VElements[vElement]} 속성   ·   출항 비용 {(price == 0 ? "무료" : price + " 보석")}" :
                "잠긴 조합입니다. 항해 중 획득해 등록하세요.", 23, owned ? VMint : VMute);
            if (run.Complete(kind))
            {
                VB(23, 843, 239, 80, "3조각 → 보석 10", () => VExchange(kind, -1), false, run.Shards[kind] >= 3);
                if (vTransfer == kind)
                {
                    vTransfer = (kind + 1) % 12;
                }
                VB(274, 843, 302, 80, Gear.Names[vTransfer] + "   ›", () => vTransfer = (vTransfer + 1) % 12);
                VB(274, 939, 302, 73, "3조각 → 선택 조각 1", () => VExchange(kind, vTransfer), false, run.Shards[kind] >= 3);
                VT(17, 935, 245, 81, "상위 출항비 50% 할인", 22, VGold);
            }
            else
            {
                VB(24, 840, 552, 78, $"미등록 속성 무작위 해금  ·  조각 {run.ShardCost(vWeapon)}",
                    () => VExchange(kind, -2), false, run.CanUnlock(vWeapon));
                VT(20, 936, 560, 78, run.Direct[vWeapon] ? "같은 종류의 무기끼리 조각을 공유합니다." : "먼저 이 티어의 무기를 직접 획득하세요.", 21, VMute);
            }
            VFoot(!run.TutorialDone ? "첫 항해 먼저 시작" : run.Coins < price ? "보석 부족" : "난이도 선택",
                () => Go(run.TutorialDone ? Leaf.Difficulty : Leaf.Tutorial),
                !vReadOnly && (!run.TutorialDone || owned && run.Coins >= price));
        }

        // 저장에 없는 조합이 선택된 상태로 남지 않게 한다. 화염 권총은 항상 보유한다.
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
                VB(26, 528 + d * 120, 548, 98, $"{VDiff[d]}     {8 - d} × {8 - d}       " +
                    (open ? reward : $"잠김 · {VDiff[d - (d > 0 ? 1 : 0)]} 완주 필요"),
                    () => vDifficulty = d, vDifficulty == d, open);
                if (!open)
                {
                    VPic(VI("Lock"), 42, 555 + d * 120, 44, 44);
                }
            }
            VT(22, 1010, 556, 48, $"{Voyage.FinalFloor}층을 완주하면 다음 난이도가 열립니다.", 20, VMute);
            VFoot("출항 확정", () => Sail(Environment.TickCount));
        }
    }
}
