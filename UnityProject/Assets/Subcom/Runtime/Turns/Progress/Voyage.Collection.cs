using System;

namespace Subcom.Turns
{
    public sealed partial class Voyage
    {
        // 등록표는 무기 36종마다 5칸이다. 속성이 있던 시절의 기록을 그대로 쓰며 어느 칸이든 켜져 있으면 보유다.
        private const int RegistryCells = 5;

        /// <summary>등록한 장비만 출항과 무기 체험에서 고를 수 있다.</summary>
        public bool Owns(int code)
        {
            if (code < 0 || code >= 36)
            {
                return false;
            }
            for (int cell = 0; cell < RegistryCells; cell++)
            {
                if (Registered[code * RegistryCells + cell])
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>같은 종류의 세 티어를 모두 보유했는지다. T2·T3의 출항 비용을 깎는다.</summary>
        public bool Complete(int kind)
        {
            if (kind < 0 || kind >= 12)
            {
                return false;
            }
            for (int code = kind; code < 36; code += 12)
            {
                if (!Owns(code))
                {
                    return false;
                }
            }
            return true;
        }

        public int StartCost(int code)
        {
            int cost = BaseStartCost(code);
            return cost > 0 && Complete(code % 12) ? cost / 2 : cost;
        }

        private static int BaseStartCost(int code) => code < 12 ? 0 : code / 12 == 2 ? 60 : 20;

        private void Register(int code)
        {
            Direct[code] = true;
            if (!Owns(code))
            {
                Registered[code * RegistryCells] = true;
            }
        }

        // sockets는 상품에 정해 둔 칸이며 티어의 기본 칸보다 적게 주지 않는다(0은 정하지 않음).
        // 적게 주면 지급은 성공하고 저장 검사만 실패한다. 바꿔 낸 무기의 룬은 가방으로, 넘치면 보관함으로 간다.
        private void AcquireWeapon(int code, int slot, int sockets = 0)
        {
            Register(code);
            if (slot < Weapons.Count && Weapons[slot].Sockets?.Ids != null)
            {
                Pouch.Empty(Weapons[slot].Sockets, true);
            }
            VoyageWeapon weapon = new VoyageWeapon
            {
                Code = code,
                Sockets = new RuneSockets(Math.Max(sockets, RuneRules.BaseWeaponSockets(code / 12 + 1)))
            };
            if (slot == Weapons.Count)
            {
                Weapons.Add(weapon);
            }
            else
            {
                Weapons[slot] = weapon;
            }
        }
    }
}
