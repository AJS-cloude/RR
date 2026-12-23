using System;
using UnityEngine;

namespace Subcom.Turns
{
    /// <summary>피격 진동과 기기별 진동 설정. Android 기기에서만 실제로 울린다.</summary>
    public sealed class Haptics
    {
        // 연속 피해가 하나의 긴 진동으로 이어지지 않게 하는 최소 간격(초).
        private const float Gap = .15f;
        private readonly string key;
        private float last = -1;

        public bool Enabled { get; private set; }
        public int Count { get; private set; }

        public Haptics(string settingsKey)
        {
            key = settingsKey;
            Enabled = PlayerPrefs.GetInt(key + "Vibrate", 1) == 1;
        }

        public void SetEnabled(bool on)
        {
            Enabled = on;
            PlayerPrefs.SetInt(key + "Vibrate", on ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>now는 화면 시계(초)다.</summary>
        public void Buzz(float now)
        {
            if (!Enabled || now - last < Gap)
            {
                return;
            }
            last = now;
            Count++;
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
