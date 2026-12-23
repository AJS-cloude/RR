using System;
using UnityEngine;

namespace Subcom.Turns
{
    public enum Sfx
    {
        Tap, Shot, Hit, Win, Revive, Lose, Swap, FeverStart, FeverEnd, FeverFull, Phase, Wave, Cancel, Invalid,
        Match, Chain, Potion, Heal, Shuffle, Back
    }

    /// <summary>효과음 재생과 기기별 소리 설정. 항해 기록에는 넣지 않는다. 새 소리는 Sfx와 Tones에 같은 순서로 더한다.</summary>
    public sealed class SoundBoard : IDisposable
    {
        // 같은 음이 한꺼번에 겹쳐 커지지 않게 하는 최소 간격(초).
        private const float Gap = .06f;
        private const int SampleRate = 22050;

        private enum Tone { Fall, StepUp, StepDown, Flat, Rise }

        // Sfx 순서의 높이·표본 수·음형. 휴대폰 스피커에서 들리도록 200Hz 아래는 쓰지 않는다.
        private static readonly (float pitch, int length, Tone tone)[] Tones =
        {
            (710, 2500, Tone.Fall), (300, 2500, Tone.Fall), (220, 2500, Tone.Fall), (660, 11500, Tone.StepUp),
            (440, 11500, Tone.StepUp), (330, 11500, Tone.StepDown), (520, 2500, Tone.Rise), (520, 11500, Tone.Rise),
            (600, 6000, Tone.Fall), (880, 9000, Tone.StepUp), (280, 9000, Tone.StepDown), (392, 8000, Tone.Rise),
            (990, 4000, Tone.Flat), (240, 3500, Tone.Flat), (620, 2500, Tone.Flat), (830, 3000, Tone.Flat),
            (560, 5000, Tone.Rise), (700, 8000, Tone.StepUp), (360, 5000, Tone.Rise), (420, 2500, Tone.Fall)
        };

        private readonly string key;
        private readonly AudioSource source;
        private readonly AudioClip[] clips = new AudioClip[Tones.Length];
        private readonly float[] played = new float[Tones.Length];

        public static int ToneCount => Tones.Length;

        public bool Muted { get; set; }
        public int Volume { get; set; }

        public SoundBoard(GameObject host, string settingsKey)
        {
            key = settingsKey;
            EnsureListener(host);
            source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            Muted = PlayerPrefs.GetInt(key + "SoundOff", 0) == 1;
            Volume = Mathf.Clamp(PlayerPrefs.GetInt(key + "Volume", 100), 0, 100);
            for (int i = 0; i < Tones.Length; i++)
            {
                played[i] = -1;
                clips[i] = Synthesize((Sfx)i, Tones[i].pitch, Tones[i].length, Tones[i].tone);
            }
        }

        /// <summary>now는 화면 시계(초)다. 꺼져 있거나 같은 소리가 방금 났으면 false.</summary>
        public bool Play(Sfx sound, float now)
        {
            int id = (int)sound;
            if (!source || Muted || now - played[id] < Gap)
            {
                return false;
            }
            played[id] = now;
            source.PlayOneShot(clips[id], Volume / 100f);
            return true;
        }

        public float PlayedAt(Sfx sound) => played[(int)sound];

        public void Save()
        {
            PlayerPrefs.SetInt(key + "SoundOff", Muted ? 1 : 0);
            PlayerPrefs.SetInt(key + "Volume", Volume);
            PlayerPrefs.Save();
        }

        public void Dispose()
        {
            foreach (AudioClip clip in clips)
            {
                UnityEngine.Object.Destroy(clip);
            }
        }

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

        private static AudioClip Synthesize(Sfx sound, float pitch, int length, Tone tone)
        {
            float[] sample = new float[length];
            float phase = 0;
            for (int n = 0; n < length; n++)
            {
                float t = (float)n / length;
                phase += 2 * Mathf.PI * pitch * ToneScale(tone, t) / SampleRate;
                sample[n] = .095f * Mathf.Min(1, t * 80) * (1 - t) * (Mathf.Sin(phase) + .22f * Mathf.Sin(phase * 2));
            }
            AudioClip clip = AudioClip.Create("Voyage" + sound, length, 1, SampleRate, false);
            clip.SetData(sample, 0);
            return clip;
        }

        private static float ToneScale(Tone tone, float t) => tone switch
        {
            Tone.Fall => 1.2f - .7f * t,
            Tone.StepUp => Mathf.Pow(2, Mathf.Floor(t * 4) / 4),
            Tone.StepDown => Mathf.Pow(2, -Mathf.Floor(t * 4) / 4),
            Tone.Rise => .8f + .5f * t,
            _ => 1
        };
    }
}
