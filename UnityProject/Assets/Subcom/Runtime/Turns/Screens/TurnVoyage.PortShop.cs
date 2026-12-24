using System;
using UnityEngine;

namespace Subcom.Turns
{
    // 항구 상점과 구매 확인. 상품과 가격, 한도는 Voyage.PortShop.cs가 정한다.
    public sealed partial class TurnVoyage
    {
        private static readonly DateTime VFirstDay = new DateTime(2020, 1, 1);
        // 확인 화면이 다루는 상품. 장비는 칸 번호, 재료는 VMaterialItem이다.
        private const int VMaterialItem = Voyage.PortItems;
        private int vPortItem;
        private int vPortStock;
        private int vPortPacks;

        private static int VToday => (int)(DateTime.Now.Date - VFirstDay).TotalDays;

        private void VOpenPortShop()
        {
            if (run.OpenPortShop(VToday))
            {
                SaveGame();
            }
            Go(Leaf.PortShop);
        }

        private void VPortShop()
        {
            // 상점을 켜 둔 채 날이 바뀌어도 어제 상품이 남지 않게 한다.
            if (run.OpenPortShop(VToday))
            {
                SaveGame();
            }
            VHeader("항구 상점", () => Go());
            GUI.BeginGroup(VR(0, 99, 600, 175));
            int frame = RunArtwork.ShopFrame(vClock);
            VPic(vRun.ShopFrames[frame], 0, -21, 600, 877);
            VPic(vRun.MerchantFrames[frame], 223, 0, 308, 450);
            VPic(vRun.Counter, 0, 142, 600, 324);
            GUI.EndGroup();
            VGemChip();
            VP(16, 116, 226, 64, VInk, VGold);
            VT(26, 116, 206, 64, $"강화 재료  {run.Materials:N0}", 23, VGold);

            int left = Voyage.MaterialPackLimit - run.PortPacks;
            VT(28, 284, 544, 36, $"강화 재료  ·  오늘 {left}번 더 살 수 있습니다", 22, VMute, TextAnchor.MiddleLeft);
            VPortItem(324, VI("Medal"), $"강화 재료 {Voyage.MaterialPack}개", VWhite, Voyage.MaterialPackCost,
                left == 0, run.CanBuyMaterials, VMaterialItem);
            VT(28, 456, 544, 36, "오늘의 장비", 22, VMute, TextAnchor.MiddleLeft);
            for (int i = 0; i < run.PortGear.Count; i++)
            {
                Outfit gear = run.PortGear[i];
                VPortItem(496 + i * 134, VOutfitArt(gear), VOutfitName(gear), VGrades[gear.Grade], Voyage.PortPrice(gear),
                    run.PortSold[i], run.CanBuyPortGear(i), i);
                VLink(24, 496 + i * 134, 106, 124, "정보" + i,
                    () => VOpenInfo(new Product { Kind = ProductKind.Equipment, Gear = gear }));
            }
            int ads = Voyage.PortAdLimit - run.PortAdsUsed;
            VB(24, 906, 552, 84, AdReady ? $"광고로 장비 바꾸기   {ads}/{Voyage.PortAdLimit}" : "지금은 볼 수 있는 광고가 없습니다",
                VBeginAd, false, run.CanAd && AdReady);
            VT(24, 1002, 552, 60, run.PortStockId > 0
                ? "날마다 새 상품이 들어옵니다. 그림을 누르면 능력을 볼 수 있습니다."
                : "상품을 준비하지 못했습니다. 휴대폰의 날짜를 확인해 주세요.", 21, VMute);
            VFoot("항구로", () => Go());
        }

        private void VPortItem(float y, Texture art, string name, Color color, int price, bool sold, bool can, int item)
        {
            VP(24, y, 552, 124, VSlate, VLine);
            VPic(art, 40, y + (item == VMaterialItem ? 24 : 10), 76, 76);
            if (item != VMaterialItem)
            {
                VT(30, y + 90, 96, 28, "정보", 21, VMint);
            }
            VT(136, y, 260, 124, name, 26, sold ? VMute : color, TextAnchor.MiddleLeft);
            if (sold)
            {
                VT(412, y, 152, 124, "품절", 25, VMute);
                return;
            }
            VB(412, y + 14, 152, 96, "", null, false, can, VGold);
            VPic(vUi.Gem, 430, y + 38, 42, 48, ScaleMode.ScaleToFit, can ? Color.white : VMute);
            VT(476, y + 14, 76, 96, price.ToString(), 28, can ? VGold : VRed);
            if (can)
            {
                VLink(412, y + 14, 152, 96, "구매" + item, () => VAskPort(item));
            }
        }

        private void VAskPort(int item)
        {
            vPortItem = item;
            vPortStock = run.PortStockId;
            vPortPacks = run.PortPacks;
            Go(Leaf.ConfirmBuy);
        }

        // 취소를 위에 두고 구매 뒤 같은 자리는 '항구로'가 되게 해 연타로 두 번 사지 않게 한다.
        private void VConfirmBuy()
        {
            bool material = vPortItem == VMaterialItem;
            Outfit gear = material ? null : run.PortGear[vPortItem];
            int price = material ? Voyage.MaterialPackCost : Voyage.PortPrice(gear);
            VPic(vRun.Lobby, 0, 100, 600, 1100, ScaleMode.ScaleAndCrop);
            VC(0, 100, 600, 1100, new Color(0, .04f, .1f, .72f));
            VHeader("구매 확인", () => Go(Leaf.PortShop));
            VGemChip();
            VP(23, 140, 554, 700, VInk, VMint);
            VPic(material ? VI("Medal") : VOutfitArt(gear), 220, 170, 160, 160);
            VT(37, 350, 526, 60, material ? $"강화 재료 {Voyage.MaterialPack}개" : VOutfitName(gear), 31,
                material ? VGold : VGrades[gear.Grade]);
            if (material)
            {
                VT(37, 420, 526, 50, $"강화 재료    {run.Materials:N0}  →  {run.Materials + Voyage.MaterialPack:N0}", 24, VWhite);
            }
            else
            {
                VT(37, 420, 526, 50, run.GearBase(gear), 26, VWhite);
                for (int i = 0; i < gear.Options.Length; i++)
                {
                    VT(37, 476 + i * 46, 526, 44, run.Option(gear, i), 23, VMute);
                }
                VT(37, 590, 526, 44, "산 장비는 보관함에 들어갑니다.", 22, VMute);
            }
            VT(37, 670, 526, 56, $"보석 {price}개를 쓰고 살까요?", 27);
            VT(37, 740, 526, 56, $"보석    {run.Coins:N0}  →  {run.Coins - price:N0}", 24, VMint);
            VB(24, 979, 552, 84, "취소", () => Go(Leaf.PortShop));
            VFoot($"구매  ·  보석 {price}", VBuyPort, material ? run.CanBuyMaterials : run.CanBuyPortGear(vPortItem));
        }

        private void VBuyPort()
        {
            bool material = vPortItem == VMaterialItem;
            string name = material ? $"강화 재료 {Voyage.MaterialPack}개" : VOutfitName(run.PortGear[vPortItem]);
            int before = run.Coins;
            bool bought = material ? run.BuyMaterials(vPortStock, vPortPacks) : run.BuyPortGear(vPortStock, vPortItem);
            if (VPortDone(bought, "구매 완료  ·  " + name))
            {
                ReportPortBuy(name, before - run.Coins);
            }
        }

        // 저장에 실패하면 SaveGame의 안내를 성공 문구로 덮지 않는다.
        private bool VPortDone(bool ok, string message)
        {
            Go(Leaf.PortShop);
            if (!ok)
            {
                Tell("상품과 보석을 확인해 주세요");
                return false;
            }
            if (SaveGame() && message != null)
            {
                Tell(message);
            }
            return true;
        }

        // 성장이 너무 빨라지는지 볼 근거. 개발판에서만 남는다.
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        [System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private void ReportPortBuy(string item, int price)
        {
            Debug.Log($"[PortShop] item={item} price={price} gems={run.Coins} materials={run.Materials} " +
                $"packs={run.PortPacks} ads={run.PortAdsUsed} runs={run.RunId}");
        }
    }
}
