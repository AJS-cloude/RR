using System;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        // 검사에서만 다른 접두어로 바꿔 실제 항해 기록과 분리한다.
        private static string VKey = "RuneRoute.Voyage.1219.";
        private const int RecordFormat = 1;
        private const long MaxRevision = 1_000_000_000_000;
        // 저장 실패 뒤 다시 쓰기까지의 초. 시험값이다.
        private const float VSaveRetry = 5f;
        private long generation;
        private bool vReadOnly;
        private bool vMapPreview;
        // 마지막 쓰기가 실패해 메모리의 진행이 기록보다 앞서 있다. 쓰기에 성공해야만 지운다.
        private bool vSavePending;
        private float vSaveRetryAt;
#if UNITY_EDITOR
        // 검사에서만 넣는다. 인수는 SetString 직전 false, Save 직전 true이며 예외를 던지면 쓰기 실패가 된다.
        private static Action<bool> vWriteFault;
#endif

        [Serializable]
        private sealed class Logbook
        {
            public int format = RecordFormat;
            public long revision;
            public int speed;
            public bool calm;
            public string route;
            public string action;
            // 저장한 UTC 초. 기록을 고를 때 보여 주며 이전 저장은 0이다.
            public long savedAt;
            // 이어 할 훈련 전투. 항해의 전투(action)와 섞지 않으며 이전 저장은 비어 있다.
            public string training;
        }

        // 완료 전투 위치와 거래 내역은 항해에, 진행 중 판과 난수는 별도 문자열에 기록한다.
        // 마지막 한 번의 쓰기가 중단돼도 이전 저장을 지우지 않는다.
        /// <returns>쓰기에 실패하면 false. 저장하지 않는 상태에서는 true다.</returns>
        private bool SaveGame()
        {
#if TURN_FLOW_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (vFixture)
            {
                return true;
            }
#endif
            if (run == null || vReadOnly || vMapPreview || vFrozen)
            {
                return true;
            }
            try
            {
                if (battle != null && battle.Training)
                {
                    KeepDrill();
                }
                var log = new Logbook
                {
                    revision = generation + 1,
                    speed = speed,
                    calm = fightCalm,
                    route = JsonUtility.ToJson(run),
                    action = battle == null || battle.Training ? "" : JsonUtility.ToJson(battle),
                    savedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    training = vDrill
                };
#if UNITY_EDITOR
                vWriteFault?.Invoke(false);
#endif
                PlayerPrefs.SetString(VKey + (log.revision % 2), JsonUtility.ToJson(log));
#if UNITY_EDITOR
                vWriteFault?.Invoke(true);
#endif
                PlayerPrefs.Save();
                generation = log.revision;
                vSaveWarning = 0;
                vSavePending = false;
                return true;
            }
            catch (Exception ex)
            {
                vSavePending = true;
                vSaveRetryAt = vClock + VSaveRetry;
                Debug.LogWarning("항해 저장 실패 " + ex.Message);
                vSaveWarning = 0;
                Tell("저장 실패 · 저장 공간을 확인해 주세요");
                vSaveWarning = toastUntil;
                return false;
            }
        }

        private static bool VTryRead(string value, out Logbook data, out Voyage route)
        {
            data = null;
            route = null;
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<Logbook>(value);
                if (data == null || data.format != RecordFormat || data.revision <= 0 || data.revision > MaxRevision || string.IsNullOrEmpty(data.route))
                {
                    return false;
                }
                route = JsonUtility.FromJson<Voyage>(data.route);
                if (route == null)
                {
                    return false;
                }
                route.FitLimits();
                return route.IsValid();
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>무기 체험 화면이 보유 장비를 확인할 때 쓴다. 저장을 쓰거나 복구하지 않는다.</summary>
        internal static Voyage ReadRecord()
        {
            bool a = VTryRead(PlayerPrefs.GetString(VKey + "0"), out Logbook x, out Voyage vx);
            bool b = VTryRead(PlayerPrefs.GetString(VKey + "1"), out Logbook y, out Voyage vy);
            if (!a && !b)
            {
                return new Voyage();
            }
            return a && (!b || x.revision > y.revision) ? vx : vy;
        }

        private void Restore()
        {
            string first = PlayerPrefs.GetString(VKey + "0");
            string second = PlayerPrefs.GetString(VKey + "1");
            bool a = VTryRead(first, out Logbook x, out Voyage vx);
            bool b = VTryRead(second, out Logbook y, out Voyage vy);
            vMapPreview = false;
            battle = null;
            paused = false;
            if (!a && !b)
            {
                run = new Voyage();
                vDrill = "";
                vReadOnly = first.Length + second.Length > 0;
                if (!vReadOnly)
                {
                    VRollStarter();
                }
                return;
            }
            VKeepRejected(first, a);
            VKeepRejected(second, b);
            bool pickFirst = a && (!b || x.revision > y.revision);
            run = pickFirst ? vx : vy;
            Logbook saved = pickFirst ? x : y;
            generation = saved.revision;
            speed = Mathf.Clamp(saved.speed, 1, tripleUnlocked ? 3 : 2);
            fightCalm = saved.calm;
            if (run.PendingAd != 0)
            {
                run.FinishAd(run.PendingAd, false);
            }
            RestoreDrill(saved.training);
            if (run.Phase != VoyagePhase.Fight)
            {
                return;
            }
            try
            {
                var current = JsonUtility.FromJson<TurnBattle>(saved.action);
                if (VBattleFits(current, run))
                {
                    battle = current;
                    carriedRevives = run.ConsumableRevives;
                    if (battle.Finished)
                    {
                        // 승패가 확정된 뒤 끊긴 기록은 결과만 반영한다. 지도 복귀나 자발 정산으로 바꿀 수 없다.
                        SettleBattle();
                        return;
                    }
                    ResetFightView();
                    // 누계는 저장하지 않으므로 복원 뒤의 측정은 부분값이다.
                    fightRestored = true;
                    return;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("전투 복구 생략 " + ex.Message);
            }
            run.BackToMap();
            Tell("전투 기록을 불러올 수 없어 지도로 돌아왔습니다");
        }

        // 검증에 탈락한 칸은 다음 저장이 덮으므로 원문을 따로 남긴다. 실패해도 진행은 막지 않는다.
        private static void VKeepRejected(string raw, bool valid)
        {
            if (valid || raw.Length == 0)
            {
                return;
            }
            try
            {
                PlayerPrefs.SetString(VKey + "Rejected", raw);
                PlayerPrefs.Save();
                Debug.LogWarning("읽을 수 없는 저장 칸을 따로 보존했습니다");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("저장 칸 보존 실패 " + ex.Message);
            }
        }

        private static bool VBattleFits(TurnBattle current, Voyage route) =>
            current != null && current.IsValid() && current.Floor == route.Floor &&
            current.Difficulty == route.Difficulty && current.Kind == FightKind(route.Stop) &&
            current.Potions.Length == route.Potions.Length && VSameWeapons(current, route);

        // 정산할 때 전투의 결과를 항해의 같은 칸에 옮기므로 무기와 순서까지 같아야 한다.
        private static bool VSameWeapons(TurnBattle current, Voyage route)
        {
            if (current.Weapons.Length != route.Weapons.Count)
            {
                return false;
            }
            for (int i = 0; i < current.Weapons.Length; i++)
            {
                if (current.Weapons[i].Code != route.Weapons[i].Code ||
                    current.Weapons[i].Element != route.Weapons[i].Element ||
                    current.Weapons[i].Tuned != route.Weapons[i].Tuned)
                {
                    return false;
                }
            }
            return true;
        }

        private void VPrevious()
        {
            // 지도에서 돌아올 때는 기록을 다시 읽으므로, 저장 안 된 전투는 먼저 저장해야 한다.
            if (vSavePending && !SaveGame())
            {
                return;
            }
            // 지도만 살펴본 뒤 앱을 닫으면 기존 전투를 다시 선택할 수 있다.
            if (battle != null && run.BackToMap())
            {
                vMapPreview = true;
                battle = null;
                paused = false;
                Go();
            }
        }
    }
}
