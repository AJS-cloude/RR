using System;
using System.Collections.Generic;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        private static readonly Color VInk = new Color32(10, 24, 43, 255);
        private static readonly Color VSlate = new Color32(26, 48, 75, 255);
        private static readonly Color VLine = new Color32(74, 105, 134, 255);
        private static readonly Color VGold = new Color32(255, 203, 101, 255);
        private static readonly Color VMint = new Color32(104, 243, 211, 255);
        private static readonly Color VWhite = new Color32(255, 245, 222, 255);
        private static readonly Color VRed = new Color32(255, 144, 122, 255);
        private static readonly Color VMute = new Color32(170, 196, 216, 255);
        private static readonly Color[] VGrades = { VWhite, new Color32(136, 240, 156, 255),
            new Color32(118, 196, 255, 255), new Color32(222, 163, 255, 255), VGold };
        private static readonly string[] VDiff = { "쉬움", "일반", "어려움", "최고" };
        private static readonly string[] VElements = { "바람", "물", "대지", "화염", "번개" };
        private static readonly string[] VRunes = { "Wind", "Water", "Earth", "Fire", "Lightning" };
        private static readonly string[] VFlasks = { "PotionHealth", "PotionAmmo", "PotionCleanse", "PotionAttack", "PotionDefense" };
        private readonly List<(Rect area, string title, Action invoke)> vActions = new();
        private readonly GUIContent vCaption = new();
        private GUIStyle vText;
        private Vector2 vPressed;
        private float vScrollStart;
        private bool vHeld;
        private AudioClip[] vClips;
        private AudioSource vSource;

        // 씬 파일에 AudioListener가 없으면 소리가 나지 않는다. 같은 씬에 없을 때만 하나 붙인다.
        // 씬을 바꾸는 동안 남은 이전 씬의 것은 세지 않는다.
        internal static void EnsureListener(GameObject host)
        {
            foreach (AudioListener listener in Resources.FindObjectsOfTypeAll<AudioListener>())
            {
                if (listener.isActiveAndEnabled && listener.gameObject.scene == host.scene)
                {
                    return;
                }
            }
            host.AddComponent<AudioListener>();
        }

        private enum Sfx
        {
            Tap, Shot, Hit, Win, Revive, Lose, Swap, FeverStart, FeverEnd, FeverFull, Phase, Wave, Cancel, Invalid,
            Match, Chain, Potion, Heal, Shuffle, Back
        }

        private enum Tone { Fall, StepUp, StepDown, Flat, Rise }

        // Sfx 순서의 높이·표본 수·음형. 휴대폰 스피커에서 들리도록 200Hz 아래는 쓰지 않는다.
        private static readonly (float pitch, int length, Tone tone)[] SfxTones =
        {
            (710, 2500, Tone.Fall), (300, 2500, Tone.Fall), (220, 2500, Tone.Fall), (660, 11500, Tone.StepUp),
            (440, 11500, Tone.StepUp), (330, 11500, Tone.StepDown), (520, 2500, Tone.Rise), (520, 11500, Tone.Rise),
            (600, 6000, Tone.Fall), (880, 9000, Tone.StepUp), (280, 9000, Tone.StepDown), (392, 8000, Tone.Rise),
            (990, 4000, Tone.Flat), (240, 3500, Tone.Flat), (620, 2500, Tone.Flat), (830, 3000, Tone.Flat),
            (560, 5000, Tone.Rise), (700, 8000, Tone.StepUp), (360, 5000, Tone.Rise), (420, 2500, Tone.Fall)
        };
        // 같은 음이 한꺼번에 겹쳐 커지지 않게 하는 최소 간격(초).
        private const float SfxGap = .06f;
        private float[] vSounded;
        private bool vSoundOff;
        private int vVolume = 100;

        private void VSound()
        {
            EnsureListener(gameObject);
            vSource = gameObject.AddComponent<AudioSource>();
            vSource.playOnAwake = false;
            // 소리 설정은 항해 기록이 아니라 이 기기의 값이다.
            vSoundOff = PlayerPrefs.GetInt(VKey + "SoundOff", 0) == 1;
            vVolume = Mathf.Clamp(PlayerPrefs.GetInt(VKey + "Volume", 100), 0, 100);
            vVibrate = PlayerPrefs.GetInt(VKey + "Vibrate", 1) == 1;
            vClips = new AudioClip[SfxTones.Length];
            vSounded = new float[SfxTones.Length];
            for (int i = 0; i < SfxTones.Length; i++)
            {
                vSounded[i] = -1;
                (float pitch, int length, Tone tone) = SfxTones[i];
                int rate = 22050;
                float[] sample = new float[length];
                float phase = 0;
                for (int n = 0; n < length; n++)
                {
                    float t = (float)n / length;
                    phase += 2 * Mathf.PI * pitch * ToneScale(tone, t) / rate;
                    sample[n] = .095f * Mathf.Min(1, t * 80) * (1 - t) * (Mathf.Sin(phase) + .22f * Mathf.Sin(phase * 2));
                }
                vClips[i] = AudioClip.Create("Voyage" + (Sfx)i, length, 1, rate, false);
                vClips[i].SetData(sample, 0);
            }
        }

        private static float ToneScale(Tone tone, float t) => tone switch
        {
            Tone.Fall => 1.2f - .7f * t,
            Tone.StepUp => Mathf.Pow(2, Mathf.Floor(t * 4) / 4),
            Tone.StepDown => Mathf.Pow(2, -Mathf.Floor(t * 4) / 4),
            Tone.Rise => .8f + .5f * t,
            _ => 1
        };

        private bool Chime(Sfx sound)
        {
            int id = (int)sound;
            if (!vSource || vSoundOff || vClock - vSounded[id] < SfxGap)
            {
                return false;
            }
            vSounded[id] = vClock;
            vSource.PlayOneShot(vClips[id], vVolume / 100f);
            return true;
        }

        private void VSetSound(bool off, int volume)
        {
            vSoundOff = off;
            vVolume = volume;
            PlayerPrefs.SetInt(VKey + "SoundOff", off ? 1 : 0);
            PlayerPrefs.SetInt(VKey + "Volume", volume);
            PlayerPrefs.Save();
        }

        private void VHandle()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                VPressBack();
                return;
            }
            VPointer(Input.GetMouseButtonDown(0), Input.GetMouseButtonUp(0), Point());
        }

        private void VPointer(bool down, bool up, Vector2 p)
        {
            if (VTapLocked(down))
            {
                return;
            }
            // 표지나 정보 팝업이 덮은 동안에는 아래 화면의 지도·스크롤·무기 순서를 건드리지 않는다.
            bool covered = vCover || vInfo != null;
            bool map = !covered && leaf == Leaf.Main && run.Phase == VoyagePhase.Map;
            if (map && VMapGesture(p))
            {
                return;
            }
            bool scroll = !covered && (leaf == Leaf.Relics || leaf == Leaf.Locker);
            if (scroll)
            {
                vScroll = Mathf.Max(0, vScroll - Input.mouseScrollDelta.y * 85);
            }
            if (down)
            {
                vPressed = p;
                vHeld = true;
                vScrollStart = vScroll;
                vMapDragCenter = vMapCenter;
                VBeginSlide();
            }
            if (!vHeld)
            {
                return;
            }
            if (VSlide(p, up))
            {
                return;
            }
            if (scroll && vPressed.y > 160 && vPressed.y < 1070)
            {
                vScroll = Mathf.Max(0, vScrollStart + vPressed.y - p.y);
            }
            if (map && VMapRect.Contains(vPressed) && (p - vPressed).sqrMagnitude > 30 * 30)
            {
                vMapCenter = vMapDragCenter - (p - vPressed) / vMapZoom;
                ClampMap();
            }
            if (!up)
            {
                return;
            }
            vHeld = false;
            VNoteTip();
            int src = VWeaponAt(vPressed);
            if (map && !vMapPreview &&
                src >= 0 && VWeaponAt(p) >= 0 && src != VWeaponAt(p))
            {
                Done(run.Swap(src, VWeaponAt(p)), "무기 순서를 바꿨습니다");
                return;
            }
            if ((p - vPressed).sqrMagnitude > 30 * 30)
            {
                return;
            }
            for (int i = vActions.Count - 1; i >= 0; i--)
            {
                var item = vActions[i];
                if (item.area.Contains(p) && item.area.Contains(vPressed))
                {
                    Chime(Sfx.Tap);
                    item.invoke();
                    return;
                }
            }
        }

        // 터치와 같은 전환 직후 잠금을 적용한다. 연타는 한 단계만 이동한다.
        private void VPressBack()
        {
            // 표지 첫 화면은 뒤로 가기에 반응하지 않고, 데이터 관리에서는 한 단계 올라간다.
            if (vCover && vAccount == AccountPage.Cover)
            {
                return;
            }
            if (VTapLocked(true))
            {
                return;
            }
            Chime(Sfx.Back);
            if (vCover)
            {
                VAccountBack();
                return;
            }
            VNoteTip();
            VBack();
        }

        // 전투 밖 뒤로 가기는 화면의 뒤로·취소와 같은 동작만 한다. 확정·포기·분해·정산은 부르지 않는다.
        // 진행 버튼만 있는 화면(메인, 지급 결과, 정산 결과)은 반응하지 않는다.
        private void VBack()
        {
            if (vInfo != null)
            {
                VCloseInfo();
                return;
            }
            switch (leaf)
            {
                case Leaf.Main:
                    if (run.Phase == VoyagePhase.Claim && run.Buying >= 0)
                    {
                        VDecline();
                    }
                    else if (run.Active)
                    {
                        Go(Leaf.Continue);
                    }
                    break;
                case Leaf.AfterFirst:
                case Leaf.ConfirmExit:
                    Go(Leaf.Continue);
                    break;
                case Leaf.Collection:
                case Leaf.Tutorial:
                case Leaf.Outfit:
                case Leaf.Relics:
                case Leaf.Supplies:
                    Go();
                    break;
                case Leaf.Settings:
                    Go(vSettingsFrom);
                    break;
                case Leaf.Difficulty:
                    Go(Leaf.Collection);
                    break;
                case Leaf.ConfirmGear:
                case Leaf.Locker:
                    Go(Leaf.Outfit);
                    break;
                case Leaf.Recycle:
                    Go(Leaf.Locker);
                    break;
                case Leaf.Ad:
                    VCompleteAd(run.PendingAd, false);
                    break;
                case Leaf.Continue:
                    // 중단한 전투는 버튼으로만 재개한다. 뒤로 연타가 FEVER 시간을 흘리지 않게 한다.
                    if (battle == null)
                    {
                        paused = false;
                        Go();
                    }
                    break;
            }
        }

        // 잠금 중에는 누르고 있던 입력을 버린다. pressed는 이번 프레임에 새로 눌렀는지를 받는다.
        // 새 누름은 다시 잠가 빠른 연타가 잠금이 풀리자마자 버튼을 누르지 않게 한다.
        private bool VTapLocked(bool pressed)
        {
            if (vClock >= vTapLock)
            {
                return false;
            }
            if (pressed)
            {
                vTapLock = vClock + VTapGuard;
            }
            vHeld = false;
            return true;
        }

        private Texture2D VI(string key) => Art("UI/Turn1219/" + key);
        private static Rect VR(float x, float y, float w, float h) => new Rect(x, y, w, h);
        private static void VC(float x, float y, float w, float h, Color color)
        {
            GUI.DrawTexture(VR(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, 0);
        }

        private static void VP(float x, float y, float w, float h, Color color, Color? rim = null)
        {
            Color border = rim ?? VLine;
            VC(x + 6, y, w - 12, h, border);
            VC(x, y + 6, w, h - 12, border);
            VC(x + 7, y + 2, w - 14, h - 4, color);
            VC(x + 2, y + 7, w - 4, h - 14, color);
        }

        private static void VPic(Texture texture, float x, float y, float w, float h,
            ScaleMode mode = ScaleMode.ScaleToFit, Color? tint = null)
        {
            if (texture)
            {
                GUI.DrawTexture(VR(x, y, w, h), texture, mode, true, 0, tint ?? Color.white, 0, 0);
            }
        }

        private void VT(float x, float y, float w, float h, string text, int size = 24,
            Color? tint = null, TextAnchor align = TextAnchor.MiddleCenter)
        {
            vText ??= new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold, clipping = TextClipping.Clip, padding = new RectOffset(), wordWrap = false
            };
            vCaption.text = text;
            vText.alignment = align;
            vText.fontSize = size;
            vText.normal.textColor = tint ?? VWhite;
            float width = vText.CalcSize(vCaption).x;
            if (width > w)
            {
                vText.fontSize = Mathf.Max(14, Mathf.FloorToInt(size * w / width));
            }
            // GUI.Label은 마우스를 올리면 스킨의 hover 글자색을 쓴다. 호버 상태 없이 그려 글자를 바꾸지 않는다.
            vText.Draw(VR(x, y, w, h), vCaption, false, false, false, false);
        }

        // 터치 기기는 뗀 자리에 표시가 남으므로 마우스가 있는 환경에서만 호버를 보인다.
        private static bool HoverShown => !Application.isMobilePlatform;
        private static readonly Color HoverTint = new(1, 1, 1, .14f);

        // 나중에 추가한 버튼이 먼저 눌리므로 같은 순서로 찾는다. 지도 전체의 확대 영역은 칠하지 않는다.
        private Rect? VHoverArea(Vector2 point)
        {
            for (int i = vActions.Count - 1; i >= 0; i--)
            {
                var item = vActions[i];
                if (item.area.Contains(point))
                {
                    return item.title == "지도확대" || item.title == "안내카드" ? null : item.area;
                }
            }
            return null;
        }

        private static void DrawHover(Rect? area)
        {
            if (HoverShown && area.HasValue)
            {
                GUI.DrawTexture(area.Value, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, HoverTint, 0, 6);
            }
        }

        private void VLink(float x, float y, float w, float h, string id, Action invoke)
        {
            if (invoke != null)
            {
                vActions.Add((VR(x, y, w, h), id, invoke));
            }
        }

        private void VB(float x, float y, float w, float h, string title, Action action,
            bool primary = false, bool enabled = true, Color? color = null, int size = 24)
        {
            Color edge = color ?? (primary ? VGold : VMint);
            bool held = vHeld && VR(x, y, w, h).Contains(vPressed);
            VP(x, y, w, h, !enabled ? VSlate : primary || held ? edge : VSlate, enabled ? edge : VLine);
            VT(x + 9, y, w - 18, h, title, size, !enabled ? VMute : primary || held ? VInk : edge);
            if (enabled)
            {
                VLink(x, y, w, h, title, action);
            }
        }

        private void VHeader(string title, Action back = null, string note = null)
        {
            VC(0, 0, 600, 100, VInk);
            VC(0, 98, 600, 2, VLine);
            if (back != null)
            {
                VB(17, 17, 74, 65, "‹", back, false, true, VWhite, 43);
            }
            else
            {
                VPic(vRun.CoverCrest, 26, 21, 57, 57, ScaleMode.ScaleToFit, VGold);
            }
            VT(110, 0, 380, 98, title, 34);
            if (note != null)
            {
                VT(472, 0, 116, 98, note, 21, VMint);
            }
            else if (run.Active)
            {
                VB(504, 17, 77, 65, "메뉴", () => Go(Leaf.Continue), false, true, VMute, 21);
            }
        }

        private void VFoot(string label, Action tap, bool enabled = true)
        {
            VB(24, 1088, 552, 85, label, tap, true, enabled, null, 30);
        }

        private void VStatus(float y)
        {
            VP(18, y, 564, 64, VInk);
            VPic(VI("Heart"), 29, y + 12, 40, 40);
            VT(77, y, 130, 64, $"{run.Hp} / {run.MaxHp}", 24);
            VT(216, y, 188, 64, $"FEVER  {run.Fever}/150", 21, VMint);
            VPic(VI("Gold"), 423, y + 12, 40, 40);
            VT(469, y, 93, 64, run.Gold.ToString("N0"), 24, VGold);
        }
    }
}
