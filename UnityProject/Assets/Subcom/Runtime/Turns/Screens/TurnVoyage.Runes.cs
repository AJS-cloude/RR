using System;
using System.Collections.Generic;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom.Turns
{
    // 룬을 끼우고 빼는 화면의 상태와 조작. 항구에서는 '룬 장착', 항해에서는 '가방'이다. 그리기는 TurnVoyage.RunesView.cs다.
    public sealed partial class TurnVoyage
    {
        // 확인 창. Mark는 획득 룬을 보조 무기에 끼울 때, Drop은 원래 갖고 있던 룬을 버릴 때다.
        private enum RuneAsk { None, Mark, Drop }

        private const string RemoveLabel = "빼기";

        private Leaf vRuneFrom;
        private bool vRuneGear;
        // 항해 무기의 순서. 장비 부위는 내 장비 화면과 함께 vSlot을 쓴다.
        private int vRuneWeapon;
        private int vRuneHole;
        // 목록에서 고른 룬의 Id. 0은 고르지 않음이다.
        private int vRunePick;
        private RuneAsk vRuneAsk;
        private readonly List<Rune> vRuneList = new();

        // 항구의 무기 탭은 무기가 아니라 종류마다 기억한 시작 배치를 바꾼다.
        private bool VRuneStart => !run.Active && !vRuneGear;

        private void VOpenRunes(Leaf from, bool gear, int hole = -1)
        {
            run.FillSockets();
            VKeepOwnedChoice();
            Go(Leaf.Runes);
            vRuneFrom = from;
            vRuneGear = gear;
            vRuneWeapon = 0;
            VAimRune(hole);
        }

        private void VPickRuneTab(bool gear)
        {
            vRuneGear = gear;
            VAimRune();
        }

        // 대상을 바꾸면 고른 룬을 풀고 첫 빈 칸을 고른다.
        private void VAimRune(int hole = -1)
        {
            // 안내가 대상의 이름을 가리므로 다른 대상을 고르면 거둔다.
            toastUntil = vSaveWarning;
            vRunePick = 0;
            vScroll = 0;
            vRuneHole = Mathf.Max(0, hole);
            if (hole < 0)
            {
                VPickEmptyHole();
            }
        }

        private void VPickEmptyHole()
        {
            int empty = Array.IndexOf(VRuneSockets()?.Ids ?? Array.Empty<int>(), 0);
            if (empty >= 0)
            {
                vRuneHole = empty;
            }
        }

        // 찬 칸을 누르면 '빼기'가 되도록 고른 룬을 푼다. 빈 칸은 고른 룬을 끼울 자리로 쓴다.
        private void VPickHole(int hole)
        {
            vRuneHole = hole;
            if (VRuneSockets().Ids[hole] != 0)
            {
                vRunePick = 0;
            }
        }

        /// <summary>지금 대상의 칸. 착용하지 않은 부위는 null이다. 시작 배치는 사본이라 고쳐도 저장되지 않는다.</summary>
        private RuneSockets VRuneSockets()
        {
            if (vRuneGear)
            {
                int item = run.Equipped[vSlot];
                return item < 0 ? null : run.Inventory[item].Sockets;
            }
            if (!run.Active)
            {
                return VStartLayout(vWeapon);
            }
            vRuneWeapon = Mathf.Clamp(vRuneWeapon, 0, run.Weapons.Count - 1);
            return run.Weapons[vRuneWeapon].Sockets;
        }

        // 기억한 룬 가운데 지금 보관함에 있는 것만 출항할 때 끼워진다.
        private RuneSockets VStartLayout(int code)
        {
            var sockets = new RuneSockets(Voyage.StartSockets(code));
            int[] layout = run.Pouch.Layout(code % 12);
            for (int i = 0; i < sockets.Ids.Length && i < layout.Length; i++)
            {
                if (run.Pouch.Find(layout[i])?.Place == RunePlace.Storage)
                {
                    sockets.Ids[i] = layout[i];
                }
            }
            return sockets;
        }

        // 기억한 룬이 장비로 옮겨 갔거나 없어진 칸.
        private bool VStartMissing(int code, int hole)
        {
            int[] layout = run.Pouch.Layout(code % 12);
            return hole < layout.Length && layout[hole] != 0 &&
                run.Pouch.Find(layout[hole])?.Place != RunePlace.Storage;
        }

        private bool VInStartLayout(int id) => run.Pouch.Layouts.Exists(x => Array.IndexOf(x.Ids, id) >= 0);

        // 항해 중에는 가방의 룬만 쓴다. 보관함의 룬은 보이지 않는다.
        private List<Rune> VRuneStock()
        {
            vRuneList.Clear();
            foreach (Rune rune in run.Pouch.Runes)
            {
                if (rune.Place == RunePlace.Bag || (!run.Active && rune.Place == RunePlace.Storage))
                {
                    vRuneList.Add(rune);
                }
            }
            return vRuneList;
        }

        // 살펴보기와 읽기 전용 기록의 변경은 저장되지 않으므로 받지 않는다.
        private string VRuneLock()
        {
            if (vMapPreview)
            {
                return "진행 중인 전투가 있어 가방은 살펴보기만 할 수 있습니다.";
            }
            if (vReadOnly)
            {
                return "저장 파일이 손상되어 룬을 바꿀 수 없습니다.";
            }
            return run.PendingAd != 0 ? "광고를 마친 뒤에 바꿀 수 있습니다." : null;
        }

        /// <summary>아래 버튼. block은 누를 수 없는 이유이고, 아직 고르지 않았을 뿐이면 빈 문자열이다.</summary>
        private (string label, string block) VRuneButton()
        {
            RuneSockets sockets = VRuneSockets();
            Rune picked = run.Pouch.Find(vRunePick);
            bool filled = sockets != null && sockets.Has(vRuneHole) && sockets.Ids[vRuneHole] != 0;
            string label = picked == null ? filled ? RemoveLabel : "룬을 먼저 고르세요" : filled ? "바꿔 끼우기" : "끼우기";
            string block = VRuneLock();
            if (block != null)
            {
                return (label, block);
            }
            if (sockets == null)
            {
                return ("끼우기", "착용한 장비가 없습니다.");
            }
            if (picked != null)
            {
                return (label, vRuneGear && picked.Gained ? "이번 항해에서 얻은 룬은 무기에만 끼웁니다." : null);
            }
            if (!filled)
            {
                return (label, "");
            }
            // 시작 배치는 룬을 옮기지 않으므로 보관함이 가득 차도 뺄 수 있다.
            if (run.Active && run.Pouch.Count(RunePlace.Bag) >= RunePouch.BagSpare)
            {
                return (label, "가방의 룬 칸이 가득 차 뺄 수 없습니다.");
            }
            if (!run.Active && vRuneGear && run.Pouch.Count(RunePlace.Storage) >= RunePouch.StorageLimit)
            {
                return (label, "보관함이 가득 차 뺄 수 없습니다.");
            }
            return (label, null);
        }

        private void VUseRune(bool confirmed)
        {
            bool put = vRunePick > 0;
            RuneResult result = VRuneButton().block != null ? RuneResult.Refused : VChangeRune(confirmed);
            if (result == RuneResult.NeedsConfirm)
            {
                VAskRune(RuneAsk.Mark);
                return;
            }
            vRuneAsk = RuneAsk.None;
            // 바꾼 직후의 연타가 방금 끼운 룬을 빼지 않게 잠시 받지 않는다.
            VDropInput();
            if (result == RuneResult.Refused)
            {
                Tell("지금은 룬을 바꿀 수 없습니다");
                return;
            }
            vRunePick = 0;
            if (put)
            {
                VPickEmptyHole();
            }
            // 저장에 실패하면 SaveGame의 안내를 성공 문구로 덮지 않는다.
            if (SaveGame())
            {
                Tell(put ? "룬을 끼웠습니다" : "룬을 뺐습니다");
            }
        }

        private RuneResult VChangeRune(bool confirmed)
        {
            bool done;
            if (vRuneGear)
            {
                int item = run.Equipped[vSlot];
                if (vRunePick > 0)
                {
                    return run.SocketGear(item, vRuneHole, vRunePick);
                }
                done = run.UnsocketGear(item, vRuneHole);
            }
            else if (!run.Active)
            {
                done = VSetStart(vWeapon % 12, vRuneHole, vRunePick);
            }
            else
            {
                if (vRunePick > 0)
                {
                    return run.SocketWeapon(vRuneWeapon, vRuneHole, vRunePick, confirmed);
                }
                done = run.UnsocketWeapon(vRuneWeapon, vRuneHole);
            }
            return done ? RuneResult.Done : RuneResult.Refused;
        }

        // 모델은 같은 룬을 두 칸에 기억하지 않는다. 쓰던 칸을 먼저 비워 옮긴 것처럼 보이게 한다.
        private bool VSetStart(int kind, int hole, int id)
        {
            int used = id > 0 ? Array.IndexOf(run.Pouch.Layout(kind), id) : -1;
            return (used < 0 || used == hole || run.SetStartRune(kind, used, 0)) && run.SetStartRune(kind, hole, id);
        }

        private void VAskRune(RuneAsk ask)
        {
            vRuneAsk = ask;
            toastUntil = vSaveWarning;
            VDropInput();
        }

        private void VCloseRuneAsk()
        {
            vRuneAsk = RuneAsk.None;
            VDropInput();
        }

        // 버릴 룬을 고른 뒤. 원래 갖고 있던 룬은 영영 사라지므로 한 번 더 묻는다.
        private void VSwapClaimedRune()
        {
            Rune old = run.BagRune(vArmed);
            if (old != null && !old.Gained)
            {
                VAskRune(RuneAsk.Drop);
                return;
            }
            VAccept(vArmed, "획득");
        }

        private static string VRuneName(Rune rune) => VRuneName(RuneRules.Code(rune.Element, rune.Tier));

        private static int VRuneCount(RuneSockets sockets)
        {
            int count = 0;
            foreach (int id in sockets?.Ids ?? Array.Empty<int>())
            {
                count += id != 0 ? 1 : 0;
            }
            return count;
        }

        private string VGearBase(Outfit gear)
        {
            int count = gear.Sockets?.Ids?.Length ?? 0;
            return run.GearBase(gear) + (count > 0 ? $"  ·  룬 칸 {count}" : "");
        }

        // 지급할 때와 같이 티어의 기본 칸보다 적게 적힌 상품은 기본 칸으로 본다.
        private static int VProductSockets(Product weapon) =>
            Math.Max(weapon.WeaponSockets, RuneRules.BaseWeaponSockets(weapon.Code / 12 + 1));
    }
}
