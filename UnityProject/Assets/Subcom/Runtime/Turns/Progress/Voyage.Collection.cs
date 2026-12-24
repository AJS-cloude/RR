using System.Collections.Generic;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public sealed partial class Voyage
    {
        // 종류 12 × 티어 3의 기존 Gear.Code에 속성 5종을 곱해 등록표를 만든다.
        public bool Known(int code, Element element)
        {
            return code >= 0 && code < 36 && (uint)element < 5 && Registered[code * 5 + (int)element];
        }

        /// <summary>어느 속성이든 등록한 장비만 출항과 무기 체험에서 고를 수 있다.</summary>
        public bool Owns(int code)
        {
            for (int element = 0; element < 5; element++)
            {
                if (Known(code, (Element)element))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>이 장비에서 등록한 속성 수. 0~5.</summary>
        public int KnownCount(int code)
        {
            int count = 0;
            for (int element = 0; element < 5; element++)
            {
                count += Known(code, (Element)element) ? 1 : 0;
            }
            return count;
        }

        public bool Complete(int kind)
        {
            if (kind < 0 || kind >= 12)
            {
                return false;
            }
            for (int code = kind; code < 36; code += 12)
            {
                for (int i = 0; i < 5; i++)
                {
                    if (!Known(code, (Element)i))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        public int StartCost(int code)
        {
            int cost = code / 12 == 2 ? 60 : 20;
            if (code < 12)
            {
                return 0;
            }
            return Complete(code % 12) ? cost / 2 : cost;
        }

        private void AcquireWeapon(int code, Element element, int slot)
        {
            if (Known(code, element))
            {
                Shards[code % 12] += 1 + code / 12;
            }
            Direct[code] = true;
            Registered[code * 5 + (int)element] = true;
            VoyageWeapon weapon = new VoyageWeapon { Code = code, Element = element };
            if (slot == Weapons.Count)
            {
                Weapons.Add(weapon);
            }
            else
            {
                Weapons[slot] = weapon;
            }
        }

        public int ShardCost(int code) => 3 * (1 + code / 12);

        public bool CanUnlock(int code)
        {
            if (Phase != VoyagePhase.Port || code < 0 || code >= 36 || !Direct[code] ||
                Shards[code % 12] < ShardCost(code))
            {
                return false;
            }
            for (int element = 0; element < 5; element++)
            {
                if (!Known(code, (Element)element))
                {
                    return true;
                }
            }
            return false;
        }

        public bool Unlock(int code)
        {
            if (!CanUnlock(code))
            {
                return false;
            }
            List<int> missing = new List<int>();
            for (int i = 0; i < 5; i++)
            {
                if (!Known(code, (Element)i))
                {
                    missing.Add(i);
                }
            }
            Registered[code * 5 + missing[Draw(missing.Count)]] = true;
            Shards[code % 12] -= ShardCost(code);
            return Commit();
        }

        public bool Exchange(int kind, int toKind = -1)
        {
            if (Phase != VoyagePhase.Port || !Complete(kind) || Shards[kind] < 3 ||
                toKind < -1 || toKind >= 12 || toKind == kind)
            {
                return false;
            }
            Shards[kind] -= 3;
            if (toKind < 0)
            {
                Coins += 10;
            }
            else
            {
                Shards[toKind]++;
            }
            return Commit();
        }
    }
}
