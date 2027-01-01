using System;
using System.Collections.Generic;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private Texture2D VOutfitArt(Outfit o)
        {
            switch (o.Slot)
            {
                case RuneRules.ChestSlot:
                    return vEquipment.ArmorIcon(o.Grade + 1);
                case RuneRules.HeadSlot:
                    return vEquipment.HeadIcon(o.Grade);
                case RuneRules.LegsSlot:
                    return vEquipment.LegsIcon(o.Grade);
                default:
                    return vEquipment.PassiveIcon(o.Slot - 1) ?? VI("Medal");
            }
        }

        private static string VOutfitName(Outfit o) => Voyage.GradeNames[o.Grade] + " " + Voyage.SlotNames[o.Slot];

        private void VOutfitStats(Outfit o, float y)
        {
            VPic(VOutfitArt(o), 43, y + 7, 130, 120);
            VT(182, y + 10, 380, 58, VOutfitName(o), 32, VGrades[o.Grade]);
            VT(186, y + 69, 376, 51, VGearBase(o), 24);
            for (int i = 0; i < o.Options.Length; i++)
            {
                VT(31, y + 140 + i * 56, 537, 54, run.Option(o, i), 23, VMute);
            }
            string unique = run.GearUnique(o);
            if (unique.Length > 0)
            {
                VT(28, y + 313, 544, 59, "고유  ·  " + unique, 24, VGold);
            }
        }

        private void VEquipment()
        {
            bool confirm = leaf == Leaf.ConfirmGear;
            VHeader(confirm ? "슬롯 강화" : "내 장비", () => Go(confirm ? Leaf.Outfit : Leaf.Main));
            VGemChip();
            int index = run.Equipped[vSlot];
            int cost = run.EnhanceCost(vSlot);
            int chance = run.EnhanceChance(vSlot);
            VHarbor(100, 440, 522);
            // 밝은 하늘 항구 위에서 규루와 장비 칸이 묻히지 않게 살짝 어둡게 한다.
            VC(0, 100, 600, 440, new Color(0, .04f, .1f, .3f));
            VPortrait(168, 130, 392);
            // 화면은 착용 위치 순서로 보여 준다. 링크 번호는 부위 번호다.
            for (int i = 0; i < GearRows.Length; i++)
            {
                int slot = GearRows[i];
                int id = run.Equipped[slot];
                float y = 119 + i * 84;
                VP(319, y, 263, 81, VInk, slot == vSlot ? VGold : VLine);
                VPic(id >= 0 ? VOutfitArt(run.Inventory[id]) : VI("SlotEmpty"), 329, y + 8, 60, 65);
                VT(397, y + 3, 176, 40, $"{Voyage.SlotNames[slot]}  +{run.Levels[slot]}", 23, VWhite);
                VT(397, y + 42, 176, 36, id < 0 ? EmptyText : Voyage.GradeNames[run.Inventory[id].Grade], 20,
                    id < 0 ? VMute : VGrades[run.Inventory[id].Grade]);
                if (!confirm)
                {
                    VLink(316, y, 270, 82, "장비칸" + slot, () => vSlot = slot);
                }
            }
            VT(15, 543, 570, 55, $"강화 재료   {run.Materials}", 23, VGold);
            VP(18, 605, 564, 337, VSlate);
            if (index >= 0)
            {
                Outfit o = run.Inventory[index];
                VT(36, 609, 528, 58, VOutfitName(o) + "     " + VGearBase(o), 25, VGrades[o.Grade]);
                for (int j = 0; j < o.Options.Length; j++)
                {
                    int opt = j;
                    VT(39, 672 + j * 72, 313, 68, run.Option(o, j), 22, VWhite, TextAnchor.MiddleLeft);
                    VB(364, 672 + j * 72, 182, 68, o.Locked[j] ? "잠금 해제" : "옵션 잠금", () =>
                    {
                        if (run.ToggleOption(index, opt))
                        {
                            SaveGame();
                        }
                    }, o.Locked[j], !confirm, VMint, 20);
                }
                string unique = run.GearUnique(o);
                if (o.Granted)
                {
                    VT(39, 690, 522, 110, "지급 장비입니다.\n옵션이 없고 재설정·분해할 수 없습니다.", 22, VMute);
                }
                VT(33, 888, 534, 50, unique.Length > 0 ? "고유 능력   " + unique : "장비를 바꿔도 강화 단계가 유지됩니다.", 21, VGold);
            }
            else
            {
                VPic(vRun.Bag, 247, 640, 105, 97);
                VT(35, 757, 530, 133, "장착 중인 장비가 없습니다.\n특수 전투 보상이나 상점에서 얻을 수 있습니다.", 22, VMute);
            }
            if (confirm)
            {
                VT(23, 958, 554, 86, $"재료 {cost}개 사용    ·    성공 {chance}%\n실패해도 강화 단계는 유지됩니다.", 22);
                VFoot("강화 확정", () =>
                {
                    int before = run.Levels[vSlot];
                    if (run.Enhance(vSlot))
                    {
                        SaveGame();
                        Go(Leaf.Outfit);
                        Tell(run.Levels[vSlot] > before ? "강화 성공" : "강화 실패 · 재료만 소모했습니다");
                    }
                });
                return;
            }
            int reroll = index < 0 ? 0 : run.RerollCost(index);
            VB(20, 962, 180, 88, chance == 0 ? "최대 강화" : $"강화 · 재료 {cost}", () => Go(Leaf.ConfirmGear),
                true, index >= 0 && chance > 0 && run.Materials >= cost, null, 21);
            VB(210, 962, 180, 88, $"재설정 · 보석 {reroll}", () =>
            {
                if (run.Reroll(index))
                {
                    SaveGame();
                    Tell("잠그지 않은 옵션을 다시 뽑았습니다");
                }
            }, false, index >= 0 && run.Coins >= reroll && Array.Exists(run.Inventory[index].Locked, b => !b), null, 21);
            VB(400, 962, 180, 88, "장착 해제", () =>
            {
                if (run.Unequip(vSlot))
                {
                    SaveGame();
                    Go(Leaf.Outfit);
                    Tell("장비를 보관함에 넣었습니다");
                }
            }, false, index >= 0, null, 21);
            VB(24, 1088, 268, 85, $"장비 보관함   {VStoredGear().Count}", () => Go(Leaf.Locker), false, true, null, 24);
            VB(308, 1088, 268, 85, "룬 장착", () => VOpenRunes(Leaf.Outfit, true), true, true, null, 26);
        }

        private const string EmptyText = "비어 있음";
        private readonly List<int> vStoredGear = new();

        // 보관함에 보일 장비의 Inventory 번호. 착용 중인 장비도 Inventory에 남아 있으므로 화면에서 거른다.
        private List<int> VStoredGear()
        {
            vStoredGear.Clear();
            for (int i = 0; i < run.Inventory.Count; i++)
            {
                if (run.Equipped[run.Inventory[i].Slot] != i)
                {
                    vStoredGear.Add(i);
                }
            }
            return vStoredGear;
        }

        private string VLockerNotice => VStoredGear().Count == 0 ? EmptyText : "";

        private const int LockerStep = 255;
        private static readonly int[] GearRows =
            { RuneRules.HeadSlot, RuneRules.ChestSlot, RuneRules.LegsSlot, RuneRules.NecklaceSlot, RuneRules.RingSlot };

        private void VLocker()
        {
            if (leaf == Leaf.Recycle)
            {
                Outfit o = run.Inventory[vShelf];
                VHeader("장비 분해", () => Go(Leaf.Locker));
                VP(18, 198, 564, 420, VSlate, VGrades[o.Grade]);
                VOutfitStats(o, 218);
                VT(25, 695, 550, 90, $"강화 재료   +{run.DismantleYield(vShelf)}", 32, VGold);
                VT(30, 811, 540, 93, "분해한 장비는 복구할 수 없습니다.\n슬롯에 적용한 강화는 유지됩니다.", 23, VRed);
                VFoot("분해 확정", () =>
                {
                    if (run.Dismantle(vShelf))
                    {
                        SaveGame();
                        Go(Leaf.Locker);
                        Tell("장비를 분해했습니다");
                    }
                });
                return;
            }
            List<int> stored = VStoredGear();
            VHeader("장비 보관함", () => Go(Leaf.Outfit), $"{stored.Count}개");
            VT(22, 105, 552, 58, "장비마다 다른 옵션을 보유합니다.", 22, VMute);
            if (stored.Count == 0)
            {
                VPic(vRun.Bag, 211, 362, 178, 178);
                VT(20, 586, 560, 64, VLockerNotice, 30);
            }
            vScroll = Mathf.Clamp(vScroll, 0, Mathf.Max(0, stored.Count * LockerStep - 890));
            GUI.BeginGroup(VR(0, 166, 600, 890));
            for (int i = (int)(vScroll / LockerStep); i < stored.Count && i * LockerStep - vScroll < 890; i++)
            {
                // 줄 위치는 목록 순서, 장착과 분해는 Inventory 번호를 쓴다.
                int idx = stored[i];
                float y = i * LockerStep - vScroll;
                Outfit o = run.Inventory[idx];
                VP(19, y, 562, 242, VSlate, VGrades[o.Grade]);
                VPic(VOutfitArt(o), 31, y + 12, 94, 88);
                VT(126, y + 9, 437, 54, VOutfitName(o) + "     " + VGearBase(o), 23, VGrades[o.Grade]);
                string opts = "";
                for (int j = 0; j < o.Options.Length; j++)
                {
                    opts += (j == 0 ? "" : "   /   ") + run.Option(o, j);
                }
                VT(117, y + 60, 447, 44, opts, 20);
                VT(33, y + 99, 533, 45, run.GearUnique(o), 21, VGold);
                VP(34, y + 149, 254, 80, VInk, VMint);
                VT(39, y + 149, 244, 80, "장착", 21, VMint);
                VP(308, y + 149, 250, 80, VInk, o.Granted ? VLine : VRed);
                VT(311, y + 149, 244, 80, o.Granted ? "지급 장비 · 분해 불가" : "분해", 21, o.Granted ? VMute : VRed);
                float start = Mathf.Max(0, y + 149);
                float visible = Mathf.Min(890, y + 229) - start;
                if (visible > 0)
                {
                    VLink(34, start + 166, 254, visible, "장착" + idx, () =>
                    {
                        if (run.Equip(idx))
                        {
                            vSlot = o.Slot;
                            SaveGame();
                            Go(Leaf.Outfit);
                        }
                    });
                    if (!o.Granted)
                    {
                        VLink(308, start + 166, 250, visible, "분해" + idx, () => { vShelf = idx; Go(Leaf.Recycle); });
                    }
                }
            }
            GUI.EndGroup();
            VFoot("내 장비로", () => Go(Leaf.Outfit));
        }

        private void VRelicRow(int id, float y, bool selected)
        {
            int grade = Voyage.RelicGrade(id);
            VP(21, y, 558, 141, VSlate, selected ? VGold : VGrades[grade]);
            var icons = vRun.RelicIcons;
            VPic(icons[id % icons.Length], 40, y + 22, 97, 95);
            VT(149, y + 15, 405, 52, Voyage.GradeNames[grade] + "   " + Voyage.RelicNames[id], 25,
                VGrades[grade], TextAnchor.MiddleLeft);
            VT(149, y + 71, 407, 52, Voyage.RelicEffects[id], 22, VWhite, TextAnchor.MiddleLeft);
            if (selected)
            {
                VCheck(516, y + 14, 42);
            }
        }

        private void VRelics()
        {
            VHeader("보유 유물", () => Go(), $"{run.Relics.Count}개");
            VT(16, 107, 568, 59, "이번 항해에서 획득한 유물은 다시 등장하지 않습니다.", 20, VMute);
            if (run.Relics.Count == 0)
            {
                VPic(VI("Relic"), 245, 365, 110, 110);
                VT(15, 504, 570, 75, "정예와 보스를 쓰러뜨리면 유물을 고를 수 있습니다.", 22);
            }
            vScroll = Mathf.Clamp(vScroll, 0, Mathf.Max(0, run.Relics.Count * 157 - 881));
            GUI.BeginGroup(VR(0, 172, 600, 881));
            for (int i = 0; i < run.Relics.Count; i++)
            {
                VRelicRow(run.Relics[i], 157 * i - vScroll, false);
            }
            GUI.EndGroup();
            VFoot("항로로", () => Go());
        }

        private void VPotions()
        {
            VHeader("소모품", () => Go());
            VStatus(137);
            for (int i = 0; i < run.Potions.Length; i++)
            {
                int idx = i;
                int id = run.Potions[i];
                float y = 255 + i * 142;
                VP(22, y, 556, 120, VSlate);
                if (id < 0)
                {
                    VT(25, y, 550, 120, EmptyText, 25, VMute);
                    continue;
                }
                VPic(VI(VFlasks[id]), 38, y + 19, 76, 80);
                VT(111, y, 153, 120, Voyage.PotionNames[id] + " 포션", 22);
                VLink(30, y + 13, 92, 92, "가방" + i,
                    () => VOpenInfo(new Product { Kind = ProductKind.Potion, Code = id }));
                VB(284, y + 18, 126, 84, "사용", () => Done(run.UsePotion(idx), "체력을 회복했습니다"),
                    false, id == 0 && run.Hp < run.MaxHp && run.Phase is VoyagePhase.Rest or VoyagePhase.Shop);
                VB(424, y + 18, 128, 84, vArmed == i ? "폐기 확정" : "폐기", () =>
                {
                    if (vArmed == idx)
                    {
                        VDiscard(idx);
                    }
                    else
                    {
                        vArmed = idx;
                    }
                }, false, !vMapPreview, VRed, 21);
            }
            VT(22, 996, 556, 52, vMapPreview ? "진행 중인 전투가 있어 소모품은 살펴보기만 할 수 있습니다." :
                "전투 밖에서는 상점과 휴식 중 체력 포션만 사용합니다.", 20, VMute);
            VFoot("돌아가기", () => Go());
        }

        // 지도 살펴보기의 변경은 저장되지 않고 전투로 복귀하면 되돌아가므로 받지 않는다.
        private void VDiscard(int index)
        {
            if (!vMapPreview)
            {
                Done(run.Discard(index), "포션을 폐기했습니다");
            }
        }
    }
}
