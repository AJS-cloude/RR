using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private static string ItemName(Market.Offer offer)
        {
            if (offer.Weapon != null)
            {
                return $"T{offer.Weapon.Tier + 1}  {offer.Weapon.Name}";
            }
            if (offer.Relic >= 0)
            {
                return RunProgress.RelicNames[offer.Relic];
            }
            return RunProgress.PotionNames[offer.Potion] + " 포션";
        }

        private static string ItemInfo(Market.Offer offer)
        {
            string kind = offer.Relic >= 0 ? "유물" : "포션";
            if (offer.Weapon != null)
            {
                kind = ElementName(offer.Weapon.Element) + " 속성";
            }
            return $"{Grades[offer.Grade]}   ·   {kind}";
        }

        private Texture2D OfferIcon(Market.Offer item)
        {
            if (item.Weapon != null)
            {
                return equipmentArt.WeaponIcon(item.Weapon.Code);
            }
            return item.Relic >= 0 ? art.RelicIcons[item.Relic] : battleArt.Potions[item.Potion];
        }

        private void DrawMerchant(float y, float height)
        {
            int frame = RunArtwork.ShopFrame(Time.unscaledTimeAsDouble);
            // 검수 씬의 540 × 297 창을 기준으로 좁은 방어구 상점에서도 얼굴과 진열대가 보이게 합니다.
            float scale = height / 297f;
            GUI.BeginGroup(new Rect(0, y, CanvasWidth, height));
            Picture(art.ShopFrames[frame], 0, -42 * scale, CanvasWidth, 877);
            Picture(art.MerchantFrames[frame], 375 - 241.5f * scale, 3 * scale, 483 * scale, 706 * scale);
            Picture(art.Counter, 0, height - 196, CanvasWidth, 324);
            TintedPicture(uiArt.Veil, 0, 215 * scale, CanvasWidth, 90 * scale, Ink, ScaleMode.StretchToFill);
            GUI.EndGroup();
        }

        private void DrawShop()
        {
            RunHeader($"{run.Stage}단계   ·   여우 상점");
            DrawMerchant(103, 330);
            ArtPanel(20, 154, 192, 104, new Color32(16, 36, 61, 235));
            Text(27, 161, 178, 44, "이번 항해에 쓸", 19, null, true);
            Text(27, 201, 178, 44, "물건을 골라 봐요!", 19, null, true);
            Center(432, $"장착 {run.Equipped}/6     가방 {run.Weapons.Count - run.Equipped}/3     포션 {run.Potions.Count}/3", 22, Faint);
            for (int i = 0; i < 4; i++)
            {
                DrawOffer(i, 17 + i % 2 * 288, 490 + i / 2 * 234);
            }
            string info = run.FirstVoyage ? "첫 항해에서는 골드로만 구매할 수 있습니다" : "무료 장비는 판매할 수 없습니다";
            if (run.Weapons.Count >= 9)
            {
                info = "장착 칸과 가방이 가득 찼습니다. 정비에서 판매하세요.";
            }
            Center(955, notice.Length > 0 ? notice : info, 22, Gold);
            if (run.FirstVoyage)
            {
                Center(1001, "첫 승리로 받은 무기는 판매할 수 없습니다", 21, Faint);
            }
            else if (Button(28, 1007, 544, 54, "모의 광고   ·   상품 갱신 또는 무료 획득", null, true, 21))
            {
                page = Page.AdOptions;
            }
            if (ShopAction(19, 1071, 273, 94, art.Bag, "정비 및 판매", true))
            {
                selectedGear = -1;
                notice = "";
                page = Page.Manage;
            }
            if (Button(306, 1071, 275, 94, "다음", Gold))
            {
                CompleteNode();
            }
        }

        private bool ShopAction(int x, int y, int width, int height, Texture2D icon, string label, bool active)
        {
            bool clicked = Button(x, y, width, height, "", null, active);
            int size = height / 2;
            Color tint = active ? Color.white : Faint;
            TintedPicture(icon, x + 9, y + height / 4, size, size, tint);
            Text(x + size + 10, y, width - size - 14, height, label, height > 60 ? 25 : 18, tint, true);
            return clicked;
        }

        private void DrawOffer(int index, int x, int y)
        {
            Market shop = run.Market;
            Market.Offer item = shop.Stock[index];
            ArtPanel(x, y, 276, 224);
            Picture(OfferIcon(item), x + 9, y + 8, 84, 84);
            Text(x + 94, y + 6, 176, 44, ItemName(item), 22, null, true);
            Text(x + 94, y + 49, 176, 42, ItemInfo(item), 20, Aqua);
            if (item.Sold)
            {
                Picture(art.Icons[7], x + 65, y + 132, 43, 43);
                Text(x + 110, y + 115, 106, 78, "품절", 29, Faint, true);
                return;
            }

            bool packed = item.Weapon != null && run.Weapons.Count >= 9;
            bool full = item.Potion >= 0 && run.Potions.Count == 3;
            string action = packed ? "장비 가득 참" : $"구매   {item.Price} G";
            if (full)
            {
                action = "포션 가득 참";
            }
            if (item.Weapon != null)
            {
                WeaponDefinition weapon = item.Weapon.Build(1, 1, 1);
                Text(x + 8, y + 88, 260, 36, $"거리 {weapon.Range}   ·   기본 피해 {weapon.BaseDamage:0.#}", 18, Faint);
            }
            if (Button(x + 10, y + 131, 256, 80, action, Gold, !packed && !full, 23))
            {
                if (shop.Buy(index))
                {
                    notice = ItemName(item) + " 구매 완료";
                }
                else
                {
                    notice = "골드가 부족합니다";
                }
            }
        }

        private void DrawAdOptions()
        {
            BackHeader("모의 광고", Page.Shop);
            Center(119, $"무료 획득   ·   방문당 1회   ·   이번 회차 {run.FreePurchases}/3회", 23, Gold);
            Center(176, "일반~레어만 무료로 받고 상품별로 한 번 갱신합니다", 21, Faint);
            Market shop = run.Market;
            for (int index = 0; index < shop.Stock.Length; index++)
            {
                Market.Offer item = shop.Stock[index];
                int y = 260 + 192 * index;
                ArtPanel(22, y, 556, 170);
                Picture(OfferIcon(item), 38, y + 16, 63, 63);
                Text(107, y + 15, 245, 58, ItemName(item), 23, null, true);
                Text(356, y + 15, 200, 58, item.Sold ? "품절" : ItemInfo(item), 19, Faint);
                bool refresh = Button(39, y + 83, 254, 71, "상품 갱신", null, shop.CanRefresh(index), 22);
                if (refresh || Button(307, y + 83, 254, 71, "무료 획득", Aqua, shop.CanClaimFree(index), 22))
                {
                    offerIndex = index;
                    refreshing = refresh;
                    page = Page.Ad;
                    return;
                }
            }
            if (Button(35, 1054, 530, 92, "상점으로"))
            {
                page = Page.Shop;
            }
        }

        private void DrawInventory(bool upgrade)
        {
            GUI.BeginGroup(new Rect(0, 0, CanvasWidth, CanvasHeight));
            TintedPicture(battleArt.Compass, 249, -130, 500, 500, new Color32(102, 141, 176, 52));
            GUI.EndGroup();
            RunHeader(upgrade ? "무기 업그레이드" : "장비 정비", false);
            DrawInventoryHeading(115, art.Nodes[0], "장착 무기", run.Equipped, 6);
            DrawInventoryHeading(490, art.Bag, "가방", run.Weapons.Count - run.Equipped, 3);
            for (int slot = 0; slot < 9; slot++)
            {
                bool bag = slot >= 6;
                int index = bag ? run.Equipped + slot - 6 : slot;
                int x = 17 + slot % 3 * 190;
                int y = bag ? 549 : 174 + slot / 3 * 158;
                bool full = bag ? index < run.Weapons.Count : index < run.Equipped;
                Gear gear = full ? run.Weapons[index] : null;
                bool active = upgrade ? full && gear.Grade < 4 : full || selectedGear >= 0;
                bool chosen = full && selectedGear == index;
                ArtSlot(x, y, 183, 149, chosen);
                if (active && GUI.Button(new Rect(x, y, 183, 149), GUIContent.none, GUIStyle.none))
                {
                    if (upgrade && run.Rest(index))
                    {
                        CompleteNode();
                    }
                    else if (!upgrade)
                    {
                        SelectSlot(index, full, bag);
                    }
                    return;
                }
                if (full)
                {
                    DrawGearSlot(gear, x, y, upgrade);
                }
                else
                {
                    TintedPicture(battleArt.EmptySlot, x + 76, y + 41, 31, 31, Faint);
                    Text(x, y + 76, 183, 39, "빈 칸", 20, Faint);
                }
            }

            if (upgrade)
            {
                Center(785, "강화할 무기를 선택하면 등급이 한 단계 오릅니다", 22, Gold);
                Center(851, "선택 즉시 지도로 돌아갑니다", 22, Faint);
            }
            else
            {
                DrawOwnedItems();
                Center(845, notice.Length > 0 ? notice : "무기를 선택한 뒤 옮길 칸을 누르세요", 23, Aqua);
                if (selectedGear >= 0)
                {
                    Gear gear = run.Weapons[selectedGear];
                    bool sellable = !gear.Free && (selectedGear >= run.Equipped || run.Equipped > 1);
                    string caption = gear.Free ? "무료 장비는 판매할 수 없습니다" : "장착 무기가 1개 필요합니다";
                    if (sellable)
                    {
                        caption = $"{gear.Name} 판매   +{gear.Sale} G";
                    }
                    if (ShopAction(40, 913, 520, 84, art.Sell, caption, sellable) && run.Manage(selectedGear, -1, true))
                    {
                        notice = $"{gear.Name} 판매 완료";
                        selectedGear = -1;
                    }
                }
            }

            if (Button(30, 1057, 540, 90, upgrade ? "휴식으로" : "확인"))
            {
                selectedGear = -1;
                page = upgrade ? Page.Rest : Page.Shop;
                notice = "";
            }
        }

        private void DrawInventoryHeading(int y, Texture2D icon, string title, int count, int capacity)
        {
            Picture(icon, 26, y, 48, 48);
            Text(82, y, 112, 48, title, 23, null, true);
            Text(481, y, 94, 48, $"{count} / {capacity}", 21, Aqua, true);
        }

        private void DrawGearSlot(Gear gear, int x, int y, bool upgrade)
        {
            Picture(equipmentArt.WeaponIcon(gear.Code), x + 48, y + 12, 70, 70);
            Rune(gear.Element, x + 125, y + 19, 34);
            Text(x + 16, y + 78, 151, 25, gear.Name, 19, null, true);
            string info = $"T{gear.Tier + 1}   {Grades[gear.Grade]}";
            if (upgrade)
            {
                info = gear.Grade == 4 ? "최고 등급" : $"{Grades[gear.Grade]} → {Grades[gear.Grade + 1]}";
            }
            else if (gear.Free)
            {
                info += "   무료";
            }
            Text(x + 16, y + 103, 151, 23, info, 17, upgrade ? Gold : Aqua, true);
        }

        private void DrawOwnedItems()
        {
            Text(18, 713, 124, 58, $"포션 {run.Potions.Count}/3", 20, Faint, true);
            for (int i = 0; i < run.Potions.Count; i++)
            {
                int type = RunProgress.PotionType(run.Potions[i]);
                Picture(battleArt.Potions[type], 149 + 62 * i, 713, 54, 54);
            }
            int count = 0;
            for (int i = 0; i < run.Relics.Length; i++)
            {
                if (run.Relics[i] > 0)
                {
                    Picture(art.RelicIcons[i], 149 + 36 * count, 793, 32, 32);
                    count++;
                }
            }
            Text(18, 780, 124, 58, $"유물 {count}개", 20, Faint, true);
            if (count == 0)
            {
                Text(149, 780, 430, 58, "보유 중인 유물이 없습니다", 19, Faint);
            }
        }

        private void SelectSlot(int index, bool full, bool bag)
        {
            notice = "";
            if (selectedGear < 0 || selectedGear == index && full)
            {
                selectedGear = selectedGear == index ? -1 : index;
                return;
            }
            if (full || bag == (selectedGear < run.Equipped))
            {
                if (!run.Manage(selectedGear, full ? index : -1, false))
                {
                    notice = "가방 여유와 장착 무기 수를 확인하세요";
                }
            }
            selectedGear = -1;
        }

        private void DrawStop()
        {
            if (page == Page.Bonus)
            {
                DrawBonus();
                return;
            }

            RunHeader("모닥불 쉼터");
            DrawCampfire();
            Center(489, "잠시 쉬어 갈까요?", 32);
            Center(553, "회복과 강화 중 하나를 무료로 선택하세요", 22, Faint);
            float healed = Mathf.Min(run.MaxHp, run.Hp + .3f * run.MaxHp);
            string health = $"체력  {run.Hp:0.#} → {healed:0.#} / {run.MaxHp:0.#}";
            if (RestOption(643, art.Heart, "최대 체력의 30% 회복", health, run.Hp < run.MaxHp) && run.Rest(-1))
            {
                CompleteNode();
                return;
            }
            Bar(220, 777, 300, run.Hp / run.MaxHp, Coral, 12, uiArt.Health);
            bool canUpgrade = run.Weapons.Exists(g => g.Grade < 4);
            if (RestOption(836, art.Nodes[0], "무기 업그레이드", "무기 하나의 등급을 한 단계 높입니다.", canUpgrade))
            {
                page = Page.Upgrade;
            }
            if (run.CanRest)
            {
                Divider(105, 1091, 390);
            }
            else if (Button(35, 1050, 530, 90, "모두 최대 상태   ·   다음"))
            {
                CompleteNode();
            }
        }

        private void DrawCampfire()
        {
            GUI.BeginGroup(new Rect(0, 103, CanvasWidth, 510));
            TintedPicture(art.Map, 0, 0, CanvasWidth, 1067, new Color32(176, 182, 202, 255));
            TintedPicture(uiArt.Veil, 0, 245, CanvasWidth, 265, Ink, ScaleMode.StretchToFill);
            for (int i = 0; i < 14; i++)
            {
                int size = 410 - i * 20;
                TintedPicture(uiArt.Disc, 300 - size / 2, 223 - size / 2, size, size, new Color32(255, 130, 40, 9));
            }
            TintedPicture(battleArt.Compass, 123, 44, 354, 354, new Color32(255, 208, 133, 66));
            for (int i = 0; i < 11; i++)
            {
                int x = 133 + i * 79 % 323;
                int y = 40 + i * 139 % 245;
                if (Mathf.Abs(x - 300) > 83 || y < 103)
                {
                    int size = 6 + i % 4 * 3;
                    TintedPicture(uiArt.Spark, x, y, size, size, Gold);
                }
            }
            TintedPicture(battleArt.Shadow, 169, 322, 262, 31, new Color32(0, 0, 0, 176), ScaleMode.StretchToFill);
            Picture(art.Campfire[RunArtwork.CampfireFrame(Time.unscaledTimeAsDouble)], 185, 97, 230, 230);
            GUI.EndGroup();
        }

        private bool RestOption(int y, Texture2D icon, string title, string detail, bool active)
        {
            ArtPanel(25, y, 550, 165, active ? Panel : Ink);
            Medallion(108, y + 82, 110, Ink, active ? Gold : Slate);
            TintedPicture(icon, 69, y + 43, 78, 78, active ? Color.white : Faint);
            Text(177, y + 23, 385, 55, title, 25, active ? Gold : Faint, true);
            Text(177, y + 79, 385, 53, detail, 20, active ? Color.white : Faint);
            return active && GUI.Button(new Rect(25, y, 550, 165), GUIContent.none, GUIStyle.none);
        }

        private void DrawSanctuary(int height)
        {
            GUI.BeginGroup(new Rect(0, 0, CanvasWidth, height));
            TintedPicture(art.Sanctuary, 0, 0, CanvasWidth, 1067, new Color32(172, 181, 200, 255));
            TintedPicture(uiArt.Veil, 0, height * .52f, CanvasWidth, height * .48f, Ink, ScaleMode.StretchToFill);
            GUI.EndGroup();
        }

        private void DrawBonus()
        {
            DrawSanctuary(770);
            RunHeader("보너스");
            TintedPicture(battleArt.Compass, 68, 133, 464, 464, new Color32(255, 226, 170, 153));
            Medallion(300, 365, 324, new Color32(13, 32, 58, 205), Gold);
            Icon(4, 179, 244, 242);
            Center(604, "숨겨진 금화를 발견했습니다", 32);
            Divider(119, 699, 362);
            Center(743, "전투 없이 골드를 얻습니다", 23, Faint);
            ArtPanel(75, 827, 450, 117);
            Picture(battleArt.Coin, 117, 843, 85, 85);
            Text(219, 843, 268, 86, $"+{run.PreviewGold()} G", 32, Gold, true);
            if (Button(30, 1065, 540, 90, "골드 받기", Gold) && run.ClaimBonus())
            {
                CompleteNode();
            }
        }

        private void DrawPrize()
        {
            DrawSanctuary(530);
            Medallion(300, 92, 154, Ink, Gold);
            Picture(battleArt.Chest, 240, 32, 120, 120);
            ArtPanel(39, 183, 522, 134);
            Center(192, "특수 몬스터 격파", 34, Gold);
            Picture(battleArt.Coin, 81, 255, 42, 42);
            Text(124, 246, 412, 58, $"+{lastReward} G   ·   보상 하나를 고르세요", 23);
            for (int i = 0; i < 3; i++)
            {
                Market.Offer item = run.Market.Stock[i];
                int y = 342 + i * 196;
                if (Button(40, y, 520, 164, "", null, item.Relic >= 0 || run.Potions.Count < 3))
                {
                    if (run.Market.Buy(i))
                    {
                        CompleteNode();
                        page = Page.Victory;
                    }
                    return;
                }
                Medallion(117, y + 82, 127, Ink, Gold);
                Picture(OfferIcon(item), 73, y + 38, 88, 88);
                Text(175, y + 17, 369, 56, ItemName(item), 28, Gold, true);
                Text(175, y + 81, 369, 56, ItemInfo(item), 23, BattleWhite, true);
            }

            if (run.Potions.Count == 3 && System.Array.TrueForAll(run.Market.Stock, o => o.Relic < 0) &&
                Button(45, 1000, 510, 93, "포션 가득 참   ·   건너뛰기") && run.Market.SkipFullReward())
            {
                CompleteNode();
                page = Page.Victory;
            }
        }
    }
}
