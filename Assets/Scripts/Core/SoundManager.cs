using System.Collections.Generic;
using UnityEngine;

namespace ThreeDragons.Core
{
    // Optional Audio overrides take priority over the bundled original score.
    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        private AudioSource _bgm;
        private AudioSource _effects, _motor;
        private float _motorGain;
        private string _sceneMusic;
        private int _tables;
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
            if (_effects != null) _effects.volume = Muted ? 0f : SfxVolume;
            if (_motor != null) _motor.volume = Muted ? 0f : SfxVolume * _motorGain;
        }

        private void Init()
        {
            _bgm = gameObject.AddComponent<AudioSource>();
            _bgm.loop = true;
            _bgm.playOnAwake = false;
            _effects = gameObject.AddComponent<AudioSource>();
            _motor = gameObject.AddComponent<AudioSource>();
            _motor.loop = true;
            _effects.playOnAwake = _motor.playOnAwake = false;
            SetVolumes(BgmVolume, SfxVolume);
        }

        // One rolling contact bed. Impacts use independent PlayOneShot voices.
        public void Motor(bool wheel, float speed, float strength)
        {
            if (strength <= 0) { _motor.Stop(); return; }
            var clip = LoadClip(wheel ? "StageAudio/rolling" : "StageAudio/reels");
            if (!clip) return;
            if (_motor.clip != clip) _motor.clip = clip;
            _motor.pitch = Mathf.Lerp(.42f, 1.18f, speed);
            _motorGain = Mathf.Clamp01(strength) * .32f;
            _motor.volume = Muted ? 0 : _motorGain * SfxVolume;
            if (!_motor.isPlaying) _motor.Play();
        }

        public void PlayImpact(string name, float gain)
        {
            if (Muted || SfxVolume <= 0) return;
            var clip = LoadClip("StageAudio/" + name);
            if (clip) _effects.PlayOneShot(clip, Mathf.Clamp01(gain));
        }

        private AudioClip LoadClip(string path)
        {
            AudioClip clip;
            if (_clipCache.TryGetValue(path, out clip)) return clip;
            clip = Resources.Load<AudioClip>(path); // 없으면 null → 무음
            _clipCache[path] = clip;
            return clip;
        }

        public void PlayBgm(string name)
        {
            _sceneMusic = name;
            RefreshMusic();
        }

        public void TableMusic(bool open)
        {
            _tables = Mathf.Max(0, _tables + (open ? 1 : -1));
            RefreshMusic();
        }

        private void RefreshMusic()
        {
            string name = _tables > 0 ? "lanterns" : _sceneMusic;
            if (string.IsNullOrEmpty(name)) { StopBgm(); return; }
            if (name == _currentBgm) return;
            _currentBgm = name;
            var clip = LoadClip("Audio/BGM/" + name);
            if (!clip) clip = LoadClip(name == "lanterns" ? "StageAudio/lanterns" : "StageAudio/river");
            if (_bgm.clip == clip && _bgm.isPlaying) return;
            _bgm.clip = clip;
            if (clip) _bgm.Play();
        }

        public void StopBgm()
        {
            _sceneMusic = _currentBgm = "";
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
            if (Muted || SfxVolume <= 0 || string.IsNullOrEmpty(name)) return;
            AudioClip clip = LoadClip("Audio/SFX/" + name);
            if (clip == null) clip = SynthClip(name);
            if (clip == null) return;
            _effects.PlayOneShot(clip, SynthGain(name));
        }

        private static float SynthGain(string name)
        {
            switch (name)
            {
                case "plateDown": return .53f;
                case "plateUp": return .26f;
                case "plateSlide": return .35f;
                case "hover": return 0.16f;
                case "click": return 0.35f;
                case "whoosh": return 0.30f;
                case "error": return 0.30f;
                case "tick": return 0.14f;
                case "lever": return 0.30f;
                case "clunk": return 0.50f;
                case "thud": return 0.55f;
                case "silverDrop":
                case "goldDrop":
                case "barDrop":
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
                case "plateDown":
                case "plateUp":
                case "plateSlide":
                    clip = PanelSound(name);
                    break;
                case "silverDrop":
                case "goldDrop":
                case "barDrop":
                    clip = ChipDrop(name);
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
        // A muted wooden strike, the smaller return of its latch, and a sliding panel.
        private static AudioClip PanelSound(string name)
        {
            const int rate = 44100;
            bool slide = name == "plateSlide", release = name == "plateUp";
            float duration = slide ? .42f : release ? .105f : .19f;
            float hz = slide ? 93 : release ? 286 : 148;
            var samples = new float[(int)(rate * duration)];
            var noise = new System.Random(37);
            float grain = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate, phase = 2 * Mathf.PI * hz * t;
                grain += ((float)noise.NextDouble() * 2 - 1 - grain) * (slide ? .052f : .36f);
                float body = .5f * Mathf.Sin(phase) + .22f * Mathf.Sin(phase * 2.31f)
                    + .1f * Mathf.Sin(phase * 4.76f);
                samples[i] = slide
                    ? (.13f * body + .9f * grain) * Mathf.Pow(Mathf.Sin(Mathf.PI * t / duration), 2)
                    : (body + grain * .38f * Mathf.Exp(-120*t)) * Mathf.Min(1, t*1400)
                        * Mathf.Exp(-6*t/duration);
            }
            var clip = AudioClip.Create("synth_" + name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        // Damped, inharmonic metal resonances over a short felt impact.
        private static AudioClip ChipDrop(string name)
        {
            const int rate = 44100;
            bool heavy = name == "barDrop";
            float hz = heavy ? 480 : name == "goldDrop" ? 1640 : 2490;
            var data = new float[rate / 6];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, phase = 2 * Mathf.PI * t;
                float ring = .46f * Mathf.Sin(phase * hz) + .21f * Mathf.Sin(phase * hz * 1.73f)
                    + .10f * Mathf.Sin(phase * hz * 2.81f);
                data[i] = ring * Mathf.Exp(-(heavy ? 66 : 38) * t)
                    + .23f * Mathf.Sin(phase * (heavy ? 118 : 305)) * Mathf.Exp(-90 * t);
            }
            var clip = AudioClip.Create("synth_" + name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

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
            SetVolumes(BgmVolume, SfxVolume);
        }
    }
}
