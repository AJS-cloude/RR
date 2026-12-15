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

        private void DrawShop()
        {
            Picture(art?.Shop, 0, 100, 600, 232, ScaleMode.ScaleAndCrop);
            Picture(art?.Merchant, 0, 80, 600, 877);
            RunHeader($"{run.Stage}단계   ·   상점");
            Box(0, 311, 600, 889, Ink, 0);
            Center(315, $"장착 {run.Equipped}/6     가방 {run.Weapons.Count - run.Equipped}/3     포션 {run.Potions.Count}/3", 23, Faint);
            for (int i = 0; i < 4; i++)
            {
                DrawOffer(i, 17 + i % 2 * 288, 386 + i / 2 * 268);
            }
            string info = $"무료 획득   방문당 1회  ·  이번 회차 {run.FreePurchases}/3회";
            if (run.Weapons.Count >= 9)
            {
                info = "장착 칸과 가방이 가득 찼습니다. 정비에서 판매하세요.";
            }
            Center(927, notice.Length > 0 ? notice : info, 22, Gold);
            Center(987, "광고는 모의 시청이며 무료 장비는 팔 수 없습니다", 21, Faint);
            if (Button(19, 1071, 273, 94, "정비 및 판매"))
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

        private void DrawOffer(int index, int x, int y)
        {
            Market shop = run.Market;
            Market.Offer item = shop.Stock[index];
            Box(x, y, 276, 254, Panel);
            Texture2D icon = item.Weapon == null ? null : equipmentArt?.WeaponIcon(item.Weapon.Code);
            int inset = icon != null ? 101 : 0;
            Picture(icon, x + 6, y + 8, 96, 96);
            Text(x + inset, y + 12, 276 - inset, 48, ItemName(item), 23, Gold, true);
            Text(x + inset, y + 62, 276 - inset, 40, ItemInfo(item), 22, Faint);
            if (item.Sold)
            {
                Text(x, y + 116, 276, 104, "품절", 34, Faint);
                return;
            }

            bool packed = item.Weapon != null && run.Weapons.Count >= 9;
            bool full = item.Potion >= 0 && run.Potions.Count == 3;
            string action = packed ? "장비 가득 참" : $"구매   {item.Price} G";
            if (full)
            {
                action = "포션 가득 참";
            }
            if (Button(x + 10, y + 112, 256, 61, action, Gold, !packed && !full, 23))
            {
                if (shop.Buy(index))
                {
                    notice = ItemName(item) + " 구매 완료";
                }
                else
                {
                    notice = "골드가 부족합니다";
                }
                return;
            }
            if (Button(x + 9, y + 181, 126, 63, "광고 갱신", null, shop.CanRefresh(index), 20))
            {
                offerIndex = index;
                refreshing = true;
                page = Page.Ad;
            }
            if (Button(x + 141, y + 181, 126, 63, "광고 무료", null, shop.CanClaimFree(index), 20))
            {
                offerIndex = index;
                refreshing = false;
                page = Page.Ad;
            }
        }

        private void DrawInventory(bool upgrade)
        {
            RunHeader(upgrade ? "무기 업그레이드" : "장비 정비", false);
            Center(119, "장착   ·   전투에 사용", 26, Aqua);
            Center(508, "가방   ·   보관", 26, Faint);
            for (int slot = 0; slot < 9; slot++)
            {
                bool bag = slot >= 6;
                int index = bag ? run.Equipped + slot - 6 : slot;
                int x = 17 + slot % 3 * 190;
                int y = bag ? 575 : 192 + slot / 3 * 151;
                bool full = bag ? index < run.Weapons.Count : index < run.Equipped;
                Gear gear = full ? run.Weapons[index] : null;
                bool active = upgrade ? full && gear.Grade < 4 : full || selectedGear >= 0;
                bool chosen = full && selectedGear == index;
                if (chosen)
                {
                    Box(x - 4, y - 4, 191, 145, Aqua);
                }
                if (Button(x, y, 183, 137, "", null, active))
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
                    Text(x, y + 6, 183, 43, gear.Name, gear.Name.Length >= 7 ? 17 : 21, null, true);
                    Texture2D icon = equipmentArt?.WeaponIcon(gear.Code);
                    int inset = icon != null ? 78 : 0;
                    Picture(icon, x + 4, y + 45, 78, 78);
                    Text(x + inset, y + 46, 183 - inset, 38, $"{ElementName(gear.Element)}  ·  {Grades[gear.Grade]}", 20, ElementColors[(int)gear.Element]);
                    string info = gear.Free ? "무료 획득" : $"T{gear.Tier + 1}";
                    if (upgrade)
                    {
                        info = gear.Grade == 4 ? "최고 등급" : "→ " + Grades[gear.Grade + 1];
                    }
                    Text(x + inset, y + 85, 183 - inset, 36, info, 20, Gold);
                }
                else
                {
                    Text(x, y, 183, 130, "빈 칸", 23, Faint);
                }
            }

            if (upgrade)
            {
                Center(785, "강화할 무기를 선택하면 등급이 한 단계 오릅니다", 22, Gold);
                Center(851, "선택 즉시 지도로 돌아갑니다", 22, Faint);
            }
            else
            {
                Center(730, $"포션 {run.Potions.Count}/3   ·   유물 {System.Array.FindAll(run.Relics, v => v > 0).Length}개", 22, Faint);
                Center(801, notice.Length > 0 ? notice : "무기를 선택한 뒤 옮길 칸을 누르세요", 23, Aqua);
                if (selectedGear >= 0)
                {
                    Gear gear = run.Weapons[selectedGear];
                    bool sellable = !gear.Free && (selectedGear >= run.Equipped || run.Equipped > 1);
                    string caption = gear.Free ? "무료 장비는 판매할 수 없습니다" : "장착 무기가 1개 필요합니다";
                    if (sellable)
                    {
                        caption = $"{gear.Name} 판매   +{gear.Sale} G";
                    }
                    if (Button(40, 889, 520, 84, caption, Gold, sellable, 23) && run.Manage(selectedGear, -1, true))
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
            bool rest = page == Page.Rest;
            RunHeader(rest ? "휴식" : "보너스");
            Picture(rest ? art?.Nodes[3] : art?.Treasure, 168, 189, 264, 264);
            Picture(art?.Divider, 80, 437, 440, 31);
            if (!rest)
            {
                Center(484, $"보너스  +{run.PreviewGold()} G", 39, Gold);
                Center(622, "전투 없이 골드를 얻습니다", 26, Faint);
                if (Button(38, 907, 524, 98, "받기", Gold) && run.ClaimBonus())
                {
                    CompleteNode();
                }
                return;
            }

            Center(471, $"체력  {run.Hp:0.#} / {run.MaxHp:0.#}", 32);
            Bar(72, 570, 456, run.Hp / run.MaxHp, Coral, 18);
            Center(622, "회복과 강화 중 하나를 무료로 선택하세요", 23, Faint);
            if (Button(35, 747, 530, 96, "최대 체력의 30% 회복", Aqua, run.Hp < run.MaxHp) && run.Rest(-1))
            {
                CompleteNode();
                return;
            }
            if (Button(35, 876, 530, 96, "무기 업그레이드", Gold, run.Weapons.Exists(g => g.Grade < 4)))
            {
                page = Page.Upgrade;
            }
            if (!run.CanRest && Button(35, 1012, 530, 90, "모두 최대 상태   ·   다음"))
            {
                CompleteNode();
            }
        }

        private void DrawPrize()
        {
            Picture(battleArt.Chest, 240, 22, 120, 120);
            Center(145, "특수 몬스터 격파", 38, Gold);
            Center(204, $"+{lastReward} G   ·   보상 하나를 고르세요", 26);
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
                Texture2D reward = item.Relic >= 0 ? battleArt.Shield : battleArt.Potions[item.Potion];
                Picture(reward, 65, y + 30, 104, 104);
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
