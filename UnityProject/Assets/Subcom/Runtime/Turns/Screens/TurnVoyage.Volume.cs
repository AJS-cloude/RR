using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        // 누르는 영역. 그리는 막대는 손잡이 폭만큼 안쪽이다.
        private static readonly Rect VVolumeArea = new Rect(60, 310, 480, 80);
        private const float VKnob = 36;
        private bool vSliding;

        private void VVolumeSlider()
        {
            Color fill = sounds.Muted ? VLine : VMint;
            float left = VVolumeArea.x + VKnob / 2;
            float width = VVolumeArea.width - VKnob;
            float center = left + width * sounds.Volume / 100f;
            float middle = VVolumeArea.center.y;
            VC(left, middle - 8, width, 16, VSlate);
            VC(left, middle - 8, center - left, 16, fill);
            VP(center - VKnob / 2, middle - VKnob / 2, VKnob, VKnob, sounds.Muted ? VSlate : VWhite, fill);
        }

        private void VBeginSlide()
        {
            vSliding = !vCover && vInfo == null && leaf == Leaf.Settings && !sounds.Muted &&
                VVolumeArea.Contains(vPressed);
        }

        // 막대를 끄는 중이면 true. 손가락이 막대를 벗어나도 뗄 때까지 가로 위치를 따른다.
        private bool VSlide(Vector2 point, bool up)
        {
            if (!vSliding)
            {
                return false;
            }
            float ratio = (point.x - VVolumeArea.x - VKnob / 2) / (VVolumeArea.width - VKnob);
            sounds.Volume = Mathf.RoundToInt(Mathf.Clamp01(ratio) * 100);
            if (up)
            {
                vHeld = false;
                VEndSlide();
                Chime(Sfx.Tap);
            }
            return true;
        }

        // 저장은 끝날 때 한 번만 한다. 화면 전환이나 앱 이탈로 끊겨도 마지막 값을 남긴다.
        private void VEndSlide()
        {
            if (vSliding)
            {
                vSliding = false;
                sounds.Save();
            }
        }
    }
}
