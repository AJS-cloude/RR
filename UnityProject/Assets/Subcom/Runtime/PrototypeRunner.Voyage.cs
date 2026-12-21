using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private void DrawFirstChoice()
        {
            DrawSanctuary(460);
            Medallion(300, 111, 166, Ink, Gold);
            Picture(battleArt.Victory, 227, 38, 146, 146);
            Center(202, $"1층 승리   ·   +{run.FirstReward} G", 25, Gold);
            Center(260, "두 번째 무기를 고르세요", 36);
            Center(319, "색에 상관없이 직접 만든 모양으로 발동합니다", 22, Faint);
            if (FirstWeaponCard(WeaponKind.Bow, 394))
            {
                ChooseFirstWeapon(WeaponKind.Bow);
                return;
            }
            if (FirstWeaponCard(WeaponKind.Shotgun, 661))
            {
                ChooseFirstWeapon(WeaponKind.Shotgun);
                return;
            }
            Center(924, "화 속성 일반 T1   ·   무료 자동 장착   ·   판매 불가", 22, Gold);
            Center(976, notice.Length > 0 ? notice : "이용권을 쓰지 않으며 선택 즉시 저장됩니다",
                21, notice.Length > 0 ? Coral : Faint);
            if (Button(38, 1060, 524, 85, "메인으로   ·   나중에 선택"))
            {
                LeaveRun();
            }
        }

        private bool FirstWeaponCard(WeaponKind kind, int y)
        {
            int code = (int)kind;
            bool bow = kind == WeaponKind.Bow;
            bool recommended = run.RecommendedWeapon == kind;
            ArtPanel(22, y, 556, 234, recommended ? BattlePanel : Panel);
            ArtSlot(44, y + 20, 116, 116, recommended);
            Picture(equipmentArt.WeaponIcon(code), 50, y + 26, 104, 104);
            Rune(Element.Fire, 122, y + 96, 38);
            Text(171, y + 19, 202, 55, Gear.Names[code], 32, Gold, true);
            DrawRunePattern(459, y + 47, bow, 24);
            string effect = bow ? "직선 4개 이상이면 다음 화살이 관통합니다" : "2×2 네모를 만들면 다음 공격을 막습니다";
            Text(165, y + 81, 395, 50, effect, 22, BattleWhite, true);
            Text(39, y + 143, 254, 66, UnlockLabel(code), 21, Aqua, true);
            // 두 번째 카드 연타가 다음 화면 2층 노드의 터치 영역으로 이어지지 않게 합니다.
            return Button(302, y + 136, 251, 68, recommended ? "추천   ·   장착" : "장착", recommended ? Gold : Aqua);
        }

        private string UnlockLabel(int code)
        {
            return profile.Permanent(code) ? "출발 무기 영구 해금" : $"영구 해금   {profile.Victories(code)}/{Profile.UnlockWins}승";
        }

        private void DrawRunePattern(float x, float y, bool line, float size)
        {
            int columns = line ? 4 : 2;
            for (int i = 0; i < 4; i++)
            {
                float left = x + (i % columns - columns * .5f) * size;
                float top = y + (i / columns - 2f / columns) * size;
                TintedArt(uiArt.Diamond, left, top, size, BattleGold);
            }
        }

        private void DrawVoyageMeters()
        {
            Box(0, 304, 600, 266, BattleInk, 0);
            Element element = battleModel.Weapons[0].Element;
            for (int slot = 0; slot < battleModel.Weapons.Count; slot++)
            {
                int x = 20 + 100 * slot;
                ArtSlot(x, 313, 91, 78, true);
                Picture(equipmentArt.WeaponIcon(run.Weapons[slot].Code), x + 13, 318, 65, 65);
                if (motionTime - lastMatchTime < 1.1f && lastBuffAdded > 0 && element == lastBuffElement)
                {
                    Box(x, 358, 91, 32, Ink);
                    Text(x, 358, 91, 32, $"+{lastBuffAdded}%", 21, Aqua, true);
                }
            }
            Meter(328, battleArt.Health, "HP", $"{Mathf.CeilToInt(battleModel.Hp)} / {battleModel.MaxHp:0.#}",
                battleModel.Hp / battleModel.MaxHp, Coral, 306);
            DrawVoyageTip();
            int ammo = battleModel.Ammo.Count;
            int capacity = battleModel.Ammo.Capacity;
            ArtPanel(14, 466, 292, 100);
            TintedArt(battleArt.Ammo, 33, 483, 42, BattleGold);
            Text(79, 475, 211, 53, $"탄창   {ammo} / {capacity}", 28, ammo == 0 ? Coral : BattleGold, true);
            Bar(36, 534, 248, (float)ammo / capacity, Aqua, 13);
            ArtPanel(311, 466, 275, 100);
            Rune(element, 330, 487, 57);
            Text(387, 478, 180, 36, ElementName(element) + " 속성 피해", 20, Faint);
            Text(387, 509, 180, 47, $"+{battleModel.DamageBonus(element):0.#}%", 30, ElementColors[(int)element], true);
        }

        private void DrawVoyageTip()
        {
            if (run.IsComparisonBattle && battleModel.AcceptedMatches == 0 && !battleModel.IsFinished)
            {
                bool bow = run.ChosenWeapon == WeaponKind.Bow;
                DrawRunePattern(77, 426, bow, 24);
                string goal = bow ? "활   ·   직선 4개로 관통" : "샷건   ·   2×2로 방어";
                Text(137, 396, 445, 32, goal, 22, BattleGold, true);
                string detail = bow ? "다음 화살이 적을 관통합니다" : "다음 공격을 한 번 막습니다";
                Text(137, 428, 445, 32, detail, 19, BattleWhite);
                return;
            }
            if (motionTime - lastMatchTime < 1.1f)
            {
                string reload = lastAmmoAdded > 0 ? $"장전   +{lastAmmoAdded}발" : "탄창 가득 참";
                Center(399, reload, 28, BattleMint);
                return;
            }
            if (battleModel.Ammo.Count == 0)
            {
                Center(399, "탄창이 비었어요   ·   같은 룬 3개로 장전하세요", 23, BattleGold);
            }
            else if (battleModel.AcceptedMatches == 0)
            {
                Center(399, "어떤 색이든 같은 룬 3개를 이으면 장전돼요", 23, BattleWhite);
            }
            else if (battleModel.Weapons.Count == 1)
            {
                Center(399, "화 룬을 맞추면 무기 피해도 올라갑니다", 22, BattleDim);
            }
            else
            {
                Center(399, $"관통 {battleModel.PierceUses}회    ·    방어 {battleModel.GuardUses}회", 22, BattleDim);
            }
        }

        private void DrawReloadSpark()
        {
            float progress = (motionTime - lastMatchTime) / .34f;
            if (lastMatchIndex < 0 || lastAmmoAdded <= 0 || progress < 0 || progress >= 1)
            {
                return;
            }
            Vector2 from = GetTilePosition(lastMatchIndex) + new Vector2(TileSize * .5f, TileSize * .5f);
            Vector2 to = new Vector2(55, 503);
            for (int i = 2; i >= 0; i--)
            {
                Vector2 point = Vector2.Lerp(from, to, progress - i * .07f);
                float size = 42 - i * 11;
                TintedArt(uiArt.Spark, point.x - size / 2, point.y - size / 2, size, BattleGold);
            }
        }
    }
}
