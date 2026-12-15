using System;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private static readonly string[] ArmorNames = { "미착용", "훈련복", "경장갑", "탄띠 조끼", "중장갑", "보급 장갑" };
        private static readonly string[] ArmorStats = { "방어력 0%", "T1    방어력 5%", "T2    방어력 10%    체력 +10%",
            "T2    방어력 10%    총알 +5", "T3    방어력 15%    체력 +20%", "T3    방어력 15%    총알 +10" };
        private static readonly int[] PassiveSteps = { 2, 5, 1, 1 };
        private static readonly string[] Stats = { "공격력", "체력", "탄창", "방어력" };
        private static readonly string[] Filters = { "전체", "보유", "미보유" };

        private static readonly string[] HomeNames = { "컬렉션", "내 장비", "상점", "패시브" };
        private static readonly Page[] HomeTabs = { Page.Collection, Page.Equipment, Page.Armor, Page.Passive };
        private static readonly int[] HomeIcons = { 12, 3, 4, 5 };

        private void DrawHome()
        {
            Picture(art?.Lobby, 0, 0, 600, 795, ScaleMode.ScaleAndCrop);
            Picture(art?.Engineer, 107, 158, 386, 570);
            Box(20, 20, 560, 72, Panel, 28);
            Icon(0, 53, 32);
            Text(103, 24, 146, 60, profile.Gold.ToString("N0"), 30, Gold, true);
            Icon(1, 320, 32);
            Text(368, 24, 126, 60, profile.Gems.ToString("N0"), 29, Aqua, true);
            if (Button(501, 27, 62, 58, "+", Gold))
            {
                gemReturn = Page.Home;
                page = Page.Gems;
            }

            Picture(art?.Title, 113, 92, 374, 141);
            if (Application.CanStreamedLevelBeLoaded("RuneRoute_Art01") &&
                Button(16, 630, 120, 62, "아트 검수", null, true, 21))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene("RuneRoute_Art01");
                return;
            }
            Box(0, 717, 600, 483, Ink, 0);
            Box(0, 713, 600, 4, Gold, 0);
            DrawHomeLoadout();
            if (Button(30, 805, 540, 96, profile.CanResume ? "이어하기" : "전투 입장", Gold, true, 36))
            {
                if (profile.CanResume)
                {
                    ResumeRun();
                    return;
                }
                page = Page.Difficulty;
            }

            if (profile.CanResume && Button(30, 915, 540, 73, "전투 입장   ·   새 회차"))
            {
                page = Page.Replace;
            }
            else if (!profile.CanResume)
            {
                Center(920, checkpointError.Length > 0 ? checkpointError : "원소를 맞추고 총알을 충전하세요", 23, Faint);
            }

            for (int i = 0; i < 4; i++)
            {
                int x = 21 + 142 * i;
                if (Button(x, 1015, 132, 154, ""))
                {
                    tier = shelf = armorFilter = 0;
                    notice = "";
                    selecting = false;
                    page = HomeTabs[i];
                }
                Icon(HomeIcons[i], x + 33, 1026, 66);
                Text(x, 1094, 132, 54, HomeNames[i], 25, null, true);
            }
        }

        private void DrawHomeLoadout()
        {
            Texture2D weapon = equipmentArt?.WeaponIcon(profile.Starter);
            Texture2D armor = equipmentArt?.ArmorIcon(profile.Armor);
            if (weapon == null && armor == null)
            {
                Center(730, $"기본 무기   {Gear.Names[profile.Starter]}     /     방어구   {ArmorNames[profile.Armor]}", 23, Faint);
                return;
            }

            Picture(weapon, 27, 725, 68, 68);
            Text(96, 725, 194, 30, "기본 무기", 18, Faint);
            Text(96, 752, 194, 41, Gear.Names[profile.Starter], 23, Gold, true);
            Box(299, 734, 2, 50, Slate);
            Picture(armor, 316, 725, 68, 68);
            int left = armor == null ? 310 : 385;
            Text(left, 725, 580 - left, 30, "방어구", 18, Faint);
            Text(left, 752, 580 - left, 41, ArmorNames[profile.Armor], 23, null, true);
        }

        private void DrawLoadoutItem(Texture2D icon, int y, int spacing, string title, string detail,
            int titleSize, int detailSize, Color titleColor, Color detailColor)
        {
            int left = 10;
            if (icon != null)
            {
                Picture(icon, 59, y, 112, 112);
                left = 176;
            }
            Text(left, y, 590 - left, 56, title, titleSize, titleColor, true);
            Text(left, y + spacing, 590 - left, 56, detail, detailSize, detailColor, true);
        }

        private void DrawEquipment()
        {
            BackHeader("내 장비", Page.Home);
            Picture(art?.Lobby, 0, 113, 600, 396, ScaleMode.ScaleAndCrop);
            Picture(art?.Engineer, 154, 86, 292, 426);
            Box(0, 509, 600, 691, Ink, 0);
            DrawLoadoutItem(equipmentArt?.WeaponIcon(profile.Starter), 538, 65, "기본 무기",
                $"T{profile.Starter / 12 + 1}   {Gear.Names[profile.Starter]}", 25, 37, Faint, Gold);
            if (Button(54, 685, 492, 80, "컬렉션에서 변경"))
            {
                tier = profile.Starter / 12;
                shelf = profile.Starter % 12 / 6;
                page = Page.Collection;
            }

            DrawLoadoutItem(equipmentArt?.ArmorIcon(profile.Armor), 810, 60, "방어구   ·   " + ArmorNames[profile.Armor],
                ArmorStats[profile.Armor], 31, 24, Color.white, Aqua);
            if (Button(54, 962, 492, 80, "보유 방어구 변경"))
            {
                armorFilter = 1;
                page = Page.Armor;
            }
            Center(1085, "장비 변경은 다음 출발부터 적용됩니다", 23, Faint);
        }

        private void DrawCollection()
        {
            BackHeader(selecting ? "기본 무기 변경" : "무기 컬렉션", selecting ? Page.Departure : Page.Home, !selecting);
            for (int t = 0; t < 3; t++)
            {
                int count = 0;
                for (int k = 0; k < 12; k++)
                {
                    if (profile.Available(t * 12 + k))
                    {
                        count++;
                    }
                }
                if (Button(18 + t * 190, 115, 182, 73, $"T{t + 1}   {count}/12", tier == t ? Aqua : null))
                {
                    tier = t;
                    shelf = 0;
                    notice = "";
                }
            }

            for (int i = 0; i < 6; i++)
            {
                int code = tier * 12 + shelf * 6 + i;
                if (DrawWeaponCard(code, 211 + 131 * i))
                {
                    return;
                }
            }

            if (Button(18, 1010, 155, 70, "이전 목록", null, shelf == 1, 22))
            {
                shelf = 0;
            }
            Text(175, 1010, 250, 68, $"{shelf + 1} / 2");
            if (Button(427, 1010, 155, 70, "다음 목록", null, shelf == 0, 22))
            {
                shelf = 1;
            }
            Center(1098, notice.Length > 0 ? notice : "회차당 1회 집계  ·  출발 시 사용 횟수 차감", 22, Gold);
        }

        private bool DrawWeaponCard(int code, int y)
        {
            bool available = profile.Available(code);
            bool current = code == (selecting ? starter : profile.Starter);
            int needed = Profile.Required(code);
            WeaponDefinition item = new Gear { Code = code }.Build(1, 1, 1);
            Box(18, y, 564, 120, Panel);
            string status = $"사용 {profile.Uses[code]} / {needed}";
            if (available)
            {
                status = code == Profile.Pistol ? "항상 사용 가능" : $"장착 가능 ×{profile.Charges(code)}   ·   사용 {profile.Uses[code]}";
            }
            Texture2D icon = equipmentArt?.WeaponIcon(code);
            string stats = $"거리 {item.Range}  피해 {item.BaseDamage:0.#}";
            float progress = available ? 1 : (float)profile.Uses[code] / needed;
            if (icon != null)
            {
                Box(28, y + 10, 100, 100, Ink);
                Picture(icon, 28, y + 10, 100, 100);
                Text(132, y + 3, 281, 36, item.Id, 24, current ? Gold : Color.white, true);
                Text(132, y + 38, 281, 30, stats, 19, Faint);
                Text(132, y + 68, 281, 30, status, 18, Aqua);
                Bar(148, y + 102, 249, progress, Aqua, 7);
            }
            else
            {
                Text(25, y + 6, 211, 45, item.Id, 23, current ? Gold : Color.white, true);
                Text(225, y + 6, 193, 45, stats, 20, Faint);
                Text(25, y + 51, 384, 39, status, 20, Aqua);
                Bar(47, y + 95, 340, progress, Aqua, 8);
            }
            if (available)
            {
                if (Button(423, y + 20, 143, 80, current ? "장착 중" : "장착", Aqua, !current))
                {
                    if (selecting)
                    {
                        starter = code;
                        switched = true;
                        selecting = false;
                        page = Page.Departure;
                    }
                    else if (profile.SetStarter(code))
                    {
                        SaveProfile();
                        notice = item.Id + " 장착 완료";
                    }
                    return true;
                }
            }
            else if (Button(423, y + 20, 143, 80, selecting ? "잠김" : $"보석 {Profile.GemPrices[tier]}", Gold, !selecting, 22))
            {
                if (profile.BuyTicket(code))
                {
                    profile.SetStarter(code);
                    SaveProfile();
                    notice = "1회 사용권 구매 및 장착 완료";
                }
                else
                {
                    notice = "보석이 부족합니다";
                }
            }

            return false;
        }

        private void DrawArmor()
        {
            BackHeader("방어구 상점", Page.Home, true);
            for (int i = 0; i < 3; i++)
            {
                if (Button(17 + i * 190, 120, 184, 72, Filters[i], armorFilter == i ? Aqua : null))
                {
                    armorFilter = i;
                    notice = "";
                }
            }

            int y = 221;
            for (int i = 1; i <= 5; i++)
            {
                bool owned = profile.Owned[i];
                if ((armorFilter == 1 && !owned) || (armorFilter == 2 && owned))
                {
                    continue;
                }

                Box(18, y, 564, 140, Panel);
                Texture2D icon = equipmentArt?.ArmorIcon(i);
                if (icon != null)
                {
                    Box(28, y + 20, 100, 100, Ink);
                    Picture(icon, 28, y + 20, 100, 100);
                    Text(132, y + 13, 260, 58, ArmorNames[i], 28, Gold, true);
                    Text(132, y + 71, 260, 47, ArmorStats[i], 21);
                }
                else
                {
                    Picture(art?.Armor[i - 1], 35, y + 4, 71, 71);
                    Text(83, y + 7, 230, 60, ArmorNames[i], 28, Gold, true);
                    Text(28, y + 68, 355, 51, ArmorStats[i], 21);
                }
                string action = owned ? "장착" : $"보석 {Profile.ArmorPrices[i]}";
                if (Button(398, y + 25, 165, 90, profile.Armor == i ? "장착 중" : action, owned ? Aqua : Gold, profile.Armor != i, 22))
                {
                    if (profile.Equip(i))
                    {
                        SaveProfile();
                        notice = ArmorNames[i] + " 장착 완료";
                    }
                    else
                    {
                        notice = "보석이 부족합니다";
                    }
                    return;
                }
                y += 155;
            }
            if (y == 221)
            {
                Center(507, "해당하는 방어구가 없습니다", 25, Faint);
            }
            if (Button(28, 1010, 544, 76, "방어구 해제", null, profile.Armor != 0) && profile.Equip(0))
            {
                notice = "방어구 해제 완료";
                SaveProfile();
            }
            Center(1104, notice.Length > 0 ? notice : "구매한 방어구는 영구 보유합니다", 22, Faint);
        }

        private void DrawPassives()
        {
            BackHeader("패시브", Page.Home);
            Icon(0, 259, 131, 82);
            Center(225, $"보유 골드   {profile.Gold:N0} G", 34, Gold);
            Center(296, "최대 레벨을 제외한 한 항목이 무작위로 오릅니다", 22, Faint);
            for (int i = 0; i < 4; i++)
            {
                int y = 382 + i * 135;
                int level = profile.Levels[i];
                int bonus = level * PassiveSteps[i];
                string unit = i == 0 || i == 3 ? "%" : "";
                Box(30, y, 540, 122, Panel);
                Texture2D icon = equipmentArt?.PassiveIcon(i);
                Picture(icon, 49, y + 5, 72, 72);
                int left = icon != null ? 121 : 45;
                Text(left, y + 10, 235 - left, 58, Stats[i], 29, null, true);
                Text(235, y + 10, 320, 58, $"Lv. {level}     +{bonus}{unit}", 26, Aqua);
                Bar(62, y + 83, 476, level / 10f, Aqua);
            }

            bool maxed = Array.TrueForAll(profile.Levels, v => v == 10);
            Center(949, notice, 25, Gold);
            if (Button(30, 1046, 540, 102, maxed ? "모두 최대 레벨" : "무작위 강화   ·   100 G", Gold, !maxed && profile.Gold >= 100))
            {
                int id = profile.Improve(dice);
                if (id >= 0)
                {
                    notice = $"{Stats[id]}   Lv. {profile.Levels[id] - 1}  →  Lv. {profile.Levels[id]}";
                    SaveProfile();
                }
            }
        }
    }
}
