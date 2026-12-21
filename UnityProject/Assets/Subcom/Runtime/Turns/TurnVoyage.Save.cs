using System;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private const string VKey = "RuneRoute.Voyage.1219.";
        private long generation;
        private bool vReadOnly;
        private bool vMapPreview;

        [Serializable]
        private sealed class Logbook
        {
            public int format = 1;
            public long revision;
            public int speed;
            public string route;
            public string action;
        }

        // 완료 전투 위치와 거래 내역은 항해에, 진행 중 판과 난수는 별도 문자열에 기록한다.
        // 마지막 한 번의 쓰기가 중단돼도 이전 저장을 지우지 않는다.
        private void SaveGame()
        {
#if TURN_FLOW_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (vFixture)
            {
                return;
            }
#endif
            if (run == null || vReadOnly || vMapPreview)
            {
                return;
            }
            try
            {
                var log = new Logbook
                {
                    revision = generation + 1,
                    speed = speed,
                    route = JsonUtility.ToJson(run),
                    action = battle == null ? "" : JsonUtility.ToJson(battle)
                };
                PlayerPrefs.SetString(VKey + (log.revision % 2), JsonUtility.ToJson(log));
                PlayerPrefs.Save();
                generation = log.revision;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("항해 저장 실패 " + ex.Message);
                Tell("저장 실패 · 저장 공간을 확인해 주세요");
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
                if (data == null || data.format != 1 || data.revision <= 0 || string.IsNullOrEmpty(data.route))
                {
                    return false;
                }
                route = JsonUtility.FromJson<Voyage>(data.route);
                if (route == null || !route.IsValid())
                {
                    return false;
                }

                // 최신 항해의 전투 판만 손상됐다면 이전의 온전한 슬롯을 우선한다.
                // 전투가 아닌 화면에서는 action이 비어 있어도 정상 저장이다.
                if (route.Phase != VoyagePhase.Fight)
                {
                    return true;
                }
                if (string.IsNullOrEmpty(data.action))
                {
                    return false;
                }
                TurnBattle snapshot = JsonUtility.FromJson<TurnBattle>(data.action);
                return snapshot != null && snapshot.IsValid() &&
                    snapshot.Floor == route.Floor &&
                    snapshot.Difficulty == route.Difficulty &&
                    snapshot.Weapons.Length == route.Weapons.Count;
            }
            catch (Exception)
            {
                return false;
            }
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
                vReadOnly = first.Length + second.Length > 0;
                return;
            }
            bool pickFirst = a && (!b || x.revision > y.revision);
            run = pickFirst ? vx : vy;
            Logbook saved = pickFirst ? x : y;
            generation = saved.revision;
            speed = Mathf.Clamp(saved.speed, 1, tripleUnlocked ? 3 : 2);
            if (run.PendingAd != 0)
            {
                run.FinishAd(run.PendingAd, false);
            }
            if (run.Phase != VoyagePhase.Fight)
            {
                return;
            }
            try
            {
                var current = JsonUtility.FromJson<TurnBattle>(saved.action);
                if (current != null && current.IsValid() && current.Floor == run.Floor &&
                    current.Difficulty == run.Difficulty && current.Weapons.Length == run.Weapons.Count)
                {
                    battle = current;
                    carriedRevives = run.ConsumableRevives;
                    ResetFightView();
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

        private void VPrevious()
        {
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
