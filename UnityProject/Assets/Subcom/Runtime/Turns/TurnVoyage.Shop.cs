using System;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private static readonly string[] VPotionText =
        {
            "최대 HP의 30% 회복", "무기마다 탄창의 50% 장전", "모든 해로운 효과 해제",
            "이번 턴 공격력 +30%", "최대 HP의 20% 방어도 획득"
        };

        private Texture2D VItemArt(Product item) => item.Kind switch
        {
            ProductKind.Weapon => vEquipment.WeaponIcon(item.Code),
            ProductKind.Potion => VI(VFlasks[item.Code]),
            ProductKind.Equipment => VOutfitArt(item.Gear),
            _ => vRun.RelicIcons[item.Code % vRun.RelicIcons.Length]
        };

        private string VName(Product item) => item.Kind switch
        {
            ProductKind.Weapon => $"{VElements[(int)item.Element]} {Gear.Names[item.Code]}",
            ProductKind.Potion => Voyage.PotionNames[item.Code] + " 포션",
            ProductKind.Equipment => VOutfitName(item.Gear),
            _ => Voyage.RelicNames[item.Code]
        };

        private string VDescription(Product item)
        {
            switch (item.Kind)
            {
                case ProductKind.Potion: return VPotionText[item.Code];
                case ProductKind.Equipment: return run.GearBase(item.Gear);
                case ProductKind.Relic: return Voyage.GradeNames[Voyage.RelicGrade(item.Code)] + "    " + Voyage.RelicEffects[item.Code];
                default:
                    var w = new TurnWeapon(item.Code, item.Element);
                    string ammo = w.Capacity == 0 ? "근접" : $"탄창 {w.Capacity}발";
                    return $"T{w.Tier}   ·   {ammo}   ·   " + (w.Tier == 1 ? "기본 공격" : $"{w.ShapeName}   {w.Required}점 발동");
            }
        }

        private void VMarket()
        {
            VHeader("여우 상점");
            GUI.BeginGroup(VR(0, 99, 600, 203));
            int frame = RunArtwork.ShopFrame(vClock);
            VPic(vRun.ShopFrames[frame], 0, -21, 600, 877);
            VPic(vRun.MerchantFrames[frame], 223, 0, 308, 450);
            VPic(vRun.Counter, 0, 142, 600, 324);
            GUI.EndGroup();
            VP(16, 135, 218, 114, VInk, VGold);
            VPic(VI("Gold"), 34, 151, 44, 42);
            VT(82, 148, 135, 46, $"{run.Gold:N0}", 26, VGold);
            VT(28, 196, 195, 39, $"HP   {run.Hp}/{run.MaxHp}", 19, VWhite);
            VB(464, 222, 120, 62, "소모품", () => Go(Leaf.Supplies), false, true, VMint, 20);
            StoryTip? tip = VTip();
            if (tip.HasValue)
            {
                VTipPanel(tip.Value, 16, 252, 440, 56);
            }
            for (int i = 0; i < run.Stock.Count; i++)
            {
                int slot = i;
                var item = run.Stock[i];
                int x = 14 + (i % 2) * 291;
                int y = 312 + (i / 2) * 126;
                VP(x, y, 279, 116, VSlate, item.Locked ? VGold : VLine);
                if (item.Sold)
                {
                    VT(x + 8, y, 263, 116, "품절", 25, VMute);
                    continue;
                }
                VPic(VItemArt(item), x + 7, y + 16, 71, 76);
                VT(x + 81, y + 7, 132, 43, VName(item), 20, VWhite);
                int discount = run.Discount(item);
                string price = run.Price(item) + " G";
                VT(x + 74, y + 45, 145, 36, price + (discount > 0 ? $"  -{discount}%" : ""), 19,
                    run.Gold >= run.Price(item) ? VGold : VRed);
                string hint = item.Carried ? "이월 만료" : item.Locked ? "잠금" : i < 6 ? "보장" : "무작위";
                VT(x + 84, y + 79, 125, 31, hint, 16, item.Carried ? VRed : VMute);
                Rect buy = VShopBuyArea(x, y);
                VLink(buy.x, buy.y, buy.width, buy.height, "상품" + i, () => VBuy(slot));
                VB(x + 217, y + 6, 56, 50, "정보", () => { vProduct = slot; Go(Leaf.ShopDetail); },
                    false, true, VMint, 17);
                VB(x + 217, y + 60, 56, 50, item.Locked ? "해제" : "잠금", () =>
                {
                    if (run.LockStock(slot))
                    {
                        SaveGame();
                    }
                }, item.Locked, true, VGold, 17);
            }
            VT(16, 1050, 568, 34, "상품을 누르면 바로 구매합니다. 효과는 ‘정보’에서 확인하세요.", 18, VMute);
            VB(16, 959, 277, 88, $"갱신   {run.RefreshCost} G", () => Done(run.Refresh(), "잠금 상품을 제외하고 갱신했습니다"),
                false, run.CanRefresh && run.Gold >= run.RefreshCost);
            VB(307, 959, 277, 88, $"광고 갱신   {run.Ads[2]}/3", VBeginAd, false, run.CanAd);
            VFoot("상점 나가기", () =>
            {
                vCarried.Clear();
                Done(run.LeaveShop());
            });
        }

        // 정보·잠금 버튼이 있는 오른쪽 열은 틈까지 구매 영역에서 뺀다. 빗나간 터치로 구매하지 않는다.
        private static Rect VShopBuyArea(float x, float y) => new Rect(x, y, 205, 116);

        private void VDetail()
        {
            var item = run.Stock[vProduct];
            VHeader("상품 상세", () => Go(), run.Gold + " G");
            VP(24, 172, 552, 709, VSlate, VGold);
            VPic(VItemArt(item), 185, 199, 230, 211);
            VT(39, 436, 522, 66, VName(item), 32, VGold);
            VT(44, 509, 512, 68, VDescription(item), 24, VWhite);
            if (item.Kind == ProductKind.Equipment)
            {
                Outfit o = item.Gear;
                for (int j = 0; j < o.Options.Length; j++)
                {
                    VT(44, 587 + 48 * j, 512, 48, run.Option(o, j), 22, VMute);
                }
                VT(43, 746, 514, 52, run.GearUnique(o), 23, VMint);
            }
            else
            {
                string note = item.Kind switch
                {
                    ProductKind.Weapon => run.Known(item.Code, item.Element) ? "중복 획득 시 무기 조각을 받습니다." : "구매 확정 시 컬렉션에 등록됩니다.",
                    ProductKind.Potion => "한 칸에 한 개씩 보관합니다.",
                    _ => "이번 항해에 즉시 적용됩니다."
                };
                VT(35, 655, 530, 70, note, 22, VMute);
            }
            VT(43, 801, 514, 53, $"기본가 {item.BasePrice} G     할인 {run.Discount(item)}%", 20, VMint);
            VB(24, 973, 552, 82, "목록으로", () => Go());
            VFoot("구매   ·   " + run.Price(item) + " G", () => VBuy(vProduct), run.Gold >= run.Price(item));
        }

        private void VBuy(int slot)
        {
            if (run.Phase != VoyagePhase.Shop || slot < 0 || slot >= run.Stock.Count || run.Stock[slot].Sold)
            {
                return;
            }
            Product item = run.Stock[slot];
            int price = run.Price(item);
            if (run.Gold < price)
            {
                Tell($"골드가 부족합니다  ·  {price} G 필요");
                return;
            }
            string name = VName(item);
            bool bought = run.Buy(slot);
            Done(bought, run.Phase == VoyagePhase.Shop ? "구매 완료  ·  " + name : null);
            // 연타가 다음 화면의 착용·교체 버튼까지 누르지 않도록 잠시 입력을 받지 않는다.
            vTapLock = vClock + .35f;
        }

        private void VCarry()
        {
            VHeader("다음 상점 이월", null, $"선택 {vCarried.Count}/3");
            VT(21, 118, 558, 84, "다음 상점까지 가져갈 잠금 상품을 고르세요.\n한 번 이월한 상품은 다시 가져갈 수 없습니다.", 22, VMute);
            int n = 0;
            for (int i = 0; i < run.Stock.Count; i++)
            {
                Product item = run.Stock[i];
                if (!Voyage.CanCarry(item))
                {
                    continue;
                }
                int idx = i;
                int x = 18 + n % 2 * 287;
                int y = 245 + n++ / 2 * 152;
                bool chosen = vCarried.Contains(i);
                VP(x, y, 272, 135, VSlate, chosen ? VGold : VLine);
                VPic(VItemArt(item), x + 12, y + 21, 87, 91);
                VT(x + 103, y + 14, 157, 57, VName(item), 20);
                VT(x + 107, y + 76, 149, 46, (chosen ? "선택  " : "") + run.Price(item) + " G", 19, VGold);
                VLink(x, y, 272, 135, "이월" + i, () =>
                {
                    if (!vCarried.Remove(idx) && vCarried.Count < 3)
                    {
                        vCarried.Add(idx);
                    }
                });
            }
            VFoot($"{vCarried.Count}개 이월하고 출발", () => Done(run.ConfirmCarry(vCarried.ToArray())));
        }

#if !TURN_FLOW_REVIEW && !UNITY_EDITOR
        private bool vAdRequested;
#endif

        private void VBeginAd()
        {
            if (run.BeginAd() != 0)
            {
                SaveGame();
                Go(Leaf.Ad);
#if !TURN_FLOW_REVIEW && !UNITY_EDITOR
                int request = run.PendingAd;
                vAdRequested = VoyageServices.Provider?.CanShowReward == true;
                if (vAdRequested)
                {
                    try
                    {
                        VoyageServices.Provider.RequestReward(request, VCompleteAd);
                    }
                    catch (Exception)
                    {
                        VCompleteAd(request, false);
                    }
                }
#endif
            }
        }

        private void VCompleteAd(int id, bool rewarded)
        {
            if (!this || !run.FinishAd(id, rewarded))
            {
                return;
            }
            Go();
            SaveGame();
            if (!rewarded)
            {
                Tell("광고 미완료 · 횟수 유지");
            }
            else if (run.Phase == VoyagePhase.Reward)
            {
                Tell("새 보상 묶음이 추가되었습니다");
            }
        }

        private void VAd()
        {
#if TURN_FLOW_REVIEW || UNITY_EDITOR
            VHeader("광고 보상", null, "시험 모드");
            VPic(vRun.Treasure, 192, 204, 216, 216);
            VT(20, 486, 560, 74, run.Phase == VoyagePhase.Shop ? "상품 목록 갱신" : "새 보상 묶음 추가", 31, VGold);
            VT(24, 581, 552, 149, "광고 연동 전입니다. 완료와 취소를 시험합니다.\n완료하면 1회를 사용합니다.\n취소하거나 실패하면 횟수가 유지됩니다.", 22);
            int id = run.PendingAd;
            VB(24, 861, 552, 80, "실패 시험", () => Done(run.FinishAd(id, false), "실패 · 횟수 유지"));
            VB(24, 966, 552, 80, "취소", () => Done(run.FinishAd(id, false), "취소 · 횟수 유지"));
            VFoot("시청 완료 시험", () => Done(run.FinishAd(id, true)));
#else
            VHeader("광고 보상", null, "재추첨");
            VPic(vRun.Treasure, 194, 236, 212, 209);
            // 요청을 보내지 못했을 때는 대기 문구로 오해하게 하지 않는다.
            string text = vAdRequested ? "광고 완료를 기다리고 있습니다." : "현재 이용할 수 있는 광고가 없습니다.";
            VT(20, 517, 560, 90, text, 27, VGold);
            VT(22, 632, 556, 100, "광고를 완료하기 전에는 횟수를 차감하지 않습니다.", 21, VMute);
            VFoot("돌아가기", () => VCompleteAd(run.PendingAd, false));
#endif
        }
    }
}
