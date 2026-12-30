using System;
using UnityEngine;

namespace Subcom.Turns
{
    /// <summary>첫 항해에서 다음에 누를 곳을 화살표로 알리고, 그곳을 누를 때까지 다른 버튼을 막는다. 전투 안은 FightGuide가 맡는다.</summary>
    public sealed partial class TurnVoyage
    {
        /// <summary>한 단계. 새 단계는 아래 표에 한 줄을 더하고 VGuideNow에서 고른다.</summary>
        private sealed class GuideStep
        {
            // StoryBook 열쇠. 없으면 문구 칸을 그리지 않는다.
            public readonly string Key;
            // 누를 버튼의 이름. vActions에 등록한 이름과 같아야 한다.
            public readonly Predicate<string> Target;
            // 참이면 누를 곳만 밝게 두고 나머지 입력을 모두 막는다.
            // 거짓이면 고른 것을 바꿀 수 있게 막지 않는다. 이때도 진행은 누를 곳으로만 된다.
            public readonly bool Locks;

            public GuideStep(string key, bool locks, Predicate<string> target)
            {
                Key = key;
                Locks = locks;
                Target = target;
            }
        }

        private static readonly Color GuideShade = new(0, .02f, .08f, .66f);
        private static readonly GuideStep GuideCard = new(null, true,
            t => t == "안내카드" || t.StartsWith("다음 ", StringComparison.Ordinal));
        private static readonly GuideStep GuideStart = new("guide.start", true, t => t == "첫 항해 시작");
        // 문구가 '첫 항해 시작'을 가리키므로 이어 하는 훈련은 화살표만 붙이고 막지 않는다.
        private static readonly GuideStep GuideResume = new(null, false, t => t == "훈련 이어하기");
        private static readonly GuideStep GuideDepart =new(null, false, t => t == "권총을 들고 출항");
        private static readonly GuideStep GuidePick = new("guide.pick", true, t => t.StartsWith("무기", StringComparison.Ordinal));
        private static readonly GuideStep GuideEquip = new(null, false, t => t.EndsWith(" 장착 확정", StringComparison.Ordinal));
        private static readonly GuideStep GuideEquipped = new(null, false, t => t == "전투 보상 확인");
        private static readonly GuideStep GuidePack = new("guide.pack", true, t => t.StartsWith("묶음", StringComparison.Ordinal));
        private static readonly GuideStep GuideTake = new(null, false, t => t == "선택한 묶음 확정");
        private static readonly GuideStep GuidePayout = new(null, false, t => t == "확인하고 항로로");
        private static readonly GuideStep GuideRoute = new("guide.route", true, t => t.StartsWith("길", StringComparison.Ordinal));
        private static readonly GuideStep GuideEnter = new(null, false, t => t.EndsWith(" 진입", StringComparison.Ordinal));

        // 이번 프레임에 그리는 단계. 입력 쪽은 VGuideNow를 직접 부른다.
        private GuideStep vGuide;
        // 정보 팝업 아래의 화면을 그리는 중이다.
        private bool vBehind;
        // 첫 지도에서 길을 눌렀는지. 화면을 옮기면 다시 안내한다.
        private bool vRouteTapped;

        // 딤에 가린 버튼은 같은 자리를 눌러도 눌린 모양으로 그리지 않는다.
        private bool VReachable(string title) => !vBehind && (vGuide == null || !vGuide.Locks || vGuide.Target(title));

        // 첫 보상부터 첫 항로 진입까지. 지도 안내를 본 기록이면 다시 안내하지 않는다.
        private bool FirstTrip => run.TutorialDone && run.Active && run.Floor == 1 && run.CompletedFloor == 1 &&
            !run.Seen(StoryTip.Map);

        private GuideStep VGuideNow()
        {
            if (vCover || vInfo != null || vAskResume || VNoticeOpen || vReadOnly || battle != null)
            {
                return null;
            }
            switch (leaf)
            {
                case Leaf.Tutorial:
                    return GuideDepart;
                case Leaf.AfterFirst:
                    return GuideEquipped;
                case Leaf.Payout:
                    return FirstTrip ? GuidePayout : null;
                case Leaf.Main:
                    return VMainGuide();
                default:
                    return null;
            }
        }

        private GuideStep VMainGuide()
        {
            switch (run.Phase)
            {
                case VoyagePhase.Port when !run.TutorialDone:
                    return PortCardOpen ? GuideCard : TrainingSaved ? GuideResume : GuideStart;
                case VoyagePhase.FirstChoice:
                    return vChoice < 0 ? GuidePick : GuideEquip;
                case VoyagePhase.Reward when FirstTrip:
                    return vPack < 0 ? GuidePack : GuideTake;
                case VoyagePhase.Map when FirstTrip && !vMapPreview:
                    return vRouteTapped ? GuideEnter : GuideRoute;
                default:
                    return null;
            }
        }

        // 화면을 다 그린 뒤에 부른다. 여기서 남긴 동작만 누를 수 있다.
        private void VDrawGuide()
        {
            if (vGuide == null)
            {
                return;
            }
            if (vGuide == GuideCard)
            {
                VPortCard();
                return;
            }
            var spots = vActions.FindAll(a => vGuide.Target(a.title));
            // 누를 곳이 화면에 없으면 막지 않는다. 막으면 진행할 방법이 없어진다.
            if (spots.Count == 0)
            {
                return;
            }
            Rect all = spots[0].area;
            foreach (var spot in spots)
            {
                all = Rect.MinMaxRect(Mathf.Min(all.xMin, spot.area.xMin), Mathf.Min(all.yMin, spot.area.yMin),
                    Mathf.Max(all.xMax, spot.area.xMax), Mathf.Max(all.yMax, spot.area.yMax));
            }
            if (!vGuide.Locks)
            {
                GuideMark(all);
                return;
            }
            vActions.RemoveAll(a => !vGuide.Target(a.title));
            GuideDim(all, 1200);
            foreach (var spot in spots)
            {
                GuideRim(spot.area);
            }
            GuidePanel(all, all.yMax < 700, StoryBook.Line(vGuide.Key), StoryBook.Line(vGuide.Key, 1), null);
        }

        // 밝게 둘 자리만 빼고 네 조각으로 어둡게 한다.
        private static void GuideDim(Rect spot, float height)
        {
            VC(0, 0, 600, spot.y, GuideShade);
            VC(0, spot.yMax, 600, height - spot.yMax, GuideShade);
            VC(0, spot.y, spot.x, spot.height, GuideShade);
            VC(spot.xMax, spot.y, 600 - spot.xMax, spot.height, GuideShade);
        }

        private float GuideWave => fightCalm ? 1 : .5f + .5f * Mathf.Sin(vClock * 5);

        private void GuideRim(Rect area)
        {
            Color tint = VGold;
            tint.a = .6f + .4f * GuideWave;
            FightRim(area, 5, tint);
        }

        // 누를 곳을 가리키는 화살표와 문구 두 줄.
        private void GuidePanel(Rect spot, bool below, string speech, string order, string count)
        {
            float bob = 6 * GuideWave;
            float x = Mathf.Clamp(spot.center.x, 40, 560);
            float y = below ? spot.yMax + 46 : spot.y - 46 - 100;
            VP(18, y, 564, 100, VInk, VGold);
            VT(30, y + 5, count == null ? 540 : 470, 40, VSpoken("speaker.gyuru", speech), 24, VGold);
            VT(30, y + 48, 540, 46, order, 27, VWhite);
            if (count != null)
            {
                VT(505, y + 5, 66, 40, count, 21, VMint);
            }
            GuideArrow(new Vector2(x, below ? spot.yMax + 6 + bob : spot.y - 6 - bob), below ? Vector2.down : Vector2.up);
        }

        // 문구가 이미 있는 화면에서는 버튼 안 양쪽에 화살표만 붙인다.
        private void GuideMark(Rect button)
        {
            float bob = 6 * GuideWave;
            GuideRim(button);
            // 좁은 버튼은 안쪽 화살표가 글자를 덮으므로 위에서 하나만 가리킨다.
            if (button.width < 400)
            {
                GuideArrow(new Vector2(button.center.x, button.y - 2 - bob), Vector2.up, VRed);
                return;
            }
            GuideArrow(new Vector2(button.x + 38 + bob, button.center.y), Vector2.right, VRed);
            GuideArrow(new Vector2(button.xMax - 38 - bob, button.center.y), Vector2.left, VRed);
        }

        // point가 화살촉 끝이다. 화면 좌표이므로 Vector2.up은 화면 아래쪽을 가리킨다.
        private static void GuideArrow(Vector2 point, Vector2 along, Color? tint = null)
        {
            // 좁은 띠를 겹쳐 그린다. 띠 사이가 벌어지면 화면 배율에 따라 줄무늬가 보인다.
            for (int pass = 0; pass < 2; pass++)
            {
                Color color = pass == 0 ? VInk : tint ?? VGold;
                float pad = pass == 0 ? 3 : 0;
                for (int i = 0; i < 32; i++)
                {
                    float half = (i < 17 ? i + 1 : 6) + pad;
                    Vector2 center = point - along * (i + 1);
                    Vector2 size = along.x == 0 ? new Vector2(half * 2, 3 + pad * 2) : new Vector2(3 + pad * 2, half * 2);
                    VC(center.x - size.x / 2, center.y - size.y / 2, size.x, size.y, color);
                }
            }
        }
    }
}
