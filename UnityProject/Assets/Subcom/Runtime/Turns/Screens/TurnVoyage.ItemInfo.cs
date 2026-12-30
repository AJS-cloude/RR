using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private Product vInfo;
        // 상점에서 연 칸 번호. -1이면 구매 버튼이 없다.
        private int vInfoSlot = -1;
        private Leaf vInfoLeaf;
        private VoyagePhase vInfoPhase;

        private void VOpenInfo(Product item, int shopSlot = -1)
        {
            vInfo = item;
            vInfoSlot = shopSlot;
            vInfoLeaf = leaf;
            vInfoPhase = run.Phase;
            toastUntil = 0;
            // 가방의 '폐기 확정' 대기는 팝업을 거치면 풀어, 닫은 직후 한 번 눌러 버려지지 않게 한다.
            if (leaf == Leaf.Supplies)
            {
                vArmed = -1;
            }
            VDropInput();
        }

        private void VCloseInfo()
        {
            vInfo = null;
            VDropInput();
        }

        // 다시 그리기 전에 뒤 화면의 버튼이 남아 있지 않게 비우고, 연타를 잠시 받지 않는다.
        private void VDropInput()
        {
            vActions.Clear();
            vHeld = false;
            vTapLock = vClock + VTapGuard;
        }

        // 뒤 화면을 그린 다음에 호출한다. 여기서 등록한 동작만 누를 수 있다.
        private void VDrawInfo()
        {
            if (vInfo == null)
            {
                return;
            }
            if (vCover || vInfoLeaf != leaf || vInfoPhase != run.Phase)
            {
                vInfo = null;
                return;
            }
            Product item = vInfo;
            bool shop = vInfoSlot >= 0;
            VC(0, 0, 600, 1200, new Color(0, 0, 0, .78f));
            vActions.Clear();
            VP(24, 172, 552, shop ? 830 : 700, VSlate, VGold);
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
                VT(35, 655, 530, 70, VInfoNote(item, shop), 22, VMute);
            }
            if (shop)
            {
                int slot = vInfoSlot;
                VT(43, 801, 514, 53, $"기본가 {item.BasePrice} G     할인 {run.Discount(item)}%", 20, VMint);
                VB(48, 884, 504, 92, "구매   ·   " + run.Price(item) + " G", () => VBuy(slot), true,
                    run.Gold >= run.Price(item), null, 30);
            }
            VWide(VR(496, 186, 66, 66), VR(485, 175, 88, 88), "×", VCloseInfo, VWhite, 40);
        }

        private string VInfoNote(Product item, bool shop)
        {
            switch (item.Kind)
            {
                case ProductKind.Weapon:
                    if (run.Owns(item.Code))
                    {
                        return "이미 컬렉션에 있는 무기입니다.";
                    }
                    return shop ? "구매 확정 시 컬렉션에 등록됩니다." : "획득하면 컬렉션에 등록됩니다.";
                case ProductKind.Potion:
                    return "한 칸에 한 개씩 보관합니다.";
                case ProductKind.Rune:
                    return "항해에서 얻은 룬은 룬 가방에 넣습니다.";
                default:
                    // 보상 묶음의 유물은 아직 고르기 전의 후보라 적용됐다고 쓰지 않는다.
                    return shop ? "이번 항해에 즉시 적용됩니다." : "이번 항해에만 적용되는 유물입니다.";
            }
        }
    }
}
