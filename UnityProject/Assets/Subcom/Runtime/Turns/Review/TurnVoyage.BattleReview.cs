#if TURN_FLOW_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using Subcom.Realtime;
using UnityEngine;
using Cue = Subcom.Turns.TurnEventKind;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        // 고정 사례의 시작 조건만 주입한다. 입력은 전투 화면의 처리기를 그대로 거친다.
        private void BattleFixture(string id, int seed, int difficulty, TurnFight kind, params int[] codes)
        {
            Go();
            var weapons = new TurnWeapon[codes.Length];
            for (int i = 0; i < codes.Length; i++)
            {
                weapons[i] = new TurnWeapon(codes[i], (Element)((i + 3) % 5));
            }
            int floor = kind == TurnFight.Boss ? 10 : 4;
            battle = TurnBattle.Create(seed, difficulty, floor, kind, 100, 100,
                weapons, new[] { 0, 1, 2, -1, 4 }, 120);
            ResetFightView();
            Debug.Log($"[BattleTour] {id} seed={seed} 난도={difficulty} 전투={kind} 무기={string.Join(",", codes)}");
        }

        // 이 도중에는 검수 Runner가 Update 시계를 멈춘다. 실제 연출에서 원하는 프레임까지 진행한다.
        private void BattleFrame(Cue kind, float fraction = .45f)
        {
            for (int i = 0; i < 6000 && FightAnimating; i++)
            {
                // 매치와 낙하는 판 줄에서, 나머지는 공격 줄에서 찾는다.
                if ((fightBoardEvent?.Kind == kind && FightBoardFraction >= fraction) ||
                    (fightEvent.Kind == kind && FightFraction >= fraction))
                {
                    return;
                }
                fightClock += .01f;
                AdvanceFightMotion(.01f);
            }
            throw new InvalidOperationException("전투 연출 누락 " + kind);
        }

        private void BattleIdle()
        {
            for (int i = 0; i < 6000 && FightAnimating; i++)
            {
                fightClock += .01f;
                AdvanceFightMotion(.01f);
            }
            if (FightAnimating)
            {
                throw new InvalidOperationException("연출 종료 시간 초과");
            }
        }

        private void BattleLine()
        {
            for (int i = 0; i < battle.Board.Length; i++)
            {
                battle.Board[i] = (Element)((i % battle.Size + i / battle.Size) % 3);
            }
            battle.Board[0] = battle.Board[1] = battle.Board[3] = battle.Board[battle.Size + 2] = Element.Fire;
            battle.HintA = 2;
            battle.HintB = battle.Size + 2;
        }

        private IEnumerator BattleTour()
        {
            TurnBattle previous = battle;
            int oldSpeed = speed;
            bool oldPause = paused;
            Leaf oldLeaf = leaf;
            vFixture = true;
            speed = 1;
            try
            {
                BattleFixture("F01", 1, 1, TurnFight.Normal, 2, 15, 22, 19, 35, 24);
                FightSelect(1);
                yield return Shot("F01_Target", "선택한 적과 이번 턴 위협");
                ShowFightDetails(FightPopup.Enemy, 2);
                yield return Shot("F01_Trait", "주술사의 반응 능력");
                fightPopup = FightPopup.None;
                FightSwap(battle.HintA, battle.HintB);
                BattleFrame(Cue.Basic);
                yield return Shot("F01_Area", "광역 무기부터 발사", .3f);
                BattleFrame(Cue.Hit);
                yield return Shot("F01_Impact", "표적에 도달한 첫 타격", .3f);
                BattleIdle();
                yield return Shot("F01_Resolved", "다음 수와 예상 피해");

                BattleFixture("F02 HP18 방어10 강화5 공격10 두 번", 1, 1, TurnFight.Normal, 2);
                battle.Hp = 18;
                battle.Armor = 10;
                for (int i = 0; i < 3; i++)
                {
                    TurnEnemy e = battle.Enemies[i];
                    e.Ready = 1;
                    e.Action = i == 2 ? TurnAction.Boost : TurnAction.Attack;
                    e.Amount = i == 2 ? 5 : 10;
                }
                FightSelect(0);
                yield return Shot("F02_Danger", "강화 후 예상 피해 20 · 위험");
                ShowFightDetails(FightPopup.End);
                yield return Shot("F02_Confirm", "남은 이동과 예상 피해 확인");

                BattleFixture("F03", 9, 0, TurnFight.Normal, 2);
                TickFight(3.1f);
                yield return Shot("F03_Hint", "8×8 자동 힌트");
                int pair = 0;
                while (pair < battle.Board.Length - 1 &&
                    (pair % battle.Size == battle.Size - 1 || battle.Board[pair] != battle.Board[pair + 1]))
                {
                    pair++;
                }
                FightSwap(pair, pair + 1);
                BattleFrame(Cue.Invalid);
                yield return Shot("F03_Invalid", "무효 교환 복귀", .35f);
                BattleIdle();
                yield return Shot("F03_Return", "이동과 탄약 유지");

                BattleFixture("F04 화염 직선4 · 잔탄과 충전 0~5", 1, 1, TurnFight.Normal, 14, 14, 14, 14, 14, 14);
                BattleLine();
                for (int i = 0; i < 6; i++)
                {
                    battle.Weapons[i].Element = Element.Fire;
                    battle.Weapons[i].Ammo = i;
                    battle.Weapons[i].Charge = i;
                }
                FightSelect(0);
                yield return Shot("F04_Slots", "같은 무기 여섯 개의 독립 탄창");
                FightSwap(battle.HintA, battle.HintB);
                BattleFrame(Cue.Match);
                yield return Shot("F04_Line", "화염 직선 4 판정", .3f);
                BattleFrame(Cue.Fall, .35f);
                yield return Shot("F04_Fall", "공격과 함께 낙하", .35f);
                BattleFrame(Cue.Skill);
                yield return Shot("F04_Skill", "충전 완료 후 특수 스킬 발동");
                BattleFrame(Cue.Basic);
                yield return Shot("F04_Fan", "기본 사격과 보조 무기 소환", .4f);
                BattleFrame(Cue.Hit);
                yield return Shot("F04_Hit", "착탄과 누적 피해", .35f);
                BattleIdle();

                Voyage harbor = run;
                run = new Voyage();
                run.Inventory.Add(new Outfit { Slot = 0, Grade = 4 });
                run.Equipped[0] = 0;
                BattleFixture("F04 전설 방어구 검", 1, 1, TurnFight.Normal, 7);
                FightSelect(1);
                yield return Shot("F04_Armor", "전설 방어구와 검 대기 자세");
                FightSwap(battle.HintA, battle.HintB);
                BattleFrame(Cue.Basic, .48f);
                yield return Shot("F04_Dash", "검을 든 규루가 목표에 접근", .25f);
                BattleFrame(Cue.Hit, .12f);
                yield return Shot("F04_Sword", "근접 타격과 피해 반영", .3f);
                BattleIdle();
                fightPoseClock += .7f;
                yield return Shot("F04_Return", "타격 후 원래 발 위치로 복귀");
                run = harbor;
                BattleFixture("F05 준비3 · 연사 반격5 · HP4 생존1", 1, 3, TurnFight.Normal, 1);
                battle.Enemies[0].Counter = 5;
                battle.Enemies[0].Ready = 3;
                battle.Enemies[1].Ready = 1;
                battle.Hp = 4;
                battle.Bonuses.ConsumableRevives = 1;
                FightSelect(0);
                yield return Shot("F05_Wait", "5×5 준비 3턴 · 힌트 없음");
                FightSwap(battle.HintA, battle.HintB);
                BattleFrame(Cue.Counter);
                yield return Shot("F05_Counter", "개별 타격에 대한 반격");
                BattleFrame(Cue.Revive);
                yield return Shot("F05_Revive", "한 수의 연쇄까지 보호");
                BattleIdle();
                FightUsePotion(0);
                BattleIdle();
                FightEndTurn();
                BattleFrame(Cue.EnemyAction);
                yield return Shot("F05_Enemy", "적 행동 · 준비 3에서 2로");
                BattleFrame(Cue.Damage);
                yield return Shot("F05_Damage", "예고한 일반 공격");
                BattleIdle();

                BattleFixture("F06 마지막 수 · 149 충전", 1, 1, TurnFight.Normal, 2);
                battle.Moves = 1;
                battle.Fever = 149;
                yield return Shot("F06_Last", "마지막 이동 · 149 / 150");
                FightSwap(battle.HintA, battle.HintB);
                BattleIdle();
                yield return Shot("F06_Prompt", "완충 직후 한 번의 확인");
                FightStartFever();
                BattleFrame(Cue.FeverStart);
                yield return Shot("F06_Wake", "수동 발동과 각성");
                BattleIdle();
                yield return Shot("F06_Timer", "조작이 열린 시점부터 10초");
                TickFight(2);
                FightSwap(battle.HintA, battle.HintB);
                BattleFrame(Cue.Basic);
                yield return Shot("F06_Burst", "교환과 공격 연출 중 시간 정지");
                BattleIdle();
                TickFight(8);
                BattleFrame(Cue.FeverEnd);
                yield return Shot("F06_End", "잔여 이동 0 · 적 차례로");
                BattleIdle();

                BattleFixture("F07 화염 직선4 · 보스 HP 67%", 1, 1, TurnFight.Boss, 2);
                BattleLine();
                TurnEnemy boss = battle.Enemies[0];
                boss.Hp = (boss.MaxHp * 67 + 99) / 100;
                FightSelect(0);
                yield return Shot("F07_Threat", "강타 예고와 대응 조건");
                FightSwap(battle.HintA, battle.HintB);
                BattleFrame(Cue.Cancel);
                yield return Shot("F07_Cancel", "직선 4로 강타 취소");
                BattleFrame(Cue.Phase);
                yield return Shot("F07_Phase", "HP 구간 변경과 새 예고");
                BattleIdle();
                for (int i = 0; i < 3; i++)
                {
                    FightEndTurn();
                    BattleIdle();
                }
                yield return Shot("F07_Summon", "보스와 소환병 둘의 다음 행동");

                BattleFixture("F08 소환 없는 특수전 · 적 HP1 · 150 충전", 1, 1, TurnFight.Special, 8);
                foreach (TurnEnemy enemy in battle.Enemies)
                {
                    enemy.Hp = 1;
                }
                battle.Fever = 150;
                FightStartFever();
                BattleIdle();
                TickFight(4);
                yield return Shot("F08_Six", "웨이브 종료 직전 남은 6초");
                FightSwap(battle.HintA, battle.HintB);
                BattleFrame(Cue.FeverEnd);
                yield return Shot("F08_Refund", "잔여 시간 90 / 150 반환");
                BattleFrame(Cue.Wave);
                yield return Shot("F08_Wave", "다음 웨이브 3수와 새 예고");
                BattleIdle();
            }
            finally
            {
                ReleaseFightView();
                battle = previous;
                speed = oldSpeed;
                Go(oldLeaf);
                if (battle != null)
                {
                    ResetFightView();
                }
                paused = oldPause;
                vFixture = false;
            }
        }
    }
}
#endif
