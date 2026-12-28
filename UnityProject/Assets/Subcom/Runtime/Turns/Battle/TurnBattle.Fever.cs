using System;
using System.Collections.Generic;
using Subcom.Realtime;

namespace Subcom.Turns
{
    /// <summary>FEVER 중의 정산 한 단계. 끝날 때까지 저장해 두므로 필드를 지우거나 뜻을 바꾸지 않는다.</summary>
    [Serializable]
    public sealed class FeverStep
    {
        // 속성 순서의 룬 수. 연쇄 두 배 유물을 이미 적용한 값이다.
        public int[] Runes;
        // 이 단계에서 깨진 모양과 그 속성. 같은 순서로 짝을 이룬다.
        public int[] Shapes;
        public int[] Elements;
        /// <summary>교환의 첫 매치. 기본 공격은 여기에서만 나간다.</summary>
        public bool Direct;
    }

    // FEVER 중에는 룬 효과와 무기 공격을 쌓고, 끝날 때 단계 순서대로 한 번에 처리한다(2026-12-29 사용자 지시).
    public sealed partial class TurnBattle
    {
        private const int MaxFeverSteps = 1000;

        public List<FeverStep> Pending = new List<FeverStep>();

        // 쌓은 공격을 처리하는 동안이다. 탄약은 FEVER 소모량을 쓰고 저장하지 않는다.
        [NonSerialized] private bool releasing;

        public int HeldRunes(Element element)
        {
            int total = 0;
            foreach (FeverStep step in Pending)
            {
                total += step.Runes[(int)element];
            }
            return total;
        }

        /// <summary>쌓인 기본 공격 횟수. 교환 한 번이 한 번이다.</summary>
        public int HeldAttacks => Pending.FindAll(x => x.Direct).Count;

        /// <summary>끝날 때 발동할 스킬 횟수.</summary>
        public int HeldSkills
        {
            get
            {
                int total = 0;
                foreach (TurnWeapon w in Weapons)
                {
                    if (w.Required == 0)
                    {
                        continue;
                    }
                    int charge = w.Charge;
                    foreach (FeverStep step in Pending)
                    {
                        charge += Gain(w, step.Shapes, step.Elements);
                    }
                    total += charge / w.Required;
                }
                return total;
            }
        }

        private static int Gain(TurnWeapon w, int[] shapes, int[] elements)
        {
            int gain = 0;
            for (int i = 0; i < shapes.Length; i++)
            {
                if ((int)w.Shape == shapes[i])
                {
                    gain += (int)w.Element == elements[i] ? 2 : 1;
                }
            }
            return gain;
        }

        private void Hold(int[] runes, TurnBoard puzzle, bool direct)
        {
            var shapes = new int[puzzle.Shapes.Count];
            var elements = new int[shapes.Length];
            for (int i = 0; i < shapes.Length; i++)
            {
                shapes[i] = (int)puzzle.Shapes[i];
                elements[i] = (int)puzzle.Elements[i];
            }
            Pending.Add(new FeverStep { Runes = runes, Shapes = shapes, Elements = elements, Direct = direct });
        }

        // 바로 처리할 때와 같은 순서다. 단계마다 룬(바람 장전 포함) 다음에 무기가 쏜다.
        // 판은 이미 낙하했으므로 보호막 스킬의 타일 제거는 하지 않는다.
        private void Release()
        {
            if (Pending.Count == 0)
            {
                return;
            }
            FeverStep[] steps = Pending.ToArray();
            Pending.Clear();
            releasing = true;
            foreach (FeverStep step in steps)
            {
                if (Hp == 0)
                {
                    break;
                }
                if (step.Direct)
                {
                    focus = -1;
                }
                ResolveRunes(step.Runes);
                AddCharge(step.Shapes, step.Elements);
                FireWeapons(step.Direct, null);
            }
            FinishTraining();
            releasing = false;
            Emit(TurnEventKind.Release, "일제 공격", TotalDamage);
        }

        private void AddCharge(int[] shapes, int[] elements)
        {
            foreach (TurnWeapon w in Weapons)
            {
                if (w.Tier > 1)
                {
                    w.Charge += Gain(w, shapes, elements);
                }
            }
        }

        private bool ValidPending() => Pending == null || (Pending.Count == 0 || InFever) &&
            Pending.Count <= MaxFeverSteps && Pending.TrueForAll(ValidStep);

        private static bool ValidStep(FeverStep step) => step != null && step.Runes != null && step.Runes.Length == 5 &&
            !Array.Exists(step.Runes, x => x < 0) && step.Shapes != null && step.Elements != null &&
            step.Shapes.Length == step.Elements.Length && !Array.Exists(step.Elements, x => (uint)x >= 5);
    }
}
