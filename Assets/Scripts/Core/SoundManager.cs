using System.Collections.Generic;
using UnityEngine;

namespace ThreeDragons.Core
{
    /// <summary>
    /// BGM/효과음 골격. 음원 파일이 없어도 무음으로 정상 동작합니다.
    ///
    /// 음원을 넣으려면 (라이선스를 확인한 파일만, 저장소에는 올리지 않음):
    ///   Assets/Resources/Audio/BGM/title.ogg   (타이틀)
    ///   Assets/Resources/Audio/BGM/map.ogg     (게임 중 지도)
    ///   Assets/Resources/Audio/SFX/click.wav   (버튼)
    ///   Assets/Resources/Audio/SFX/turn.wav    (턴 종료)
    ///   Assets/Resources/Audio/SFX/battle_win.wav / battle_lose.wav (전투 결과)
    ///   Assets/Resources/Audio/SFX/recruit.wav (등용 성공)
    /// 확장자는 Unity가 지원하는 형식(ogg/wav/mp3)이면 되고,
    /// Resources.Load는 확장자 없이 이름으로 찾습니다.
    /// Assets/Resources/Audio/ 폴더는 .gitignore로 제외되어 있습니다.
    /// </summary>
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        private AudioSource _bgm;
        private readonly List<AudioSource> _sfxPool = new List<AudioSource>();
        private readonly Dictionary<string, AudioClip> _clipCache =
            new Dictionary<string, AudioClip>();
        private string _currentBgm = "";

        public float BgmVolume = 0.6f;
        public float SfxVolume = 0.8f;
        public bool Muted;

        public static SoundManager Ensure()
        {
            if (Instance != null) return Instance;
            GameSettings.Load();
            GameObject go = new GameObject("SoundManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<SoundManager>();
            Instance.BgmVolume = GameSettings.BgmVolume;
            Instance.SfxVolume = GameSettings.SfxVolume;
            Instance.Muted = GameSettings.Muted;
            Instance.Init();
            return Instance;
        }

        /// <summary>설정 화면 슬라이더에서 호출. 재생 중인 BGM에도 즉시 반영.</summary>
        public void SetVolumes(float bgm, float sfx)
        {
            BgmVolume = Mathf.Clamp01(bgm);
            SfxVolume = Mathf.Clamp01(sfx);
            if (_bgm != null) _bgm.volume = Muted ? 0f : BgmVolume;
        }

        private void Init()
        {
            _bgm = gameObject.AddComponent<AudioSource>();
            _bgm.loop = true;
            _bgm.playOnAwake = false;
            for (int i = 0; i < 4; i++)
            {
                AudioSource s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                _sfxPool.Add(s);
            }
        }

        private AudioClip LoadClip(string path)
        {
            AudioClip clip;
            if (_clipCache.TryGetValue(path, out clip)) return clip;
            clip = Resources.Load<AudioClip>(path); // 없으면 null → 무음
            _clipCache[path] = clip;
            return clip;
        }

        /// <summary>이름은 "title", "map" 등. 파일이 없으면 아무 일도 일어나지 않습니다.</summary>
        public void PlayBgm(string name)
        {
            if (_bgm == null || string.IsNullOrEmpty(name) || _currentBgm == name) return;
            _currentBgm = name;
            AudioClip clip = LoadClip("Audio/BGM/" + name);
            if (clip == null) { _bgm.Stop(); return; }
            _bgm.clip = clip;
            _bgm.volume = Muted ? 0f : BgmVolume;
            _bgm.Play();
        }

        public void StopBgm()
        {
            _currentBgm = "";
            if (_bgm != null) _bgm.Stop();
        }

        /// <summary>
        /// 이름은 "click", "hover", "whoosh", "win", "error", "turn" 등.
        /// 음원 파일이 있으면 그걸, 없으면 코드로 생성한 톤을 재생합니다.
        /// 상업용 게임처럼 모든 버튼/전환에 소리 피드백이 있게 하기 위함.
        /// 음소거/볼륨 설정을 그대로 따릅니다.
        /// </summary>
        public void PlaySfx(string name)
        {
            if (Muted || string.IsNullOrEmpty(name)) return;
            AudioClip clip = LoadClip("Audio/SFX/" + name);
            if (clip == null) clip = SynthClip(name);
            if (clip == null) return;
            foreach (AudioSource s in _sfxPool)
            {
                if (s.isPlaying) continue;
                s.volume = SfxVolume * SynthGain(name);
                s.PlayOneShot(clip);
                return;
            }
        }

        private static float SynthGain(string name)
        {
            switch (name)
            {
                case "hover": return 0.16f;
                case "click": return 0.35f;
                case "whoosh": return 0.30f;
                case "error": return 0.30f;
                case "tick": return 0.14f;
                case "lever": return 0.30f;
                case "clunk": return 0.50f;
                case "thud": return 0.55f;
                case "coin": return 0.45f;
                case "drum": return 0.65f;
                case "seal": return 0.45f;
                case "chime": return 0.35f;
                case "march": return 0.40f;
                case "splash": return 0.30f;
                case "ballroll": return 0.22f;
                case "clatter": return 0.40f;
                case "pocket": return 0.55f;
                case "cheer": return 0.60f;
                case "heartbeat": return 0.75f;
                case "parry": return 0.70f;
                default: return 0.55f;
            }
        }

        private readonly Dictionary<string, AudioClip> _synthCache =
            new Dictionary<string, AudioClip>();

        /// <summary>음원이 없을 때 쓰는 생성 톤 (캐시됨).</summary>
        private AudioClip SynthClip(string name)
        {
            AudioClip cached;
            if (_synthCache.TryGetValue(name, out cached)) return cached;
            AudioClip clip = null;
            switch (name)
            {
                case "hover":
                    clip = Tone(name, new[] { 1560f }, 0.035f, 0.5f);
                    break;
                case "click":
                    clip = Tone(name, new[] { 880f, 620f }, 0.07f, 0.8f);
                    break;
                case "error":
                    clip = Tone(name, new[] { 170f, 150f }, 0.16f, 0.8f,
                        square: true);
                    break;
                case "whoosh":
                    clip = NoiseSweep(name, 0.42f);
                    break;
                case "turn":
                    clip = Tone(name, new[] { 392f, 523f }, 0.22f, 0.8f);
                    break;
                case "recruit":
                case "win":
                case "battle_win":
                    clip = Tone(name,
                        new[] { 523f, 659f, 784f, 1046f }, 0.42f, 0.85f);
                    break;
                case "tick":
                    clip = Tone(name, new[] { 2100f }, 0.025f, 0.45f,
                        square: true);
                    break;
                case "lever":
                    clip = NoiseSweep(name, 0.16f);
                    break;
                case "clunk":
                    clip = Tone(name, new[] { 180f, 95f }, 0.14f, 0.95f,
                        square: true);
                    break;
                case "thud":
                    clip = Tone(name, new[] { 110f, 65f }, 0.18f, 1f);
                    break;
                case "coin":
                    clip = Tone(name,
                        new[] { 1318f, 1760f, 2093f }, 0.30f, 0.8f);
                    break;
                case "drum":
                    clip = Tone(name, new[] { 98f, 82f, 98f, 65f },
                        0.55f, 1f);
                    break;
                case "seal":
                    clip = Tone(name, new[] { 240f, 120f }, 0.18f,
                        0.95f, square: true);
                    break;
                case "chime":
                    clip = Tone(name, new[] { 1568f, 2093f },
                        0.32f, 0.7f);
                    break;
                case "march":
                    clip = Tone(name,
                        new[] { 131f, 131f, 196f, 131f }, 0.5f, 0.9f,
                        square: true);
                    break;
                case "splash":
                    clip = NoiseSweep(name, 0.35f);
                    break;
                case "ballroll":
                    clip = BallRoll(name);
                    break;
                case "clatter":
                    clip = Clatter(name);
                    break;
                case "pocket":
                    clip = Tone(name, new[] { 320f, 150f, 90f },
                        0.22f, 0.95f, square: true);
                    break;
                case "cheer":
                    clip = Cheer(name);
                    break;
                case "heartbeat":
                    clip = Heartbeat(name);
                    break;
                case "parry":
                    clip = Tone(name, new[] { 2400f, 1800f, 900f },
                        0.45f, 0.85f, square: true);
                    break;
                case "battle_lose":
                case "lose":
                    clip = Tone(name, new[] { 392f, 330f, 262f },
                        0.42f, 0.8f);
                    break;
            }
            _synthCache[name] = clip;
            return clip;
        }

        /// <summary>음들을 차례로 이어 붙인 짧은 멜로디 톤.</summary>
        private static AudioClip Tone(string name, float[] freqs,
            float duration, float gain, bool square = false)
        {
            const int rate = 44100;
            int samples = Mathf.Max(1, (int)(rate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float seg = duration / freqs.Length;
                int idx = Mathf.Min(freqs.Length - 1, (int)(t / seg));
                float local = t - idx * seg;
                float env = Mathf.Exp(-local * 14f) *
                            Mathf.Clamp01(local * 220f);
                float phase = 2f * Mathf.PI * freqs[idx] * t;
                float wave = square
                    ? (Mathf.Sin(phase) >= 0f ? 0.55f : -0.55f)
                    : Mathf.Sin(phase) +
                      0.28f * Mathf.Sin(phase * 2f);
                data[i] = wave * env * gain * 0.6f;
            }
            AudioClip clip = AudioClip.Create("synth_" + name, samples,
                1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>화면 전환용 바람 소리 (필터링된 노이즈 스윕).</summary>
        private static AudioClip NoiseSweep(string name, float duration)
        {
            const int rate = 44100;
            int samples = Mathf.Max(1, (int)(rate * duration));
            float[] data = new float[samples];
            var rng = new System.Random(1234);
            float smoothed = 0f;
            for (int i = 0; i < samples; i++)
            {
                float k = i / (float)samples;
                // 저역 통과 계수를 움직여 바람이 지나가는 느낌
                float alpha = 0.04f + 0.30f * Mathf.Sin(k * Mathf.PI);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                smoothed += alpha * (noise - smoothed);
                float env = Mathf.Sin(k * Mathf.PI);
                data[i] = smoothed * env * 0.9f;
            }
            AudioClip clip = AudioClip.Create("synth_" + name, samples,
                1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }


        /// <summary>룰렛 구슬이 트랙을 구르는 소리: 낮은 노이즈 럼블
        /// 위에 주기적인 딸깍을 얹고 점점 잦아듭니다.</summary>
        private static AudioClip BallRoll(string name)
        {
            const int rate = 44100;
            const float duration = 3.2f;
            int samples = (int)(rate * duration);
            float[] data = new float[samples];
            var rng = new System.Random(777);
            float smoothed = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float k = t / duration;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                smoothed += 0.06f * (noise - smoothed);
                // 회전 주기 딸깍: 속도가 줄며 간격이 벌어짐
                float phase = t * (9f - 5f * k);
                float click = Mathf.Exp(-(phase - Mathf.Floor(phase)) * 30f)
                    * 0.35f * Mathf.Sin(t * 5200f);
                float env = Mathf.Sin(Mathf.Clamp01(k * 1.15f) * Mathf.PI);
                data[i] = (smoothed * 1.6f + click) * env * 0.55f;
            }
            AudioClip clip = AudioClip.Create("synth_" + name, samples,
                1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>구슬이 칸막이에 부딪히는 덜컹 소리 (짧은 노이즈 버스트 2연타).</summary>
        private static AudioClip Clatter(string name)
        {
            const int rate = 44100;
            const float duration = 0.14f;
            int samples = (int)(rate * duration);
            float[] data = new float[samples];
            var rng = new System.Random(4242);
            float smoothed = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                smoothed += 0.55f * (noise - smoothed);
                float env = Mathf.Exp(-t * 55f) +
                    0.6f * Mathf.Exp(-Mathf.Abs(t - 0.055f) * 70f);
                float ring = 0.4f * Mathf.Sin(t * 2f * Mathf.PI * 2400f) *
                    Mathf.Exp(-t * 40f);
                data[i] = (smoothed * 0.8f + ring) * env * 0.7f;
            }
            AudioClip clip = AudioClip.Create("synth_" + name, samples,
                1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>군중 환호: 부풀어 오르는 노이즈 위에
        /// 여러 목소리 같은 피치 블립을 얹은 생성 톤.</summary>
        private static AudioClip Cheer(string name)
        {
            const int rate = 44100;
            const float duration = 1.5f;
            int samples = (int)(rate * duration);
            float[] data = new float[samples];
            var rng = new System.Random(2026);
            float smoothed = 0f;
            // 환호 목소리 블립 (시작, 음높이)
            float[,] voices = new float[14, 2];
            for (int v = 0; v < 14; v++)
            {
                voices[v, 0] = (float)rng.NextDouble() * 0.7f;
                voices[v, 1] = 620f +
                    (float)rng.NextDouble() * 620f;
            }
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float k = t / duration;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                smoothed += 0.10f * (noise - smoothed);
                float env = Mathf.Sin(
                    Mathf.Clamp01(k * 1.25f) * Mathf.PI);
                float voice = 0f;
                for (int v = 0; v < 14; v++)
                {
                    float local = t - voices[v, 0];
                    if (local < 0f || local > 0.55f) continue;
                    float pitch = voices[v, 1] *
                        (1f + 0.25f * Mathf.Sin(local * 9f));
                    voice += Mathf.Sin(
                        2f * Mathf.PI * pitch * local) *
                        Mathf.Exp(-local * 6f) * 0.10f;
                }
                data[i] = (smoothed * 1.5f + voice) * env * 0.65f;
            }
            AudioClip clip = AudioClip.Create("synth_" + name,
                samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>니어미스 심장 박동: 낮은 두 번의 쿵.</summary>
        private static AudioClip Heartbeat(string name)
        {
            const int rate = 44100;
            const float duration = 0.5f;
            int samples = (int)(rate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)rate;
                float thump1 = Mathf.Exp(-t * 26f) *
                    Mathf.Sin(2f * Mathf.PI * 58f * t);
                float t2 = t - 0.20f;
                float thump2 = t2 > 0f
                    ? 0.75f * Mathf.Exp(-t2 * 26f) *
                      Mathf.Sin(2f * Mathf.PI * 52f * t2)
                    : 0f;
                data[i] = (thump1 + thump2) * 0.9f;
            }
            AudioClip clip = AudioClip.Create("synth_" + name,
                samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            if (_bgm != null) _bgm.volume = muted ? 0f : BgmVolume;
        }
    }
}
