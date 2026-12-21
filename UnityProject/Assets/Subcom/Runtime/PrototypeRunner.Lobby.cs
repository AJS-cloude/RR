using System;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private static readonly string[] ArmorNames = { "미착용", "훈련복", "경장갑", "탄띠 조끼", "중장갑", "보급 장갑" };
        private static readonly string[] ArmorStats = { "방어력 0%", "T1  방어력 5%", "T2  방어력 10%  체력 +10%",
            "T2  방어력 10%  총알 +5", "T3  방어력 15%  체력 +20%", "T3  방어력 15%  총알 +10" };
        private static readonly int[] PassiveSteps = { 2, 5, 1, 1 };
        private static readonly string[] Stats = { "공격력", "체력", "탄창", "방어력" };
        private static readonly string[] Filters = { "전체", "보유", "미보유" };

        private static readonly string[] HomeNames = { "컬렉션", "내 장비", "상점", "패시브" };
        private static readonly Page[] HomeTabs = { Page.Collection, Page.Equipment, Page.Armor, Page.Passive };

        private Texture2D HomeIcon(int index)
        {
            switch (index)
            {
                case 0: return uiArt.Chest;
                case 1: return art.Bag;
                case 2: return battleArt.Shield;
                default: return uiArt.Feather;
            }
        }

        private void DrawCover()
        {
            Color navy = new Color32(12, 27, 45, 255);
            Color ivory = new Color32(255, 246, 227, 255);
            Color honey = new Color32(255, 209, 138, 255);
            float height = CanvasWidth * art.Cover.height / art.Cover.width;
            Picture(art.Cover, 0, 0, CanvasWidth, height);
            TintedPicture(uiArt.Veil, 0, 570, CanvasWidth, 440, navy, ScaleMode.StretchToFill);
            Box(0, 1006, CanvasWidth, CanvasHeight - 1006, navy, 0);
            TintedPicture(art.CoverCrest, 264, 706, 72, 72, honey);
            TintedPicture(art.CoverTitle, 150, 800, 300, 77, ivory);
            TintedPicture(art.CoverEnglishTitle, 205, 900, 190, 18, honey);
            TintedPicture(uiArt.Track, 131, 944, 338, 18, honey);
            TintedPicture(art.CoverTagline, 202.5f, 984, 195, 26, ivory);
            Box(94, 1050, 412, 85, honey, 7);
            TintedPicture(art.CoverStart, 246, 1076, 108, 32, navy);
            TintedPicture(uiArt.Wing, 428, 1079, 48, 27, navy);
            if (GUI.Button(new Rect(0, 0, CanvasWidth, CanvasHeight), GUIContent.none, GUIStyle.none))
            {
                DismissCover();
            }
        }

        private void DrawHome()
        {
            Picture(art.Lobby, 0, 0, 600, 830, ScaleMode.ScaleAndCrop);
            TintedPicture(uiArt.FadeTop, 0, 0, 600, 264, Ink, ScaleMode.StretchToFill);
            Picture(battleArt.Shadow, 186, 672, 228, 26);
            DrawPortrait(187, 540, false);
            TintedPicture(uiArt.Veil, 0, 622, 600, 168, Ink, ScaleMode.StretchToFill);
            ArtPanel(20, 20, 560, 72, Ink);
            Icon(0, 53, 32);
            Text(103, 24, 146, 60, profile.Gold.ToString("N0"), 30, Gold, true);
            Icon(1, 320, 32);
            Text(368, 24, 126, 60, profile.Gems.ToString("N0"), 29, Aqua, true);
            if (RoundButton(uiArt.Plus, 505, 30, 52, Gold))
            {
                gemReturn = Page.Home;
                page = Page.Gems;
            }

            Picture(art?.Title, 113, 92, 374, 141);
            Box(0, 790, 600, 410, Ink, 0);
            ArtPanel(20, 716, 560, 81, Ink);
            DrawHomeLoadout();
            TintedPicture(uiArt.Go, 30, 805, 540, 96, Gold, ScaleMode.StretchToFill);
            TintedPicture(uiArt.GoRim, 30, 805, 540, 96, BattleWhite, ScaleMode.StretchToFill);
            Picture(art.Nodes[0], 71, 816, 74, 74);
            if (profile.CanResume)
            {
                Text(151, 805, 298, 96, "이어하기", 36, Ink, true);
            }
            else
            {
                Text(151, 810, 298, 51, "첫 항해", 34, Ink, true);
                Text(151, 859, 298, 31, "화 권총   ·   일반 8×8", 19, Ink);
            }
            TintedPicture(uiArt.Wing, 466, 835, 62, 36, Ink);
            if (GUI.Button(new Rect(30, 805, 540, 96), GUIContent.none, GUIStyle.none))
            {
                if (profile.CanResume)
                {
                    ResumeRun();
                    return;
                }
                StartFirstVoyage();
                return;
            }

            if (profile.CanResume && Button(30, 915, 540, 73, "전투 입장   ·   새 회차"))
            {
                page = Page.Replace;
            }
            else if (!profile.CanResume)
            {
                if (Button(30, 915, 540, 73, "직접 설정   ·   난이도와 장비 선택", null, true, 24))
                {
                    page = Page.Difficulty;
                }
            }
            if (checkpointError.Length > 0 || notice.Length > 0)
            {
                ArtPanel(25, 644, 550, 65, Ink);
                Center(648, notice.Length > 0 ? notice : checkpointError, 21, Coral);
            }

            for (int i = 0; i < 4; i++)
            {
                int x = 21 + 142 * i;
                TintedPicture(uiArt.Tile, x, 1015, 132, 154, Panel, ScaleMode.StretchToFill);
                TintedPicture(uiArt.TileRim, x, 1015, 132, 154, Faint, ScaleMode.StretchToFill);
                if (GUI.Button(new Rect(x, 1015, 132, 154), GUIContent.none, GUIStyle.none))
                {
                    tier = shelf = armorFilter = 0;
                    notice = "";
                    selecting = false;
                    page = HomeTabs[i];
                }
                Picture(HomeIcon(i), x + 31, 1029, 70, 70);
                Text(x, 1094, 132, 54, HomeNames[i], 25, null, true);
            }
        }

        private void DrawPortrait(float top, float height, bool fitting)
        {
            if (Event.current.type != EventType.Repaint)
            {
                return;
            }

            double seconds = Time.unscaledTimeAsDouble;
#if SUBCOM_BATTLE_ART_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            seconds = ReviewPortraitTime ?? seconds;
#endif
            int frame = RunArtwork.BreathingFrame(seconds);
            float width = height * (1038f / 1516f);
            float left = (CanvasWidth - width) / 2;
            if (fitting && profile.Armor == 0)
            {
                // 미착용 전신 원화에는 호흡이 들어 있어 추가 이동을 적용하지 않습니다.
                Picture(art.Breathing[frame], left, top, width, height);
                return;
            }

            // 원화의 허리선에서 겹쳐 그립니다. 축소해도 상체가 들릴 때 틈이 없어야 합니다.
            const float upper = 831f / 1516f;
            // 각 단계를 정수 화면 픽셀에 맞춰 작은 창에서도 인접 자세가 합쳐지지 않습니다.
            float pixelsPerUnit = GUI.matrix.m11;
            float step = Mathf.Max(1, Mathf.RoundToInt(pixelsPerUnit)) / pixelsPerUnit;
            float lower = 1 - upper + 4 * step / height;
            float lift = RunArtwork.BreathingLift(frame) * step;
            float shoulder = top - lift;
            int armor = profile.Armor;
            // 훈련복은 T1, 경장갑과 탄띠 조끼는 T2, 중장갑과 보급 장갑은 T3입니다.
            int jacket = armor == 0 ? -1 : armor / 2;
            if (jacket == 2)
            {
                Picture(art.JacketBack, left + width * 237 / 1009, shoulder + height * 191 / 1474,
                    width * 243 / 1009, height * 389 / 1474);
            }

            GUI.DrawTextureWithTexCoords(new Rect(left, top + height * (1 - lower), width, height * lower),
                art.Engineer, new Rect(0, 0, 1, lower));
            GUI.DrawTextureWithTexCoords(new Rect(left, shoulder, width, height * upper),
                art.Engineer, new Rect(0, 1 - upper, 1, upper));
            if (jacket >= 0)
            {
                // 상의는 장비창의 원본 좌표를 기준으로 상체와 함께 움직입니다.
                Picture(art.Jackets[jacket], left + width * 270 / 1009, shoulder + height * 325 / 1474,
                    width * 469 / 1009, height * 263 / 1474);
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
            TintedPicture(armor ?? battleArt.Shield, 316, 725, 68, 68, armor == null ? Faint : Color.white);
            const int left = 385;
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
            // 원본 Locker의 석문과 폭포를 살리고 바닥에 발과 그림자를 맞춥니다.
            Picture(art.EquipmentPort, 0, 0, 600, 876, ScaleMode.StretchToFill);
            Box(0, 0, 600, 792, new Color32(238, 246, 255, 44), 0);
            TintedArt(battleArt.Compass, 28, 174, 544, new Color32(255, 255, 255, 171));
            Picture(battleArt.Shadow, 162, 744, 276, 26);
            DrawPortrait(57, 746, true);
            BackHeader("내 장비", Page.Home);
            TintedPicture(uiArt.Veil, 0, 751, 600, 64, Ink, ScaleMode.StretchToFill);
            Box(0, 815, 600, 385, Ink, 0);
            Divider(54, 790, 492);

            int weapon = profile.Starter;
            if (EquipmentRow(814, equipmentArt.WeaponIcon(weapon), $"기본 무기   ·   T{weapon / 12 + 1}",
                Gear.Names[weapon], Gold, "컬렉션에서 변경"))
            {
                tier = weapon / 12;
                shelf = weapon % 12 / 6;
                page = Page.Collection;
            }

            int armor = profile.Armor;
            if (EquipmentRow(969, equipmentArt.ArmorIcon(armor), "방어구   ·   " + ArmorNames[armor],
                ArmorStats[armor], Aqua, "보유 방어구 변경"))
            {
                armorFilter = 1;
                page = Page.Armor;
            }
            Center(1122, "장비 변경은 다음 출발부터 적용됩니다", 23, Faint);
        }

        private bool EquipmentRow(int y, Texture2D icon, string label, string value, Color accent, string action)
        {
            ArtPanel(18, y, 564, 138);
            ArtSlot(34, y + 21, 96, 96);
            if (icon != null)
            {
                Picture(icon, 38, y + 25, 88, 88);
            }
            else
            {
                TintedArt(battleArt.Shield, 52, y + 39, 60, Faint);
            }
            Text(134, y + 16, 248, 46, label, 23, Faint);
            Text(134, y + 61, 248, 54, value, 28, accent, true);
            return Button(390, y + 27, 176, 84, action, null, true, 21);
        }

        private void DrawCollection()
        {
            TintedPicture(art.EquipmentPort, 0, 0, 600, 1200, new Color(1, 1, 1, .26f), ScaleMode.ScaleAndCrop);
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
            Center(1098, notice.Length > 0 ? notice : $"T1 활과 샷건은 장착 후 {Profile.UnlockWins}승하면 영구 해금됩니다", 22, Gold);
        }

        private bool DrawWeaponCard(int code, int y)
        {
            bool available = profile.Available(code);
            bool current = code == (selecting ? starter : profile.Starter);
            int needed = Profile.Required(code);
            WeaponDefinition item = new Gear { Code = code }.Build(1, 1, 1);
            ArtPanel(18, y, 564, 120, current ? BattlePanel : Panel);
            string status = $"사용 {profile.Uses[code]} / {needed}";
            if (available)
            {
                status = code == Profile.Pistol ? "항상 사용 가능" : $"장착 가능 ×{profile.Charges(code)}   ·   사용 {profile.Uses[code]}";
            }
            Texture2D icon = equipmentArt?.WeaponIcon(code);
            string stats = $"거리 {item.Range}  피해 {item.BaseDamage:0.#}";
            if (item.Kind == WeaponKind.Bow || item.Kind == WeaponKind.Shotgun)
            {
                stats += item.Kind == WeaponKind.Bow ? "  ·  직선 4개 관통" : "  ·  2×2 방어";
            }
            float progress = available ? 1 : (float)profile.Uses[code] / needed;
            if (code == (int)WeaponKind.Bow || code == (int)WeaponKind.Shotgun)
            {
                if (profile.Permanent(code))
                {
                    status = "영구 해금   ·   횟수 차감 없음";
                }
                else
                {
                    int victories = profile.Victories(code);
                    string uses = available ? $"장착 ×{profile.Charges(code)}" : $"사용 {profile.Uses[code]}/{needed}";
                    status = $"{uses}   ·   영구 해금 {victories}/{Profile.UnlockWins}승";
                    progress = (float)victories / Profile.UnlockWins;
                }
            }
            if (icon != null)
            {
                ArtSlot(28, y + 10, 100, 100, current);
                Picture(icon, 33, y + 15, 90, 90);
                if (!available)
                {
                    TintedPicture(uiArt.Lock, 94, y + 76, 30, 30, BattleWhite);
                }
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
            else if (GemButton(423, y + 20, 143, 80, Profile.GemPrices[tier], !selecting))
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

        private bool GemButton(int x, int y, int w, int h, int cost, bool enabled = true)
        {
            bool pressed = Button(x, y, w, h, enabled ? "" : "잠김", Gold, enabled, 22);
            if (enabled)
            {
                TintedPicture(uiArt.Gem, x + 14, y + (h - 32) * .5f, 32, 32, Ink);
                Text(x + 48, y, w - 62, h, cost.ToString("N0"), 23, Ink, true);
            }
            return pressed;
        }

        private void DrawArmor()
        {
            BackHeader("방어구 상점", Page.Home, true);
            DrawMerchant(105, 198);
            for (int i = 0; i < 3; i++)
            {
                if (Button(17 + i * 190, 305, 184, 68, Filters[i], armorFilter == i ? Aqua : null))
                {
                    armorFilter = i;
                    notice = "";
                }
            }

            int y = 386;
            for (int i = 1; i <= 5; i++)
            {
                bool owned = profile.Owned[i];
                if ((armorFilter == 1 && !owned) || (armorFilter == 2 && owned))
                {
                    continue;
                }

                bool current = profile.Armor == i;
                ArtPanel(18, y, 564, 114, current ? BattlePanel : Panel);
                Texture2D icon = equipmentArt?.ArmorIcon(i) ?? art.Armor[i - 1];
                ArtSlot(32, y + 12, 90, 90, current);
                Picture(icon, 37, y + 17, 80, 80);
                Text(126, y + 7, 265, 52, ArmorNames[i], 26, Gold, true);
                Text(126, y + 57, 265, 45, ArmorStats[i], 20);
                bool choose = owned
                    ? Button(398, y + 19, 165, 76, current ? "장착 중" : "장착", Aqua, !current, 22)
                    : GemButton(398, y + 19, 165, 76, Profile.ArmorPrices[i]);
                if (choose)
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
                y += 123;
            }
            if (y == 386)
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
            Picture(art.Sanctuary, 0, 106, 600, 290, ScaleMode.ScaleAndCrop);
            TintedPicture(uiArt.Veil, 0, 110, 600, 286, Ink, ScaleMode.StretchToFill);
            TintedPicture(battleArt.Compass, 199, 111, 202, 202, new Color(1, .85f, .6f, .6f));
            Medallion(300, 170, 96, Ink, Gold);
            Icon(0, 263, 132, 74);
            Slice(uiArt.Navy, 101, 225, 398, 56);
            Text(116, 225, 368, 56, $"보유 골드   {profile.Gold:N0} G", 34, Gold, true);
            Center(296, "최대 레벨을 제외한 한 항목이 무작위로 오릅니다", 22, Faint);
            for (int i = 0; i < 4; i++)
            {
                int y = 382 + i * 135;
                int level = profile.Levels[i];
                int bonus = level * PassiveSteps[i];
                string unit = i == 0 || i == 3 ? "%" : "";
                ArtPanel(30, y, 540, 122);
                Texture2D icon = equipmentArt?.PassiveIcon(i);
                Picture(icon, 49, y + 7, 72, 72);
                int left = icon != null ? 121 : 45;
                Text(left, y + 10, 235 - left, 58, Stats[i], 29, null, true);
                Text(235, y + 10, 320, 58, $"Lv. {level}     +{bonus}{unit}", 26, Aqua);
                for (int step = 0; step < 10; step++)
                {
                    Picture(step < level ? uiArt.Magic : uiArt.MeterTrack, 62 + step * 48, y + 85,
                        42, 13, ScaleMode.StretchToFill);
                }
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
