using Subcom.Realtime;
using UnityEngine;

namespace Subcom.Turns
{
    // 이벤트 칸의 화면. 효과와 막는 조건은 Voyage.Events.cs가 정한다.
    public sealed partial class TurnVoyage
    {
        private void VHappening()
        {
            StopEvent kind = run.Happening;
            int line = (int)kind;
            VPic(VSky(run.Floor), 0, 96, 600, 617, ScaleMode.ScaleAndCrop);
            VHeader($"{VFloorName}  ·  {StoryBook.Line("event.title", line)}");
            VStatus(127);
            StoryTip? tip = VTip();
            if (tip.HasValue)
            {
                VTipPanel(tip.Value, 19, 199, 562, 90);
            }
            // 이벤트별 그림(기획서 A-10)이 오기 전까지 있는 그림을 쓴다.
            VPic(VEventArt(kind), 163, 295, 274, 258);
            VP(19, 575, 562, 251, VInk, VGold);
            VT(37, 589, 526, 56, StoryBook.Line("event.text", line), 27, VGold);
            VT(39, 647, 522, 84, VEventTerms(kind), 23);
            string block = run.EventBlock(vArmed);
            VT(39, 742, 522, 66, block ?? "지나치면 현재 상태를 유지합니다.", 21, block == null ? VMute : VRed);
            if (kind == StopEvent.Smith)
            {
                VWeaponBar(842, "정비", i => vArmed = vArmed == i ? -1 : i, run.CanTune);
            }
            VB(24, 950, 552, 84, "지나치기", () => Done(run.EventChoice(false), StoryBook.Line("event.pass")));
            VFoot(StoryBook.Line("event.action", line), VAcceptEvent, block == null);
        }

        private Texture VEventArt(StopEvent kind) => kind switch
        {
            StopEvent.Altar => VI("Fire"),
            StopEvent.Smith => vRun.Engineer,
            StopEvent.Sailor => VI(VFlasks[0]),
            StopEvent.Storm => VI("Lightning"),
            StopEvent.WarmCloud => vRun.Campfire[0],
            _ => vRun.Treasure
        };

        private string VEventTerms(StopEvent kind) => kind switch
        {
            StopEvent.Altar => $"얻음   FEVER +{Voyage.AltarFever}\n잃음   다음 전투 첫 턴 이동 -1",
            StopEvent.Smith => $"얻음   무기 하나의 스킬 요구량 -1 (이번 항해)\n잃음   골드 {Voyage.SmithCost}  ·  무기마다 한 번",
            StopEvent.Cloud => $"얻음   일반~희귀 유물 1개\n잃음   다음 전투 적 HP +{Voyage.CloudHp}%",
            StopEvent.Sailor => $"얻음   다음 상점 할인 {Voyage.SailorDiscount}%\n잃음   체력 포션 1개",
            StopEvent.Storm => $"얻음   보석 {Voyage.EventCoins} (바로 지급)\n잃음   HP {run.EventCost}",
            StopEvent.WarmCloud => $"얻음   HP +{run.EventHeal} (최대 HP의 {Voyage.WarmHeal}%까지)\n잃음   FEVER {Voyage.WarmFever}",
            _ => $"얻음   골드 {Voyage.EventGold}\n잃음   HP {run.EventCost}"
        };

        private void VAcceptEvent()
        {
            StopEvent kind = run.Happening;
            int cost = run.EventCost;
            int heal = run.EventHeal;
            int weapon = vArmed;
            if (!run.EventChoice(true, weapon))
            {
                Done(false);
                return;
            }
            Done(true, kind switch
            {
                StopEvent.Altar => $"FEVER {run.Fever}/150    다음 전투 첫 턴 이동 -1",
                StopEvent.Smith => $"{Gear.Names[run.Weapons[weapon].Code]}  ·  스킬 요구량 -1",
                StopEvent.Cloud => $"유물 획득  ·  {Voyage.RelicNames[run.Relics[run.Relics.Count - 1]]}",
                StopEvent.Sailor => $"다음 상점 할인 {run.ShopDeal}%",
                StopEvent.Storm => $"HP -{cost}    보석 +{Voyage.EventCoins}",
                StopEvent.WarmCloud => $"HP +{heal}    FEVER -{Voyage.WarmFever}",
                _ => $"HP -{cost}    골드 +{Voyage.EventGold}"
            });
        }
    }
}
