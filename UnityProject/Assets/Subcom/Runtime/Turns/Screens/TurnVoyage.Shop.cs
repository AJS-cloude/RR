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
            // 룬은 그림이 없다. VItemPic이 배지로 그린다.
            ProductKind.Rune => null,
            _ => vRun.RelicIcons[item.Code % vRun.RelicIcons.Length]
        };

        private string VName(Product item) => item.Kind switch
        {
            ProductKind.Weapon => Gear.Names[item.Code],
            ProductKind.Potion => Voyage.PotionNames[item.Code] + " 포션",
            ProductKind.Equipment => VOutfitName(item.Gear),
            ProductKind.Rune => VRuneName(item),
            _ => Voyage.RelicNames[item.Code]
        };

        private static string VRuneName(int code) =>
            RuneRules.TierNames[RuneRules.TierOf(code) - 1] + " " +
            RuneRules.ElementNames[(int)RuneRules.ElementOf(code)] + " 룬";

        // 고르기 전의 보스 룬은 두 원소를 함께 적는다.
        private static string VRuneName(Product item) => item.RuneOther == 0 ? VRuneName(item.Code) :
            VRuneName(item.Code) + " 또는 " + RuneRules.ElementNames[(int)RuneRules.ElementOf(item.RuneOther - 1)];

        private string VDescription(Product item)
        {
            switch (item.Kind)
            {
                case ProductKind.Potion: return VPotionText[item.Code];
                case ProductKind.Equipment: return VGearBase(item.Gear);
                case ProductKind.Rune: return "장비와 무기의 룬 칸에 끼우는 원소 룬";
                case ProductKind.Relic: return Voyage.GradeNames[Voyage.RelicGrade(item.Code)] + "    " + Voyage.RelicEffects[item.Code];
                default:
                    var w = new TurnWeapon(item.Code);
                    return $"T{w.Tier} · 룬 칸 {VProductSockets(item)} · {w.AttackInfo} · {w.AmmoInfo}\n{w.SkillInfo}";
            }
        }

        private void VMarket()
        {
            VHeader("여우 상점");
            GUI.BeginGroup(VR(0, 99, 600, 175));
            int frame = RunArtwork.ShopFrame(vClock);
            VPic(vRun.ShopFrames[frame], 0, -21, 600, 877);
            VPic(vRun.MerchantFrames[frame], 223, 0, 308, 450);
            VPic(vRun.Counter, 0, 142, 600, 324);
            GUI.EndGroup();
            VP(16, 106, 218, 108, VInk, VGold);
            VPic(VI("Gold"), 34, 119, 44, 42);
            VT(82, 116, 135, 46, $"{run.Gold:N0}", 26, VGold);
            VT(28, 166, 195, 39, $"HP   {run.Hp}/{run.MaxHp}", 19, VWhite);
            VB(464, 104, 120, 80, "가방", () => VOpenRunes(Leaf.Main, false), false, true, VMint, 20);
            VB(464, 190, 120, 80, "소모품", () => Go(Leaf.Supplies), false, true, VMint, 20);
            StoryTip? tip = VTip();
            if (tip.HasValue)
            {
                VTipPanel(tip.Value, 16, 219, 440, 56);
            }
            for (int i = 0; i < run.Stock.Count; i++)
            {
                int slot = i;
                var item = run.Stock[i];
                int x = 14 + (i % 2) * 291;
                int y = 280 + (i / 2) * 132;
                VP(x, y, 279, 124, VSlate, item.Locked ? VGold : VLine);
                if (item.Sold)
                {
                    VT(x + 8, y, 263, 124, "품절", 25, VMute);
                    continue;
                }
                VItemPic(item, x + 9, y + 10, 71, 76);
                VT(x + 6, y + 90, 78, 28, "정보", 21, VMint);
                VT(x + 87, y + 14, 111, 44, VName(item), 21, VWhite);
                int discount = run.Discount(item);
                string price = run.Price(item) + " G";
                VT(x + 87, y + 60, 111, 36, price + (discount > 0 ? $"  -{discount}%" : ""), 21,
                    run.Gold >= run.Price(item) ? VGold : VRed);
                if (item.Carried)
                {
                    VT(x + 87, y + 94, 111, 28, "이월 만료", 21, VRed);
                }
                Rect buy = VShopBuyArea(x, y);
                VLink(buy.x, buy.y, buy.width, buy.height, "상품" + i, () => VBuy(slot));
                VLink(x, y, 90, 124, "정보", () => VOpenInfo(item, slot));
                string keep = item.Locked ? "해제" : "잠금";
                VB(x + 203, y + 8, 68, 108, keep, null, item.Locked, true, VGold, 19);
                VLink(x + 195, y, 84, 124, keep, () =>
                {
                    if (run.LockStock(slot))
                    {
                        SaveGame();
                    }
                });
            }
            VT(16, 1040, 568, 34, "그림을 누르면 정보, 이름과 가격을 누르면 바로 구매합니다.", 18, VMute);
            VB(16, 946, 277, 88, $"갱신   {run.RefreshCost} G", () => Done(run.Refresh(), "잠금 상품을 제외하고 갱신했습니다"),
                false, run.CanRefresh && run.Gold >= run.RefreshCost);
            VB(307, 946, 277, 88, AdReady ? $"광고 갱신   {run.Ads[2]}/3" : "광고 없음", VBeginAd, false, run.CanAd && AdReady);
            VFoot("상점 나가기", () =>
            {
                vCarried.Clear();
                Done(run.LeaveShop());
            });
        }

        // 왼쪽 그림은 정보, 오른쪽 열은 잠금이다. 빗나간 터치로 구매하지 않게 가운데만 구매로 쓴다.
        private static Rect VShopBuyArea(float x, float y) => new Rect(x + 90, y, 105, 124);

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
                VItemPic(item, x + 12, y + 21, 87, 91);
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

#if !UNITY_EDITOR && !(TURN_FLOW_REVIEW && UNITY_STANDALONE_WIN)
        private bool vAdRequested;
        private static bool AdReady => VoyageServices.Provider?.CanShowReward == true;
#else
        // 에디터와 Windows 검수판은 광고 없이 완료와 취소를 시험한다.
        private static bool AdReady => true;
#endif

        private void VBeginAd()
        {
            if (run.BeginAd() != 0)
            {
                SaveGame();
                Go(Leaf.Ad);
#if !UNITY_EDITOR && !(TURN_FLOW_REVIEW && UNITY_STANDALONE_WIN)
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
            Go(run.Phase == VoyagePhase.Port ? Leaf.PortShop : Leaf.Main);
            if (!SaveGame())
            {
                return;
            }
            if (!rewarded)
            {
                Tell("광고 미완료 · 횟수 유지");
            }
            else if (run.Phase == VoyagePhase.Port)
            {
                Tell("새 장비가 들어왔습니다");
            }
            else if (run.Phase == VoyagePhase.Reward)
            {
                Tell("새 보상 묶음이 추가되었습니다");
            }
        }

#if UNITY_EDITOR || (TURN_FLOW_REVIEW && UNITY_STANDALONE_WIN)
        private void VEndAdTest(int id, bool rewarded, string message = null)
        {
            bool port = run.Phase == VoyagePhase.Port;
            bool ended = run.FinishAd(id, rewarded);
            if (port)
            {
                VPortDone(ended, message);
                return;
            }
            Done(ended, message);
        }
#endif

        private void VAd()
        {
#if UNITY_EDITOR || (TURN_FLOW_REVIEW && UNITY_STANDALONE_WIN)
            VHeader("광고 보상", null, "시험 모드");
            VPic(vRun.Treasure, 192, 204, 216, 216);
            VT(20, 486, 560, 74, run.Phase != VoyagePhase.Reward ? "상품 목록 갱신" : "새 보상 묶음 추가", 31, VGold);
            VT(24, 581, 552, 149, "광고 연동 전입니다. 완료와 취소를 시험합니다.\n완료하면 1회를 사용합니다.\n취소하거나 실패하면 횟수가 유지됩니다.", 22);
            int id = run.PendingAd;
            VB(24, 861, 552, 84, "실패 시험", () => VEndAdTest(id, false, "실패 · 횟수 유지"));
            VB(24, 966, 552, 84, "취소", () => VEndAdTest(id, false, "취소 · 횟수 유지"));
            VFoot("시청 완료 시험", () => VEndAdTest(id, true));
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
