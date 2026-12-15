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
            Box(0, 0, 600, 436, new Color32(6, 19, 38, 174), 0);
            Center(51, $"{lastStage}단계   ·   {Modes[run.Difficulty]}", 26, Faint);
            Picture(lost ? battleArt.Defeat : battleArt.Victory, 178, 110, 244, 244);
            Picture(battleArt.Divider, 93, 428, 414, 30);
            Center(369, title, 44, lost ? Coral : Gold);
            Center(455, $"처치 {run.Kills}마리    ·    {(int)run.Seconds / 60}분 {(int)run.Seconds % 60}초", 25, Faint);
            Box(24, 554, 552, 252, Panel);
            Picture(battleArt.Coin, 45, 588, 46, 46);
            if (lost)
            {
                Center(587, $"이월 골드   +{run.Gold} G", 32, Gold);
                int used = Array.FindAll(run.Used, value => value).Length;
                Center(665, $"사용 무기 {used}종   ·   컬렉션 횟수 +1", 25);
                Center(726, "다음 회차는 룰렛부터 다시 시작합니다", 22, Faint);
            }
            else
            {
                Center(582, $"골드 +{lastReward} G   ·   보유 {run.Gold} G", 31, Gold);
                Center(659, $"체력  {run.Hp:0.#} / {run.MaxHp:0.#}", 27);
                Center(729, boss ? "다음 구간으로 가면 체력이 모두 회복됩니다" : "진행 상황을 저장했습니다", 22, Aqua);
            }
            if (Button(39, 893, 522, 95, lost ? "룰렛으로" : "다음 스테이지로", Gold))
            {
                if (lost)
                {
                    run = null;
                    page = Page.Difficulty;
                }
                else if (boss)
                {
                    CompleteNode();
                }
                else
                {
                    page = Page.Map;
                }
                return;
            }
            if (Button(39, 1021, 522, 91, "메인으로"))
            {
                if (lost)
                {
                    RestartGame();
                }
                else
                {
                    ConfirmExit();
                }
            }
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

        private void DrawDialog()
        {
            Picture(art?.Map, 0, 0, 600, 1200, ScaleMode.ScaleAndCrop);
            Box(0, 0, 600, 1200, new Color(.03f, .07f, .12f, .76f), 0);
            Box(19, 267, 562, 650, Panel, 26);
            Picture(art?.Divider, 80, 393, 440, 32);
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
