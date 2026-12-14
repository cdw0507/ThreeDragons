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

        /// <summary>이름은 "click", "turn", "battle_win" 등. 파일이 없으면 무음.</summary>
        public void PlaySfx(string name)
        {
            if (Muted || string.IsNullOrEmpty(name)) return;
            AudioClip clip = LoadClip("Audio/SFX/" + name);
            if (clip == null) return;
            foreach (AudioSource s in _sfxPool)
            {
                if (s.isPlaying) continue;
                s.volume = SfxVolume;
                s.PlayOneShot(clip);
                return;
            }
        }

        public void SetMuted(bool muted)
        {
            Muted = muted;
            if (_bgm != null) _bgm.volume = muted ? 0f : BgmVolume;
        }
    }
}
