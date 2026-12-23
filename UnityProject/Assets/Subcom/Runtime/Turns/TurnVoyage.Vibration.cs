using System;
using UnityEngine;

namespace Subcom.Turns
{
    public sealed partial class TurnVoyage
    {
        // 연속 피해가 하나의 긴 진동으로 이어지지 않게 하는 최소 간격(초).
        private const float VBuzzGap = .15f;
        private bool vVibrate = true;
        private float vBuzzed = -1;
        private int vBuzzes;

        // 진동은 항해 기록이 아니라 이 기기의 값이다.
        private void VSetVibrate(bool on)
        {
            vVibrate = on;
            PlayerPrefs.SetInt(VKey + "Vibrate", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void Buzz()
        {
            if (!vVibrate || vClock - vBuzzed < VBuzzGap)
            {
                return;
            }
            vBuzzed = vClock;
            vBuzzes++;
#if UNITY_ANDROID && !UNITY_EDITOR
            VibrateDevice(40);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void VibrateDevice(long milliseconds)
        {
            // 실행되지 않는 분기다. Handheld.Vibrate 참조가 있어야 빌드에 VIBRATE 권한이 들어간다.
            if (milliseconds <= 0)
            {
                Handheld.Vibrate();
                return;
            }
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                if (version.GetStatic<int>("SDK_INT") >= 26)
                {
                    using var effects = new AndroidJavaClass("android.os.VibrationEffect");
                    // -1은 기기의 기본 세기다.
                    using var effect = effects.CallStatic<AndroidJavaObject>("createOneShot", milliseconds, -1);
                    vibrator.Call("vibrate", effect);
                }
                else
                {
                    vibrator.Call("vibrate", milliseconds);
                }
            }
            catch (Exception error)
            {
                // 진동을 쓸 수 없는 기기에서도 전투는 계속한다.
                Debug.LogWarning("진동 실패: " + error.Message);
            }
        }
#endif
    }
}
