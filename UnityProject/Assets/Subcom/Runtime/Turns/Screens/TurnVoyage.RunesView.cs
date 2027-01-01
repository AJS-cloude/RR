using System.Collections.Generic;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom.Turns
{
    // 룬 장착 화면과 확인 창의 그리기, 룬 표시(배지·꼬리표·효과 문구).
    public sealed partial class TurnVoyage
    {
        private const int RuneColumns = 3;
        private const float RuneListTop = 638;
        private const float RuneListHeight = 316;
        private const float RuneCellStep = 108;
        private const float RuneCellHeight = 100;
        private const float RuneHoleSize = 120;
        private static readonly Color VStone = new Color32(40, 42, 54, 255);
        private static readonly Color VCream = new Color32(255, 240, 208, 255);

        // 룬 전용 그림이 오면 이 안만 바꾼다. 색만으로 구별하지 않도록 원소 글자와 티어 점을 함께 그린다.
        private void VRuneBadge(float x, float y, float size, int code, bool marked = false, bool faded = false)
        {
            int tier = RuneRules.TierOf(code);
            Color old = GUI.color;
            GUI.color = new Color(1, 1, 1, faded ? .4f : 1);
            float rim = Mathf.Max(3, size * .06f);
            float corner = size * .16f;
            VRound(x, y, size, size, VGrades[tier - 1] * GUI.color, corner);
            VRound(x + rim, y + rim, size - rim * 2, size - rim * 2, VStone * GUI.color, corner - rim * .6f);
            string letter = RuneRules.ElementNames[(int)RuneRules.ElementOf(code)].Substring(0, 1);
            VT(x, y + size * .08f, size, size * .6f, letter, Mathf.RoundToInt(size * .46f), VCream);
            float dot = size * .11f;
            float gap = size * .15f;
            for (int i = 0; i < tier; i++)
            {
                VRound(x + size / 2 + (i - (tier - 1) / 2f) * gap - dot / 2, y + size * .74f, dot, dot,
                    VGrades[tier - 1] * GUI.color, dot / 2);
            }
            if (marked)
            {
                // 파편 예정. 오른쪽 위에 금이 간 느낌표를 붙인다.
                float chip = size * .36f;
                VRound(x + size - chip * .8f, y - chip * .2f, chip, chip, VRed, chip * .2f);
                VT(x + size - chip * .8f, y - chip * .2f, chip, chip, "!", Mathf.RoundToInt(chip * .8f), VInk);
            }
            GUI.color = old;
        }

        private static void VRound(float x, float y, float w, float h, Color color, float corner) =>
            GUI.DrawTexture(VR(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, corner);

        // 상품 그림. 룬은 그림 대신 배지를 같은 자리 가운데에 그린다.
        private void VItemPic(Product item, float x, float y, float w, float h, bool faded = false)
        {
            if (item.Kind != ProductKind.Rune)
            {
                VPic(VItemArt(item), x, y, w, h, ScaleMode.ScaleToFit, faded ? new Color(1, 1, 1, .35f) : null);
                return;
            }
            bool two = item.RuneOther > 0;
            float size = Mathf.Min(two ? w * .47f : w, h);
            float top = y + (h - size) / 2;
            VRuneBadge(two ? x : x + (w - size) / 2, top, size, item.Code, false, faded);
            if (two)
            {
                // 고르기 전의 보스 룬은 두 후보를 나란히 보인다.
                VRuneBadge(x + w - size, top, size, item.RuneOther - 1, false, faded);
            }
        }

        private (string text, Color color) VRuneTag(Rune rune, bool inMain = false)
        {
            if (rune.Marked)
            {
                return inMain ? ("메인에 있으면\n보유", VGold) : ("파편 예정", VRed);
            }
            if (rune.Gained)
            {
                return ("이번 항해", VMint);
            }
            return !run.Active && VInStartLayout(rune.Id) ? ("시작 배치", VGold) : ("", VMute);
        }

        private const string MissingStartRune = "비어 있음\n다른 곳에서\n쓰는 중";

        // 칸 하나. mainRune은 스킬의 상태 이상을 정하는 무기의 첫 칸, note는 빈 칸에 적을 사유다.
        private void VDrawHole(float x, float y, Rune rune, bool mainRune, bool selected, bool inMain, bool dim, string note)
        {
            VP(x, y, RuneHoleSize, RuneHoleSize, selected ? VLine : VSlate, selected ? VGold : VLine);
            if (rune == null)
            {
                bool plain = note == null;
                VT(x, y + (plain ? 14 : 4), RuneHoleSize, plain ? 62 : 50, "+", 44, selected ? VGold : VMute);
                VT(x + 5, y + (plain ? 78 : 54), RuneHoleSize - 10, plain ? 38 : 62, note ?? EmptyText, 16, VMute);
            }
            else
            {
                VRuneBadge(x + (mainRune ? 32 : 27), y + 9, 66, RuneRules.Code(rune.Element, rune.Tier), rune.Marked);
                var (tag, color) = VRuneTag(rune, inMain);
                bool tagged = rune.Marked || rune.Gained;
                VT(x + 4, y + 78, RuneHoleSize - 8, 38, tagged ? tag : VRuneName(rune), 16, tagged ? color : VWhite);
            }
            if (mainRune)
            {
                VT(x + 5, y + 5, 26, 26, "주", 18, VGold);
            }
            if (dim)
            {
                VC(x + 2, y + 2, RuneHoleSize - 4, RuneHoleSize - 4, new Color(0, .04f, .1f, .6f));
            }
        }

        private void VRunePage()
        {
            bool sailing = run.Active;
            VHeader(sailing ? "가방" : "룬 장착", () => Go(vRuneFrom), sailing
                ? $"룬 {run.Pouch.Count(RunePlace.Bag)}/{RunePouch.BagSpare}"
                : $"보관함\n{run.Pouch.Count(RunePlace.Storage)}/{RunePouch.StorageLimit}");
            VB(18, 112, 276, 80, sailing ? "무기" : "시작 무기", () => VPickRuneTab(false), !vRuneGear);
            VB(306, 112, 276, 80, "장비", () => VPickRuneTab(true), vRuneGear);
            VRuneTargets();
            RuneSockets sockets = VRuneSockets();
            Rune picked = run.Pouch.Find(vRunePick);
            VRuneHoles(sockets, picked);
            VP(18, 498, 564, 108, VInk, VLine);
            string[] lines = VRuneEffectLines(sockets, out bool capped);
            for (int i = 0; i < lines.Length; i++)
            {
                VT(30, 502 + i * 33, 540, 33, lines[i], 20, i == 0 ? VWhite : VMute,
                    TextAnchor.MiddleLeft);
            }
            if (capped)
            {
                VT(200, 608, 376, 28, "상한에 닿은 효과가 있습니다", 19, VGold, TextAnchor.MiddleRight);
            }
            VRuneList();
            VRuneDetail(sockets, picked);
            var (label, block) = VRuneButton();
            // 빼기는 끼우기와 같은 자리라 색을 달리해 방금 끼운 룬을 모르고 빼지 않게 한다.
            VB(24, 1088, 552, 85, label, () => VUseRune(false), block == null && label != RemoveLabel, block == null,
                null, 30);
        }

        private void VRuneTargets()
        {
            if (vRuneGear)
            {
                for (int i = 0; i < GearRows.Length; i++)
                {
                    int slot = GearRows[i];
                    int item = run.Equipped[slot];
                    float x = 18 + i * 114;
                    VP(x, 204, 108, 93, VSlate, slot == vSlot ? VGold : VLine);
                    VPic(item >= 0 ? VOutfitArt(run.Inventory[item]) : VI("SlotEmpty"), x + 24, 209, 60, 56,
                        ScaleMode.ScaleToFit, item >= 0 ? null : new Color(1, 1, 1, .35f));
                    VT(x + 4, 265, 100, 28, Voyage.SlotNames[slot], 18,
                        item >= 0 ? VGrades[run.Inventory[item].Grade] : VMute);
                    VLink(x, 204, 108, 93, "룬장비" + slot, () =>
                    {
                        vSlot = slot;
                        VAimRune();
                    });
                }
                int worn = run.Equipped[vSlot];
                VT(18, 306, 564, 48, worn < 0 ? Voyage.SlotNames[vSlot] + "  ·  " + EmptyText :
                    VOutfitName(run.Inventory[worn]), 26, worn < 0 ? VMute : VGrades[run.Inventory[worn].Grade]);
                return;
            }
            if (!run.Active)
            {
                VPic(vEquipment.WeaponIcon(vWeapon), 40, 206, 110, 90);
                VT(166, 210, 410, 44, $"고른 무기: {Gear.Names[vWeapon]} T{vWeapon / 12 + 1}", 25, VGold, TextAnchor.MiddleLeft);
                VT(166, 254, 410, 36, "컬렉션에서 바꿉니다", 20, VMute, TextAnchor.MiddleLeft);
                VT(18, 306, 564, 48, "출항할 때 끼울 룬을 기억합니다.", 22, VWhite);
                return;
            }
            VWeaponBar(204, "룬무기", i =>
            {
                vRuneWeapon = i;
                VAimRune();
            }, null, vRuneWeapon);
            VT(56, 206, 48, 26, "메인", 17, VGold);
            int code = run.Weapons[vRuneWeapon].Code;
            VT(18, 306, 564, 48, $"{Gear.Names[code]} T{code / 12 + 1}  ·  {VRuneSeat(vRuneWeapon)}", 26, VGold);
        }

        private static string VRuneSeat(int weapon) => weapon == 0 ? "메인 무기" : $"{weapon + 1}번 보조 무기";

        private void VRuneHoles(RuneSockets sockets, Rune picked)
        {
            if (sockets == null)
            {
                VT(18, 364, 564, RuneHoleSize, "착용한 장비가 없습니다.", 24, VMute);
                return;
            }
            float left = VHoleLeft(300, sockets.Ids.Length);
            bool dim = vRuneGear && picked != null && picked.Gained;
            for (int i = 0; i < sockets.Ids.Length; i++)
            {
                int hole = i;
                float x = left + i * (RuneHoleSize + 16);
                string note = VRuneStart && VStartMissing(vWeapon, i) ? MissingStartRune : null;
                VDrawHole(x, 364, run.Pouch.Find(sockets.Ids[i]), i == 0 && !vRuneGear, i == vRuneHole,
                    run.Active && !vRuneGear && vRuneWeapon == 0, dim, note);
                VLink(x, 364, RuneHoleSize, RuneHoleSize, "룬칸" + i, () => VPickHole(hole));
            }
        }

        private static float VHoleLeft(float center, int count) => center - (count * (RuneHoleSize + 16) - 16) / 2;

        private void VRuneList()
        {
            List<Rune> stock = VRuneStock();
            VT(24, 608, 552, 28, run.Active ? "가방의 룬" : "보관함의 룬", 19, VMute, TextAnchor.MiddleLeft);
            if (stock.Count == 0)
            {
                bool none = run.Pouch.Runes.Count == 0;
                VT(24, 720, 552, 50, none ? "아직 룬이 없습니다." : run.Active ? "가방에 룬이 없습니다." :
                    "보관함에 룬이 없습니다.", 26, VWhite);
                VT(24, 774, 552, 44, none ? "상점과 정예·보스 전투에서 얻습니다." : "", 21, VMute);
                return;
            }
            int rows = (stock.Count + RuneColumns - 1) / RuneColumns;
            vScroll = Mathf.Clamp(vScroll, 0, Mathf.Max(0, rows * RuneCellStep - 8 - RuneListHeight));
            GUI.BeginGroup(VR(0, RuneListTop, 600, RuneListHeight));
            for (int i = 0; i < stock.Count; i++)
            {
                Rune rune = stock[i];
                float x = 18 + i % RuneColumns * 192;
                float y = i / RuneColumns * RuneCellStep - vScroll;
                float start = Mathf.Max(0, y);
                float visible = Mathf.Min(RuneListHeight, y + RuneCellHeight) - start;
                if (visible <= 0)
                {
                    continue;
                }
                bool chosen = rune.Id == vRunePick;
                VP(x, y, 180, RuneCellHeight, chosen ? VLine : VSlate, chosen ? VGold : VLine);
                VRuneBadge(x + 9, y + 8, 54, RuneRules.Code(rune.Element, rune.Tier), rune.Marked);
                var (tag, color) = VRuneTag(rune);
                VT(x + 72, y + 10, 104, 50, tag, 19, color);
                VT(x + 6, y + 64, 168, 34, VRuneName(rune), 20, VGrades[rune.Tier - 1]);
                // 가장자리에 걸친 칸은 누르는 자리가 작아지므로 더 올려야 눌린다.
                if (visible >= 80)
                {
                    VLink(x, start + RuneListTop, 180, visible, "룬" + rune.Id, () => vRunePick = rune.Id);
                }
            }
            GUI.EndGroup();
        }

        private void VRuneDetail(RuneSockets sockets, Rune picked)
        {
            VP(18, 962, 564, 116, VInk, VLine);
            string block = VRuneButton().block;
            Rune shown = picked;
            if (shown == null && sockets != null && sockets.Has(vRuneHole))
            {
                shown = run.Pouch.Find(sockets.Ids[vRuneHole]);
            }
            if (shown == null)
            {
                VT(30, 966, 540, 108, string.IsNullOrEmpty(block) ? "룬을 고르면 바뀌는 효과를 보여 드립니다." : block, 21,
                    string.IsNullOrEmpty(block) ? VMute : VRed);
                return;
            }
            string state = shown.Marked ? "  ·  파편 예정" : "";
            VT(30, 966, 540, 36, $"{VRuneName(shown)}{state}  ·  {VRuneUse(shown.Element)}", 21, VGrades[shown.Tier - 1],
                TextAnchor.MiddleLeft);
            if (!string.IsNullOrEmpty(block))
            {
                VT(30, 1002, 540, 72, block, 21, VRed, TextAnchor.MiddleLeft);
                return;
            }
            string change = VRuneChange(sockets, picked);
            VT(30, 1002, 540, 72, (picked == null ? "빼면  " : "끼우면  ") + change, 20, VMint, TextAnchor.MiddleLeft);
        }

        private string VRuneUse(Element element)
        {
            string name = RuneRules.ElementNames[(int)element];
            if (!vRuneGear)
            {
                string ailment = VAilment(VTargetWeapon, element);
                return ailment == null ? $"{name} 추가 피해" : $"{name} 추가 피해, 첫 칸이면 {ailment}";
            }
            if (vSlot == RuneRules.NecklaceSlot || vSlot == RuneRules.RingSlot)
            {
                return name + " 타일 효과";
            }
            return element switch
            {
                Element.Fire => "피격 시 반격",
                Element.Water => "최대 HP",
                Element.Lightning => "시작 방어도",
                Element.Wind => "바람 장전",
                _ => "대지 상한"
            };
        }

        private int VTargetWeapon => run.Active ? run.Weapons[vRuneWeapon].Code : vWeapon;

        // 첫 칸의 룬이 스킬에 붙이는 상태 이상. 스킬이 없거나 보호막이면 null이다.
        private static string VAilment(int code, Element element)
        {
            var weapon = new TurnWeapon(code) { MainRune = (int)element + 1 };
            return weapon.Tier == 1 || weapon.SkillAim == TurnAim.Support ? null :
                $"{TurnEnemy.ConditionName(weapon.Ailment)} {weapon.AilmentTurns}턴";
        }

        private string[] VRuneEffectLines(RuneSockets sockets, out bool capped)
        {
            if (vRuneGear)
            {
                RuneGearBonus worn = run.WornBonus;
                capped = worn.Capped;
                return VGearLines(worn);
            }
            RuneWeaponBonus bonus = RuneWeaponBonus.Of(run.Pouch, sockets, run.WornBonus);
            capped = bonus.Capped;
            var damage = new List<string>();
            foreach (Element element in RuneRules.Order)
            {
                if (bonus.Extra[(int)element] > 0)
                {
                    damage.Add($"{RuneRules.ElementNames[(int)element]} +{bonus.Extra[(int)element]}%");
                }
            }
            string pairs = VPairNames(RunePairs.Active(RuneWeaponBonus.Socketed(run.Pouch, sockets)));
            return new[]
            {
                damage.Count == 0 ? "끼운 룬이 없습니다." : "추가 피해   " + string.Join(" · ", damage),
                pairs.Length == 0 ? "짝   없음" : $"짝 {pairs}   무기 공격력 +{bonus.PairPercent}%",
                VSkillLine(VTargetWeapon, bonus, damage.Count > 0)
            };
        }

        private static string VSkillLine(int code, RuneWeaponBonus bonus, bool any)
        {
            var weapon = new TurnWeapon(code);
            if (weapon.Tier == 1)
            {
                return "T1 무기는 스킬이 없어 상태 이상은 없고 추가 피해와 짝만 적용됩니다.";
            }
            if (weapon.SkillAim == TurnAim.Support)
            {
                return "카빈 스킬은 보호막이라 상태 이상이 붙지 않아요.";
            }
            if (!bonus.Main.HasValue)
            {
                return any ? "주 룬이 없어 스킬에 상태 이상이 붙지 않습니다." : "첫 칸의 룬이 스킬의 상태 이상을 정합니다.";
            }
            return $"스킬   {VAilment(code, bonus.Main.Value)}  ·  {RuneRules.ElementNames[(int)bonus.Main.Value]} 타일이면 충전 2";
        }

        private static string VPairNames(List<RunePair> pairs) =>
            string.Join("·", pairs.ConvertAll(pair => RunePairs.Names[(int)pair.Kind]));

        // 방어구, 장신구 타일, 짝·공명을 한 줄씩 쓰고 값이 없는 줄은 뺀다.
        private static string[] VGearLines(RuneGearBonus worn)
        {
            var groups = new[] { new List<string>(), new List<string>(), new List<string>() };
            foreach (var (group, name, value, unit) in VGearEffects(worn))
            {
                groups[group].Add($"{name} +{value}{unit}");
            }
            if (worn.Pairs.Count > 0)
            {
                groups[2].Insert(0, "짝 " + VPairNames(worn.Pairs));
            }
            var lines = new List<string>();
            foreach (List<string> group in groups)
            {
                if (group.Count > 0)
                {
                    lines.Add(string.Join(" · ", group));
                }
            }
            return lines.Count == 0 ? new[] { "착용한 장비에 끼운 룬이 없습니다." } : lines.ToArray();
        }

        private static List<(int group, string name, int value, string unit)> VGearEffects(RuneGearBonus worn)
        {
            var all = new List<(int group, string name, int value, string unit)>
            {
                (0, "반격", worn.Counter, ""),
                (0, "HP", worn.HealthPercent, "%"),
                (0, "시작 방어도", worn.StartArmor, ""),
                (0, "바람 장전", worn.WindReload, "%p"),
                (0, "대지 상한", worn.EarthCap, "%p")
            };
            foreach (Element element in RuneRules.Order)
            {
                all.Add((1, RuneRules.ElementNames[(int)element] + " 타일", worn.TileAdd[(int)element], ""));
            }
            all.Add((2, "공격력", worn.AttackPercent, "%"));
            all.Add((2, "시작 FEVER", worn.FeverStart, ""));
            all.Add((2, "스킬 피해", worn.SkillPercent, "%"));
            if (worn.Resonance.HasValue)
            {
                all.Add((2, $"공명 {RuneRules.ElementNames[(int)worn.Resonance.Value]} 피해", worn.ResonanceBonus, "%"));
            }
            all.RemoveAll(effect => effect.value == 0);
            return all;
        }

        private List<(int group, string name, int value, string unit)> VWeaponEffects(RuneSockets sockets)
        {
            RuneWeaponBonus bonus = RuneWeaponBonus.Of(run.Pouch, sockets, run.WornBonus);
            var all = new List<(int group, string name, int value, string unit)>();
            foreach (Element element in RuneRules.Order)
            {
                all.Add((0, RuneRules.ElementNames[(int)element], bonus.Extra[(int)element], "%"));
            }
            string pairs = VPairNames(RunePairs.Active(RuneWeaponBonus.Socketed(run.Pouch, sockets)));
            all.Add((1, "짝 " + pairs, bonus.PairPercent, "%"));
            all.RemoveAll(effect => effect.value == 0);
            return all;
        }

        /// <summary>고른 칸을 picked로 바꾸거나(null이면 빼기) 했을 때 달라지는 값. 저장값은 바꾸지 않는다.</summary>
        private string VRuneChange(RuneSockets sockets, Rune picked)
        {
            int id = picked?.Id ?? 0;
            var changes = new List<string>();
            if (vRuneGear)
            {
                VAddChanges(changes, VGearEffects(run.WornBonus),
                    VGearEffects(run.PreviewGear(run.Equipped[vSlot], vRuneHole, id)));
            }
            else
            {
                var next = new RuneSockets { Ids = (int[])sockets.Ids.Clone() };
                // 시작 배치에서 이미 쓰는 룬은 그 칸에서 옮겨 온다.
                int used = id > 0 ? System.Array.IndexOf(next.Ids, id) : -1;
                if (used >= 0)
                {
                    next.Ids[used] = 0;
                }
                next.Ids[vRuneHole] = id;
                VAddChanges(changes, VWeaponEffects(sockets), VWeaponEffects(next));
                string before = VMainAilment(sockets);
                string after = VMainAilment(next);
                if (before != after)
                {
                    changes.Add($"스킬 {before ?? "없음"} → {after ?? "없음"}");
                }
            }
            if (changes.Count == 0)
            {
                return "바뀌는 값이 없습니다.";
            }
            int split = changes.Count > 2 ? (changes.Count + 1) / 2 : changes.Count;
            string first = string.Join("  ·  ", changes.GetRange(0, split));
            return split == changes.Count ? first : first + "\n" + string.Join("  ·  ", changes.GetRange(split, changes.Count - split));
        }

        private string VMainAilment(RuneSockets sockets)
        {
            Rune main = run.Pouch.Find(sockets.Ids[0]);
            return main == null ? null : VAilment(VTargetWeapon, main.Element);
        }

        private static void VAddChanges(List<string> changes, List<(int group, string name, int value, string unit)> before,
            List<(int group, string name, int value, string unit)> after)
        {
            foreach (var (_, name, value, unit) in before)
            {
                int next = after.Find(effect => effect.name == name).value;
                if (next != value)
                {
                    changes.Add($"{name} +{value}{unit} → +{next}{unit}");
                }
            }
            foreach (var (_, name, value, unit) in after)
            {
                if (!before.Exists(effect => effect.name == name))
                {
                    changes.Add($"{name} +0{unit} → +{value}{unit}");
                }
            }
        }

        // 컬렉션의 시작 룬 줄. 칸을 누르면 룬 장착 화면의 시작 무기 탭이 그 칸을 고른 채 열린다.
        private void VStartRuneRow()
        {
            const float top = 898;
            VP(18, 866, 564, 184, VInk, VLine);
            VT(36, top, 120, 40, "시작 룬", 26, VGold, TextAnchor.MiddleLeft);
            VT(36, top + 42, 124, 64, "칸을 눌러\n끼웁니다.", 19, VMute, TextAnchor.MiddleLeft);
            RuneSockets sockets = VStartLayout(vWeapon);
            for (int i = 0; i < sockets.Ids.Length; i++)
            {
                int hole = i;
                float x = 166 + i * (RuneHoleSize + 16);
                VDrawHole(x, top, run.Pouch.Find(sockets.Ids[i]), i == 0, false, false, false,
                    VStartMissing(vWeapon, i) ? MissingStartRune : null);
                VLink(x, top, RuneHoleSize, RuneHoleSize, "시작룬" + i, () => VOpenRunes(Leaf.Collection, false, hole));
            }
        }

        // 가방의 룬 칸이 가득 찼을 때의 룬 하나. 원래 갖고 있던 룬은 금색 테두리와 '내 룬'으로 구별한다.
        private void VClaimedRuneCard(int index, float x, float y)
        {
            Rune owned = run.BagRune(index);
            bool mine = !owned.Gained;
            if (index == vArmed)
            {
                VP(x - 5, y - 5, 280, 125, VWhite, VWhite);
            }
            VP(x, y, 270, 115, index == vArmed ? VLine : VSlate, mine ? VGold : VLine);
            VRuneBadge(x + 14, y + 20, 74, RuneRules.Code(owned.Element, owned.Tier), owned.Marked);
            VT(x + 100, y + 16, 162, 42, VRuneName(owned), 22, VWhite, TextAnchor.MiddleLeft);
            var (tag, color) = mine ? ("내 룬", VGold) : VRuneTag(owned);
            VT(x + 100, y + 60, 162, 36, tag, 20, color, TextAnchor.MiddleLeft);
            VLink(x, y, 270, 115, VRuneName(owned), () => vArmed = index);
        }

        private string VDropWarning()
        {
            Rune owned = run.BagRune(vArmed);
            if (owned == null || owned.Gained)
            {
                return "버린 룬은 사라지며 파편을 주지 않습니다.";
            }
            return "내 룬입니다. 버리면 영영 사라집니다." + (VInStartLayout(owned.Id) ? " 시작 배치에서도 빠집니다." : "");
        }

        // 뒤 화면을 그린 다음에 호출한다. 여기서 등록한 동작만 누를 수 있다.
        // 취소는 창을 연 아래 버튼과 같은 자리라 연타가 확정으로 이어지지 않는다.
        private void VDrawRuneAsk()
        {
            if (vRuneAsk == RuneAsk.None)
            {
                return;
            }
            VC(0, 0, 600, 1200, new Color(0, 0, 0, .78f));
            vActions.Clear();
            VP(24, 430, 552, 400, VSlate, VGold);
            if (vRuneAsk == RuneAsk.Mark)
            {
                Rune rune = run.Pouch.Find(vRunePick);
                VT(44, 450, 512, 60, "파편 예정으로 끼울까요?", 32, VGold);
                VRuneBadge(262, 524, 76, RuneRules.Code(rune.Element, rune.Tier), true);
                VT(44, 612, 512, 42,
                    $"{VRuneName(rune)} → {vRuneWeapon + 1}번 {Gear.Names[run.Weapons[vRuneWeapon].Code]}(보조)", 24, VMint);
                VT(44, 664, 512, 70, "항해가 끝날 때 메인 무기(1번)에 없으면\n" +
                    $"룬이 사라지고 파편 {RunePouch.FragmentValue(rune.Tier)}개가 됩니다.", 23, VRed);
                VT(44, 742, 512, 70, "빼거나 무기를 바꿔도 표시는 남습니다.\n메인에 끼우면 그대로 가집니다.", 22);
                VB(24, 968, 552, 84, "파편 예정으로 끼우기", () => VUseRune(true), true, true, null, 28);
            }
            else
            {
                Rune owned = run.BagRune(vArmed);
                VT(44, 450, 512, 60, "내 룬을 버릴까요?", 32, VGold);
                VRuneBadge(254, 530, 92, RuneRules.Code(owned.Element, owned.Tier), owned.Marked);
                VT(44, 640, 512, 50, $"'{VRuneName(owned)}'", 27);
                VT(44, 700, 512, 44, "버리면 되돌릴 수 없습니다.", 24, VRed);
                if (VInStartLayout(owned.Id))
                {
                    VT(44, 748, 512, 44, "시작 배치에서도 빠집니다.", 22, VRed);
                }
                VB(24, 968, 552, 84, "버리기", () => VAccept(vArmed, "획득"), false, true, VRed, 28);
            }
            VB(24, 1088, 552, 85, "취소", VCloseRuneAsk, false, true, null, 30);
        }
    }
}
