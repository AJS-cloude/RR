#if TURN_FLOW_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using System.Text;
using UnityEngine;

namespace Subcom
{
    public sealed partial class GyuruDeck
    {
        private IEnumerator Start()
        {
            string[] args = Environment.GetCommandLineArgs();
            int idx = Array.IndexOf(args, "-turnFlow");
            if (idx < 0 || idx + 1 >= args.Length || Application.companyName != "RuneRouteDeckQA" ||
                !Application.productName.StartsWith("DeckReview-", StringComparison.Ordinal))
            {
                Application.Quit(2);
                yield break;
            }
            Application.runInBackground = true;
            Application.logMessageReceived += Turns.TurnVoyage.FailReview;
            Turns.TurnVoyage.FlowDirectory = Path.GetFullPath(args[idx + 1]);
            Directory.CreateDirectory(Turns.TurnVoyage.FlowDirectory);
            if (File.Exists(Path.Combine(Turns.TurnVoyage.FlowDirectory, "frames.tsv")))
            {
                throw new InvalidOperationException("New capture location required");
            }
            // Let the standalone player's startup overlay clear before recording the deck.
            yield return new WaitForSecondsRealtime(2.4f);
            for (int painted = 0; painted < 8; painted++)
            {
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            Turns.TurnVoyage.Record("Start", "D00_Deck", "규루의 무기 체험과 항해 시작", 1.35f, "GyuruDeck");
            CloseDeck();
        }
    }
}

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        internal static string FlowDirectory;
        private static int shots;
        private bool vFixture;

        internal static void FailReview(string text, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Assert || type == LogType.Error)
            {
                Application.logMessageReceived -= FailReview;
                Debug.Log("TURN_FLOW_FAILED " + text);
                Application.Quit(3);
            }
        }

        internal static void Record(string group, string id, string title, float seconds, string detail)
        {
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                using (var file = File.Open(Path.Combine(FlowDirectory, id + ".png"), FileMode.CreateNew))
                {
                    byte[] pixels = shot.EncodeToPNG();
                    file.Write(pixels, 0, pixels.Length);
                }
                File.AppendAllText(Path.Combine(FlowDirectory, "frames.tsv"),
                    $"{++shots}\t{group}\t{id}\t{title}\t{Mathf.RoundToInt(seconds * 1000)}\t{detail}\n", new UTF8Encoding(false));
                Debug.Log($"TURN_FRAME {shots} {id} {detail}");
            }
            finally
            {
                Destroy(shot);
            }
        }

        private IEnumerator Shot(string id, string title, float seconds = .6f)
        {
            VLayout();
            yield return null;
            yield return new WaitForEndOfFrame();
            string detail = battle == null ? $"{run.Phase} / {leaf} / 거래 {run.TransactionId}" :
                $"{battle.Floor}층 / {battle.Turn}턴 / 이동 {battle.Moves} / HP {battle.Hp} / FEVER {battle.Fever}";
            Record(vFixture ? "Branch" : "Play", id, title, seconds, detail);
        }

        private void TapReview(string name)
        {
            var item = vActions.Find(a => a.title == name);
            if (item.invoke == null)
            {
                throw new Exception("No control " + name + " in " + run.Phase + " / " + leaf);
            }
            item.invoke();
        }

        private IEnumerator Start()
        {
            if (FlowDirectory == null || Application.companyName != "RuneRouteDeckQA" ||
                PlayerPrefs.HasKey(VKey + "0") || PlayerPrefs.HasKey(VKey + "1"))
            {
                throw new Exception("Expected new isolated profile");
            }
            yield return Shot("D01_Port", "항구 광장과 규루의 장비", 1.25f);
            // 새 기록의 메인은 설명 카드를 먼저 넘긴다.
            while (vActions.Exists(a => a.title == "안내카드"))
            {
                TapReview("안내카드");
                yield return null;
                yield return null;
            }
            // 흐름 검수는 항해를 보는 것이므로 훈련 섬은 거치지 않는다.
            run.Trained = true;
            TapReview("첫 항해 시작");
            yield return Shot("D02_Tutorial", "첫 출항은 화염 권총으로 시작", 1.25f);
            TapReview("권총을 들고 출항");
            yield return Shot("D03_Enemy", "공격 예고를 확인하고 적을 선택", 1.2f);
            FightSelect(0);
            yield return Shot("D04_Selected", "강조된 물 타일을 맞춰 방어 준비", 1.1f);
            int moves = 0;
            while (battle != null && !battle.Finished && moves < 45)
            {
                if (battle.FeverPrompt)
                {
                    FightStartFever();
                    while (FightAnimating)
                    {
                        yield return null;
                    }
                }
                int a = battle.HintA;
                int b = battle.HintB;
                int sequence = battle.Sequence;
                FightSwap(a, b);
                if (sequence == battle.Sequence)
                {
                    throw new Exception($"Move rejected {a} {b}");
                }
                moves++;
                int part = 0;
                float start = Time.realtimeSinceStartup;
                while (FightAnimating)
                {
                    if (Time.realtimeSinceStartup - start > 16)
                    {
                        throw new Exception("Tutorial timeout");
                    }
                    if (moves < 5 && part < 10)
                    {
                        yield return Shot($"D05_{moves}_{++part}", $"{moves}번째 교환  ·  " +
                            (moves == 1 ? "방어도와 예상 피해" : moves == 2 ? "바람으로 장전" :
                             moves == 3 ? "세 번째 수와 적 행동" : "다음 턴 공격"), .14f);
                        yield return new WaitForSecondsRealtime(.063f);
                    }
                    else
                    {
                        yield return null;
                    }
                }
                if (battle != null && !battle.Finished && moves < 6)
                {
                    yield return Shot("D06_Move" + moves, moves == 1 ? "다음 교환은 바람 타일" :
                        moves == 2 ? "무기별 장전 결과 확인" : "다시 내 차례", .8f);
                }
                if (moves == 2 && battle != null)
                {
                    string state = JsonUtility.ToJson(battle);
                    SaveGame();
                    Restore();
                    if (battle == null || state != JsonUtility.ToJson(battle))
                    {
                        throw new Exception("Unity battle serialization mismatch");
                    }
                    Go(Leaf.Continue);
                    yield return Shot("H12_Resume", "확정한 두 수를 저장한 뒤 재접속", 1.2f);
                    TapReview("이전 지도 보기");
                    yield return Shot("H12_Map", "이전 지도에서 저장한 전투로 복귀 가능", .9f);
                    Go(Leaf.Continue);
                    Restore();
                    if (battle == null || state != JsonUtility.ToJson(battle))
                    {
                        throw new Exception("Resume lost battle");
                    }
                    Go();
                    yield return Shot("H12_Accept", "같은 타일 판과 잔탄, 이동 횟수로 복귀", 1);
                }
                yield return null;
            }
            yield return Shot("D07_Win", "첫 승리  ·  활 또는 샷건을 선택", 1.2f);
            if (run.Phase != VoyagePhase.FirstChoice)
            {
                throw new Exception("Tutorial expected reward, got " + run.Phase);
            }
            TapReview("무기0");
            yield return Shot("D08_Shotgun", "물 샷건을 고른 상태", .7f);
            TapReview("무기10");
            yield return Shot("D09_Bow", "바람 활 선택", .8f);
            TapReview("활 장착 확정");
            yield return Shot("D10_Equipped", "두 번째 무기 장착과 영구 등록", 1.25f);
            TapReview("전투 보상 확인");
            yield return Shot("D11_Reward", "승리 보상 확인", 1.1f);
            TapReview("묶음0");
            yield return Shot("D11_Selected", "보상 묶음 선택 표시", .8f);
            TapReview("선택한 묶음 확정");
            yield return Shot("D11_Payout", "지급 결과 확인", 1);
            TapReview("확인하고 항로로");
            yield return Shot("D12_Map","첫 전투 완료  ·  분기 항로 선택", 1.25f);
            if (!run.TutorialDone || run.Phase != VoyagePhase.Map || !run.IsValid())
            {
                throw new Exception("First voyage incomplete");
            }
            SaveGame();
            Restore();
            if (!run.TutorialDone || run.CompletedFloor != 1 || run.Weapons.Count < 2)
            {
                throw new Exception("Map restore failed");
            }
            yield return BattleTour();
            yield return PortTour();
            Go(Leaf.Continue);
            yield return Shot("D13_Pause", "항해 중단과 이어하기, 정산은 별도 선택", 1.1f);
            TapReview("항해 종료 후 정산");
            yield return Shot("D14_Quote", "정산 전 잔액과 환산 예정액 확인", 1);
            TapReview("정산 확정");
            yield return Shot("D15_Receipt", "항해 재화 정리와 영구 보석 정산", 1.2f);
            int coins = run.Coins;
            Restore();
            if (run.Coins != coins || run.Settle(false) || run.Phase != VoyagePhase.Result)
            {
                throw new Exception("Settlement replay");
            }
            TapReview("항구로 돌아가기");
            yield return Shot("D16_Return", "항구 복귀  ·  다음 출항은 컬렉션에서", 1);
            TapReview("출항 준비");
            yield return Shot("D17_Collection", "등록된 권총과 활로 다음 항해 준비", 1.1f);
            Debug.Log($"TURN_FLOW_OK shots={shots} swaps={moves} size={Screen.width}x{Screen.height} restore=true settlement=true");
            Application.Quit(0);
        }
    }
}
#endif
