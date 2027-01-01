using Subcom.Realtime;
using UnityEngine;

namespace Subcom.Turns
{
    // 지도에서 메인 무기를 보조 자리로 내릴 때의 확인 창. 이번 항해의 룬이 새로 파편 예정이 될 때만 연다.
    public sealed partial class TurnVoyage
    {
        // 확인을 기다리는 두 무기의 칸. 화면을 옮기면 닫힌다.
        private (int from, int to)? vSwapAsk;

        private void VSwapWeapons(int from, int to)
        {
            if (run.SwapNeedsConfirm(from, to))
            {
                vSwapAsk = (from, to);
                vArmed = -1;
                toastUntil = vSaveWarning;
                VDropInput();
                return;
            }
            VFinishSwap(from, to, false);
        }

        private void VFinishSwap(int from, int to, bool confirmed) =>
            Done(run.Swap(from, to, confirmed), "무기 순서를 바꿨습니다");

        private void VCloseSwapAsk()
        {
            vSwapAsk = null;
            VDropInput();
        }

        // 뒤 화면을 그린 다음에 호출한다. 여기서 등록한 동작만 누를 수 있다.
        private void VDrawSwapAsk()
        {
            if (!vSwapAsk.HasValue)
            {
                return;
            }
            var (from, to) = vSwapAsk.Value;
            VoyageWeapon main = run.Weapons[0];
            string runes = string.Join(", ", run.Pouch.DemotedRunes(main.Sockets)
                .ConvertAll(rune => VRuneName(RuneRules.Code(rune.Element, rune.Tier))));
            VC(0, 0, 600, 1200, new Color(0, 0, 0, .78f));
            vActions.Clear();
            VP(24, 560, 552, 400, VSlate, VGold);
            VT(44, 584, 512, 60, "메인 무기를 내릴까요?", 32, VGold);
            VPic(vEquipment.WeaponIcon(main.Code), 250, 650, 100, 88);
            VT(44, 746, 512, 42, $"{Gear.Names[main.Code]}(메인)에 끼운 이번 항해의 룬:", 23);
            VT(44, 790, 512, 44, runes, 25, VMint);
            VT(44, 850, 512, 42, "이 룬들에 '파편 예정'이 붙습니다.", 23);
            VT(44, 894, 512, 42, "정산 때 메인 무기에 없으면 파편이 됩니다.", 23, VRed);
            // 취소가 무기 줄(y 990~1083)을 덮어, 순서를 바꾸던 연타가 확정으로 이어지지 않는다.
            VB(18, 990, 564, 93, "취소", VCloseSwapAsk, false, true, null, 28);
            VB(18, 1104, 564, 80, "순서 바꾸기", () => VFinishSwap(from, to, true), true, true, null, 28);
        }
    }
}
