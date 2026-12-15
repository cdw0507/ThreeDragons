using UnityEngine;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 사용자 설정: 볼륨/음소거/언어/해상도/전체화면.
    /// PlayerPrefs에 저장하고 시작 시 불러옵니다.
    /// 해상도/전체화면은 PC(Standalone) 빌드에서만 적용합니다.
    /// </summary>
    public static class GameSettings
    {
        private const string KeyBgm = "td_bgm_volume";
        private const string KeySfx = "td_sfx_volume";
        private const string KeyMuted = "td_muted";
        private const string KeyLanguage = "td_language";
        private const string KeyResolution = "td_resolution_index";
        private const string KeyFullscreen = "td_fullscreen";
        private const string KeyDialogue = "td_dialogue_enabled";
        private const string KeyAdvisor = "td_advisor_enabled";

        public static float BgmVolume = 0.6f;
        public static float SfxVolume = 0.8f;
        public static bool Muted;
        public static int ResolutionIndex = 3; // 아래 목록 기준, 기본 1920x1080 (720p 기본값은 큰 화면에서 확대되어 글자가 뭉개짐)
        public static bool Fullscreen;
        public static bool DialogueEnabled = true; // 두루마리 대사 표시
        public static bool AdvisorEnabled = true; // 군사·모사 자문 표시 (기본 켜짐)

        /// <summary>PC 빌드에서 고를 수 있는 해상도 목록.</summary>
        public static readonly int[][] Resolutions =
        {
            new[] { 1024, 576 },
            new[] { 1280, 720 },
            new[] { 1600, 900 },
            new[] { 1920, 1080 },
            new[] { 2560, 1440 },
        };

        private static bool _loaded;

        public static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            BgmVolume = PlayerPrefs.GetFloat(KeyBgm, BgmVolume);
            SfxVolume = PlayerPrefs.GetFloat(KeySfx, SfxVolume);
            Muted = PlayerPrefs.GetInt(KeyMuted, 0) != 0;
            ResolutionIndex = Mathf.Clamp(
                PlayerPrefs.GetInt(KeyResolution, ResolutionIndex),
                0, Resolutions.Length - 1);
            Fullscreen = PlayerPrefs.GetInt(KeyFullscreen, 0) != 0;
            DialogueEnabled = PlayerPrefs.GetInt(KeyDialogue, 1) != 0;
            AdvisorEnabled = PlayerPrefs.GetInt(KeyAdvisor, 1) != 0;
            L.Language = PlayerPrefs.GetString(KeyLanguage, L.Korean) == L.English
                ? L.English : L.Korean;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(KeyBgm, BgmVolume);
            PlayerPrefs.SetFloat(KeySfx, SfxVolume);
            PlayerPrefs.SetInt(KeyMuted, Muted ? 1 : 0);
            PlayerPrefs.SetInt(KeyResolution, ResolutionIndex);
            PlayerPrefs.SetInt(KeyFullscreen, Fullscreen ? 1 : 0);
            PlayerPrefs.SetInt(KeyDialogue, DialogueEnabled ? 1 : 0);
            PlayerPrefs.SetInt(KeyAdvisor, AdvisorEnabled ? 1 : 0);
            PlayerPrefs.SetString(KeyLanguage, L.Language);
            PlayerPrefs.Save();
        }

        /// <summary>볼륨/음소거를 SoundManager에 반영.</summary>
        public static void ApplyAudio()
        {
            SoundManager sound = SoundManager.Ensure();
            sound.SetVolumes(BgmVolume, SfxVolume);
            sound.SetMuted(Muted);
        }

        /// <summary>해상도/전체화면 적용. PC 빌드가 아니면 아무것도 하지 않습니다.</summary>
        public static void ApplyDisplay()
        {
#if UNITY_STANDALONE
            int[] res = Resolutions[Mathf.Clamp(ResolutionIndex, 0,
                Resolutions.Length - 1)];
            Screen.SetResolution(res[0], res[1], Fullscreen);
#endif
        }

        public static string ResolutionLabel()
        {
            int[] res = Resolutions[Mathf.Clamp(ResolutionIndex, 0,
                Resolutions.Length - 1)];
            return res[0] + " x " + res[1];
        }
    }
}
