using System;
using Subcom.Realtime;
using UnityEngine;

namespace Subcom
{
    public sealed partial class PrototypeRunner
    {
        private void DrawResult()
        {
            bool lost = page == Page.Defeat;
            bool boss = lastNode == NodeKind.Boss;
            string title = lost ? "패배  ·  회차 종료" : "승리";
            if (!lost && boss)
            {
                title = lastStage % 50 == 0 ? "대왕보스 격파" : "중간보스 격파";
            }
            int theme = (int)run.Element;
            for (int layer = 0; layer < 3; layer++)
            {
                Picture(battleArt.Scenery[theme * 3 + layer], 0, 0, 600, 436, ScaleMode.ScaleAndCrop);
            }
            Color accent = lost ? Coral : Gold;
            Box(0, 0, 600, 436, new Color32(6, 19, 38, 118), 0);
            TintedPicture(uiArt.FadeTop, 0, 0, 600, 120, Ink, ScaleMode.StretchToFill);
            TintedPicture(uiArt.Veil, 0, 235, 600, 201, Ink, ScaleMode.StretchToFill);
            TintedPicture(battleArt.Compass, 121, 43, 358, 358, new Color(accent.r, accent.g, accent.b, .65f));
            Medallion(300, 222, 270, new Color32(13, 32, 58, 215), accent);
            Picture(lost ? battleArt.Defeat : battleArt.Victory, 188, 110, 224, 224);
            Center(9, $"{lastStage}단계   ·   {Modes[run.Difficulty]}", 26);
            Center(391, title, 44, accent);
            Divider(93, 456, 414);
            Center(477, $"처치 {run.Kills}마리    ·    {(int)run.Seconds / 60}분 {(int)run.Seconds % 60}초", 25, Faint);
            if (!lost && boss && run.FirstVoyage && lastStage == 10 && profile.PriceResponse == 0)
            {
                DrawRouteSurvey();
                return;
            }
            ArtPanel(24, 554, 552, 252);
            Picture(battleArt.Coin, 57, 587, 54, 54);
            if (lost)
            {
                Text(120, 586, 415, 56, $"이월 골드   +{run.CarryGold} G", 32, Gold, true);
                int used = Array.FindAll(run.Used, value => value).Length;
                Center(659, run.HasClearedStage ? $"사용 무기 {used}종   ·   컬렉션 횟수 +1" : "첫 승리 전에는 사용 횟수가 쌓이지 않습니다", 23);
                if (run.FirstChoice == 2)
                {
                    Center(726, $"관통 발동 {run.PierceUses}회    ·    방어로 막은 공격 {run.GuardUses}회", 23, Aqua);
                }
                else
                {
                    Center(726, run.FirstVoyage ? "다시 도전하면 1층부터 시작합니다" : "다음 회차는 룰렛부터 다시 시작합니다", 22, Faint);
                }
            }
            else
            {
                Text(120, 586, 415, 56, $"골드 +{lastReward} G   ·   보유 {run.Gold} G", 31, Gold, true);
                Center(659, $"체력  {run.Hp:0.#} / {run.MaxHp:0.#}", 27);
                Center(729, boss ? "체력을 회복하고 다음 구간을 저장했습니다" : "진행 상황을 저장했습니다", 22, Aqua);
            }
            if (notice.Length > 0)
            {
                Center(818, notice, 22, Coral);
            }
            else if (run.FirstChoice == 2)
            {
                int code = (int)run.ChosenWeapon;
                Center(818, $"{Gear.Names[code]}   ·   {UnlockLabel(code)}", 23, Gold);
            }
            bool comparison = !lost && run.FirstVoyage && lastStage == 2;
            string primary = comparison ? "계속" : "다음 스테이지로";
            if (lost)
            {
                primary = run.FirstVoyage ? "첫 항해 재도전" : "룰렛으로";
                if (run.FirstChoice == 2)
                {
                    primary = "다른 무기로 재도전";
                }
            }
            if (Button(39, 893, 522, 95, primary, Gold))
            {
                if (lost && run.FirstVoyage)
                {
                    StartFirstVoyage();
                }
                else if (lost)
                {
                    run = null;
                    page = Page.Difficulty;
                }
                else
                {
                    page = Page.Map;
                }
                return;
            }
            if (Button(39, 1021, 522, 91, comparison ? "여기까지 저장" : "메인으로"))
            {
                RestartGame();
            }
        }

        private void DrawRouteSurvey()
        {
            Center(534, $"골드 +{lastReward} G   ·   11층부터 이어하기 가능", 24, Gold);
            ArtPanel(24, 608, 552, 329);
            Center(626, "다음 항로   ·   선택 설문", 29, Aqua);
            Center(685, "전체 항로를 4,900원에 한 번에 연다면?", 25);
            Center(738, "결제 없이 이 기기에만 응답을 저장합니다", 21, Faint);
            if (Button(44, 815, 248, 82, "구매 의향 있음", Aqua, true, 23))
            {
                AnswerRouteSurvey(1);
                return;
            }
            if (Button(308, 815, 248, 82, "구매 의향 없음", Aqua, true, 23))
            {
                AnswerRouteSurvey(2);
                return;
            }
            if (Button(39, 962, 522, 91, "건너뛰고 계속", Gold))
            {
                AnswerRouteSurvey(3);
            }
            else if (Button(39, 1071, 522, 81, "메인으로"))
            {
                AnswerRouteSurvey(3);
                RestartGame();
            }
        }

        // 응답은 선택 사항입니다. 저장 실패도 이미 완료한 구간의 진행을 막지 않습니다.
        private void AnswerRouteSurvey(int answer)
        {
            if (savePending || page != Page.Victory || lastNode != NodeKind.Boss || lastStage != 10 ||
                !run.FirstVoyage || profile.PriceResponse != 0 || answer < 1 || answer > 3)
            {
                return;
            }
            profile.PriceResponse = answer;
            if (!SaveProfile())
            {
                profile.PriceResponse = 0;
                notice = "설문 응답을 저장하지 못했습니다";
            }
            else
            {
                ObserveVoyage($"price_response answer={answer}");
            }
            page = Page.Map;
        }

        private void ExitWarning()
        {
            if (profile.CanResume)
            {
                Center(437, "마치지 않은 단계의 진행은 사라집니다", 24);
                Center(498, "이어하기는 마지막 저장 지점부터 시작합니다", 23, Faint);
            }
            else
            {
                Center(437, "첫 단계를 마치기 전입니다", 25);
                Center(498, "나가면 회차가 끝나며 이어할 수 없습니다", 23, Coral);
            }
        }

        private void DrawDialogEmblem()
        {
            Texture2D icon = art.Icons[6];
            Color color = Gold;
            switch (page)
            {
                case Page.Gems:
                    icon = uiArt.Gem;
                    color = Aqua;
                    break;
                case Page.Ad:
                    icon = battleArt.Resume;
                    break;
                case Page.Exit:
                    icon = uiArt.HomeIcon;
                    break;
                case Page.Replace:
                    icon = art.Icons[12];
                    color = Color.white;
                    break;
            }
            Medallion(300, 255, 130, Ink, Gold);
            TintedPicture(icon, 260, 215, 80, 80, color);
        }

        private void DrawDialog()
        {
            Picture(art?.Map, 0, 0, 600, 1200, ScaleMode.ScaleAndCrop);
            Box(0, 0, 600, 1200, new Color(.03f, .07f, .12f, .76f), 0);
            TintedPicture(battleArt.Compass, 160, 115, 280, 280, new Color32(255, 226, 170, 123));
            Slice(uiArt.Modal, 19, 267, 562, 650);
            DrawDialogEmblem();
            Divider(80, 397, 440);
            string accept = "확인";
            string cancel = "취소";
            switch (page)
            {
                case Page.Menu:
                    Center(333, "메뉴", 38, Gold);
                    Center(456, "단계를 마치면 진행 상황이 저장됩니다", 23);
                    accept = "계속하기";
                    cancel = "메인으로";
                    break;
                case Page.Exit:
                    Center(333, "메인으로 나갈까요?", 35, Gold);
                    ExitWarning();
                    accept = "나가기";
                    break;
                case Page.Replace:
                    Center(333, "새 회차를 시작할까요?", 34, Gold);
                    Center(440, "저장된 회차를 포기하고 정산합니다", 24);
                    Center(500, "기존 회차는 다시 이어할 수 없습니다", 23, Coral);
                    accept = "포기하고 새로 시작";
                    break;
                case Page.Gems:
                    Center(333, "보석 모의 충전", 35, Aqua);
                    Center(438, "시험용 보석 1,000개를 추가합니다", 24);
                    Center(500, "실제 결제는 발생하지 않습니다", 23, Faint);
                    accept = "시험용 충전";
                    break;
                case Page.Ad:
                    Center(333, refreshing ? "상품 갱신" : "무료 획득", 36, Gold);
                    Center(433, ItemName(run.Market.Stock[offerIndex]), 27);
                    Center(504, "실제 광고 없이 시청 완료를 시험합니다", 22, Faint);
                    accept = "모의 시청 완료";
                    break;
            }

            if (Button(56, 609, 488, 95, accept, Gold))
            {
                AcceptDialog();
            }
            else if (Button(56, 742, 488, 95, cancel))
            {
                switch (page)
                {
                    case Page.Replace: page = Page.Home; break;
                    case Page.Menu: ConfirmExit(); break;
                    case Page.Gems: page = gemReturn; break;
                    case Page.Ad: page = Page.Shop; break;
                    default: page = previous; break;
                }
            }
        }

        private void AcceptDialog()
        {
            switch (page)
            {
                case Page.Menu:
                    page = previous;
                    break;
                case Page.Exit:
                    LeaveRun();
                    break;
                case Page.Replace:
                    ReplaceRun();
                    break;
                case Page.Gems:
                    profile.Gems = (int)Math.Min(int.MaxValue, profile.Gems + 1000L);
                    SaveProfile();
                    notice = "";
                    page = gemReturn;
                    break;
                case Page.Ad:
                    bool success = refreshing ? run.Market.Refresh(offerIndex, true) : run.Market.ClaimFree(offerIndex, true);
                    notice = success ? "모의 시청 보상이 적용됐습니다" : "보상 조건을 확인하세요";
                    page = Page.Shop;
                    break;
            }
        }
    }
}
