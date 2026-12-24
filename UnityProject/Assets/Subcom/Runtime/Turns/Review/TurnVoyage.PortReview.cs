#if TURN_FLOW_REVIEW && UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using Subcom.Realtime;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        // 검수용 분기 장면이다. 첫 출항 실플레이와 별개로 준비한 장비·수집·4층 완료 상태를 쓴다.
        private IEnumerator PortTour()
        {
            Voyage before = run;
            TurnBattle prior = battle;
            bool wasPaused = paused;
            bool wasPreview = vMapPreview;
            Leaf savedPage = leaf;
            int savedWeapon = vWeapon;
            int savedElement = vElement;
            int savedDifficulty = vDifficulty;
            int savedOption = vOption;
            int savedPack = vPack;
            vFixture = true;
            try
            {
                yield return TourBranches();
            }
            finally
            {
                run = before;
                battle = prior;
                paused = wasPaused;
                vMapPreview = wasPreview;
                vFixture = false;
                vWeapon = savedWeapon;
                vElement = savedElement;
                vDifficulty = savedDifficulty;
                vOption = savedOption;
                vPack = savedPack;
                Go(savedPage);
            }
        }

        private IEnumerator TourBranches()
        {
            battle = null;
            paused = false;
            vMapPreview = false;
            run = new Voyage
            {
                TutorialDone = true,
                UnlockedDifficulty = 2,
                Coins = 27,
                Materials = 150,
                RandomState = 1,
                Levels = new[] { 24, 7, 4 }
            };
            run.Inventory.Add(ReviewOutfit(0, 4, 0, 2, 3));
            run.Inventory.Add(ReviewOutfit(1, 3, 1, 2));
            run.Inventory.Add(ReviewOutfit(2, 2, 0, 3));
            run.Inventory.Add(ReviewOutfit(0, 1, 1));
            RequirePort(run.Equip(0) && run.Equip(1) && run.Equip(2));
            Go();
            yield return Shot("H02_Harbor", "항구 광장 · 전설 방어구");
            yield return TourOutfit();
            yield return TourCollection();
            yield return TourCamp();
            yield return TourStore();
            yield return TourReward();
        }

        private static Outfit ReviewOutfit(int slot, int grade, params int[] options)
        {
            return new Outfit { Slot = slot, Grade = grade, Options = options, Locked = new bool[options.Length] };
        }

        private void RequirePort(bool result, Leaf page = Leaf.Main)
        {
            if (!result || !run.IsValid())
            {
                throw new InvalidOperationException($"항해 검수 중단 · {run.Floor}층 {run.Phase} · 처리 {run.TransactionId}");
            }
            vOption = 0;
            Go(page);
        }

        private IEnumerator TourOutfit()
        {
            vSlot = 0;
            Go(Leaf.Outfit);
            yield return Shot("H05_Armor", "내 장비 · 세 슬롯과 고유 능력");
            Go(Leaf.ConfirmGear);
            yield return Shot("H05_Confirm", "슬롯 강화 · 비용과 성공 확률");
            RequirePort(run.Enhance(0) && run.Levels[0] == 25);
            Go(Leaf.Outfit);
            yield return Shot("H05_Max", "전설 방어구 · 최대 강화");
            RequirePort(run.ToggleOption(0, 0), Leaf.Outfit);
            yield return Shot("H05_Lock", "옵션 잠금 · 재설정 비용");
            RequirePort(run.Reroll(0) && run.Inventory[0].Options[0] == 0, Leaf.Outfit);
            yield return Shot("H05_Reroll", "잠근 옵션 유지 · 나머지 옵션 재설정");
            Go(Leaf.Locker);
            yield return Shot("H05_Locker", "장비 보관함 · 등급별 옵션");
            vShelf = 3;
            Go(Leaf.Recycle);
            yield return Shot("H05_Recycle", "분해 확인 · 강화 재료");
            RequirePort(run.Dismantle(vShelf) && run.Levels[0] == 25);
        }

        private IEnumerator TourCollection()
        {
            // 마지막 조합 하나만 미등록인 권총을 준비하고, 실제 조각 추첨으로 완성한다.
            vWeapon = 14;
            vElement = (int)Element.Fire;
            vTransfer = 10;
            run.Shards[2] = 15;
            for (int code = 2; code < 36; code += 12)
            {
                run.Direct[code] = true;
                for (int element = 0; element < 5; element++)
                {
                    run.Registered[code * 5 + element] = code != vWeapon || element != (int)Element.Wind;
                }
            }
            Go(Leaf.Collection);
            yield return Shot("H02_Insufficient", "등록 무기 · 출항 비용 부족");
            vElement = (int)Element.Wind;
            yield return Shot("H02_Locked", "미등록 속성 · 조각으로 해금");
            RequirePort(run.Unlock(vWeapon) && run.Complete(2), Leaf.Collection);
            yield return Shot("H02_Full", "수집 완료 · 출항 비용 할인");
            RequirePort(run.Exchange(2) && run.Exchange(2), Leaf.Collection);
            yield return Shot("H02_Exchange", "잔여 조각 교환 · 보석 획득");
            vDifficulty = 1;
            Go(Leaf.Difficulty);
            yield return Shot("H03_Difficulty", "출항 준비 · 잠긴 난이도");
            RequirePort(run.Start(1219, vDifficulty, vWeapon, (Element)vElement));
        }

        private IEnumerator TourCamp()
        {
            run.Floor = 4;
            run.Reached = 4;
            run.CompletedFloor = 4;
            run.Hp = 37;
            run.Fever = 118;
            run.Gold = 675;
            run.Relics.AddRange(new[] { 0, 1, 2, 3, 5, 8, 9, 14 });
            run.RelicHistory.AddRange(run.Relics);
            run.Potions = new[] { 0, 1, 2, 3, 4 };
            foreach (int code in new[] { 10, 0, 7, 16, 11 })
            {
                Element element = (Element)(code % 5);
                run.Direct[code] = true;
                run.Registered[code * 5 + (int)element] = true;
                run.Weapons.Add(new VoyageWeapon { Code = code, Element = element });
            }
            run.Routes = new[] { StopKind.Normal, StopKind.Rest, StopKind.Special };
            Go();
            vOption = 2;
            yield return Shot("H03_Special", "특수 전투 · 주요 보상 공개");
            Go(Leaf.Relics);
            yield return Shot("H06_Relics", "보유 유물 · 등급과 소모 효과");
            vScroll = 380;
            yield return Shot("H06_Scroll", "보유 유물 · 아래 목록");
            vOption = 1;
            Go();
            RequirePort(run.Enter(vOption));
            yield return Shot("H04_Rest", "휴식 · 도착 즉시 회복");
            Go(Leaf.Supplies);
            yield return Shot("H04_Supplies", "휴식 중 체력 포션 사용 가능");
            RequirePort(run.UsePotion(0) && run.Rest(true));
            // 촬영은 종류가 하나뿐인 이전 규칙의 화물 이벤트로 고정한다.
            run.ChartRule = 2;
            run.Routes = new[] { StopKind.Normal, StopKind.Event, StopKind.Elite };
            Go();
            RequirePort(run.Enter(1));
            yield return Shot("H04_Event", "이벤트 · 체력과 골드 교환");
            RequirePort(run.EventChoice(true));
            Tell($"HP -{run.EventCost}    골드 +50");
            run.Routes = new[] { StopKind.Normal, StopKind.Shop, StopKind.Rest };
            yield return Shot("H04_Result", "이벤트 결과 · 체력 차감과 골드 획득");
        }

        private IEnumerator TourStore()
        {
            RequirePort(run.Enter(1));
            vOption = 0;
            Go();
            yield return Shot("H07_Stock", "여우 상점 · 판매 상품 열 칸");
            VOpenInfo(run.Stock[0], 0);
            yield return Shot("H07_Detail", "상품 상세 · 등록과 가격");
            Go();
            RequirePort(run.Buy(0) && run.Phase == VoyagePhase.Claim);
            vArmed = 3;
            yield return Shot("H10_Weapon", "무기 여섯 칸 · 교체 또는 포기");
            RequirePort(run.Accept(3) && run.Buy(2));
            yield return Shot("H10_Outfit", "영구 장비 · 즉시 착용 또는 보관");
            RequirePort(run.Accept(1) && run.Buy(4) && run.Buy(5));
            yield return Shot("H10_Flask", "포션 다섯 칸 · 교체 또는 포기");
            RequirePort(run.Decline());
            for (int i = 0; i < run.Stock.Count; i++)
            {
                if (!run.Stock[i].Sold)
                {
                    RequirePort(run.LockStock(i));
                }
            }
            yield return Shot("H07_Locks", "잠금과 품절 · 갱신 불가");
            vCarried.Clear();
            RequirePort(run.LeaveShop() && run.Phase == VoyagePhase.Carry);
            yield return Shot("H08_Carry", "이월 상품 선택 · 최대 세 개");
            vCarried.AddRange(new[] { 1, 3, 5 });
            yield return Shot("H08_Three", "이월 상품 세 개 선택");
            RequirePort(run.ConfirmCarry(vCarried.ToArray()));
            vCarried.Clear();
            run.Routes = new[] { StopKind.Normal, StopKind.Shop, StopKind.Special };
            RequirePort(run.Enter(1) && run.Stock[6].Carried);
            yield return Shot("H08_Next", "다음 상점 · 보장 여섯 칸과 이월 상품");
            RequirePort(run.LeaveShop() && run.Carried.Count == 0);
        }

        private IEnumerator TourReward()
        {
            run.Routes = new[] { StopKind.Normal, StopKind.Elite, StopKind.Special };
            RequirePort(run.Enter(1) && run.Win());
            vPack = 0;
            Go();
            yield return Shot("H09_Initial", "정예전 승리 · 최초 보상 묶음");
            int cancelled = run.BeginAd();
            RequirePort(cancelled != 0, Leaf.Ad);
            yield return Shot("H09_Ad", "광고 재추첨 · 시험 모드");
            RequirePort(run.FinishAd(cancelled, false) && run.Ads[0] == 3);
            Tell("취소 · 횟수 유지");
            yield return Shot("H09_Cancel", "광고 취소 · 횟수 유지");
            for (int i = 1; i <= 3; i++)
            {
                RequirePort(run.FinishAd(run.BeginAd(), true));
                vPack = i;
                yield return Shot("H09_Pack_" + i, $"보상 {i + 1}묶음 · 광고 {3 - i}회 남음");
            }
            vPack = 0;
            RequirePort(run.SelectPack(vPack) && run.Phase == VoyagePhase.Relic);
            vRelic = 1;
            yield return Shot("H09_Relic", "최초 묶음 확정 · 유물 하나 선택");
            RequirePort(run.ChooseRelic(vRelic));
            vRelic = -1;
            while (run.Phase == VoyagePhase.Claim)
            {
                RequirePort(run.Accept(1));
            }
            Go();
            vOption = 0;
            // 보스 앞 휴식을 지난 뒤의 지도를 촬영한다. 컷 ID와 수는 그대로다.
            RequirePort(run.Enter(0) && run.Stop == StopKind.Rest && run.Rest(false));
            yield return Shot("H03_Boss", "10층 보스 진입 전 지도");
            RequirePort(run.Enter(0) && run.Stop == StopKind.Boss && run.Settle(true));
            yield return Shot("H11_Defeat", "패배 정산 · 남은 골드 일부 환산");
        }
    }
}
#endif
