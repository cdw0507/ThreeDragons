using System;
using ThreeDragons.Core;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 설정 패널: BGM/효과음 볼륨, 음소거, 언어(한국어/English),
    /// 해상도/전체화면(PC). 변경 즉시 적용하고 PlayerPrefs에 저장합니다.
    /// 언어를 바꾸면 onLanguageChanged로 화면 재구성을 요청합니다.
    /// </summary>
    public static class SettingsView
    {
        public static RectTransform Show(RectTransform parent, Action onClose,
            Action onLanguageChanged)
        {
            GameSettings.Load();
            RectTransform root = UiFactory.CreateFullPanel(parent, "SettingsPanel",
                new Color(0.07f, 0.07f, 0.09f, 0.97f));
            UiTransitions.PopIn(root, 0.28f);

            Text title = UiFactory.CreateText(root, "SettingsTitle",
                L.Get("settings_title"), 32, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            UiFactory.SetRect(title.rectTransform, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(700f, 46f));
            title.rectTransform.pivot = new Vector2(0.5f, 1f);

            Button close = UiFactory.CreateButton(root, "SettingsClose",
                L.Get("close"), 18, UiFactory.PanelLight,
                () => { DestroyRoot(root); if (onClose != null) onClose(); });
            UiFactory.SetRect(close.GetComponent<RectTransform>(),
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f),
                new Vector2(90f, 42f));
            UiFactory.CreateBackButton(root,
                () => { DestroyRoot(root); if (onClose != null) onClose(); });

            float y = -150f;

            // BGM 볼륨
            AddLabel(root, L.Get("bgm_volume"), y);
            Text bgmValue = AddValueLabel(root, Percent(GameSettings.BgmVolume), y);
            Slider bgm = UiFactory.CreateSlider(root, "BgmSlider",
                GameSettings.BgmVolume, v =>
                {
                    GameSettings.BgmVolume = v;
                    bgmValue.text = Percent(v);
                    GameSettings.ApplyAudio();
                    GameSettings.Save();
                });
            PlaceControl(bgm.GetComponent<RectTransform>(), y);
            y -= 64f;

            // 효과음 볼륨
            AddLabel(root, L.Get("sfx_volume"), y);
            Text sfxValue = AddValueLabel(root, Percent(GameSettings.SfxVolume), y);
            Slider sfx = UiFactory.CreateSlider(root, "SfxSlider",
                GameSettings.SfxVolume, v =>
                {
                    GameSettings.SfxVolume = v;
                    sfxValue.text = Percent(v);
                    GameSettings.ApplyAudio();
                    GameSettings.Save();
                });
            PlaceControl(sfx.GetComponent<RectTransform>(), y);
            // Preview once on release instead of playing a sound at every slider step.
            var preview = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            preview.callback.AddListener(_ => SoundManager.Ensure().PlayImpact("metal1", .42f));
            sfx.gameObject.AddComponent<EventTrigger>().triggers.Add(preview);
            y -= 64f;

            // 음소거
            Toggle mute = UiFactory.CreateToggle(root, "MuteToggle",
                L.Get("mute"), GameSettings.Muted, on =>
                {
                    GameSettings.Muted = on;
                    GameSettings.ApplyAudio();
                    GameSettings.Save();
                });
            PlaceRow(mute.GetComponent<RectTransform>(), y);
            y -= 64f;

            // 언어
            AddLabel(root, L.Get("language"), y);
            Button ko = UiFactory.CreateButton(root, "LangKo", "한국어", 19,
                L.IsEnglish ? UiFactory.PanelLight : UiFactory.Accent,
                () => ChangeLanguage(L.Korean, root, onLanguageChanged));
            PlaceHalfButton(ko.GetComponent<RectTransform>(), y, true);
            Button en = UiFactory.CreateButton(root, "LangEn", "English", 19,
                L.IsEnglish ? UiFactory.Accent : UiFactory.PanelLight,
                () => ChangeLanguage(L.English, root, onLanguageChanged));
            PlaceHalfButton(en.GetComponent<RectTransform>(), y, false);
            y -= 64f;

            // 해상도 (PC)
            AddLabel(root, L.Get("resolution"), y);
            Button res = null;
            res = UiFactory.CreateButton(root, "ResolutionButton",
                GameSettings.ResolutionLabel(), 19, UiFactory.PanelLight, () =>
                {
                    GameSettings.ResolutionIndex =
                        (GameSettings.ResolutionIndex + 1) %
                        GameSettings.Resolutions.Length;
                    res.GetComponentInChildren<Text>().text =
                        GameSettings.ResolutionLabel();
                    GameSettings.ApplyDisplay();
                    GameSettings.Save();
                });
            PlaceControl(res.GetComponent<RectTransform>(), y);
            y -= 64f;

            // 전체화면 (PC)
            Toggle fullscreen = UiFactory.CreateToggle(root, "FullscreenToggle",
                L.Get("fullscreen"), GameSettings.Fullscreen, on =>
                {
                    GameSettings.Fullscreen = on;
                    GameSettings.ApplyDisplay();
                    GameSettings.Save();
                });
            PlaceRow(fullscreen.GetComponent<RectTransform>(), y);
            y -= 56f;

            // 두루마리 대사 표시 on/off (반복 대사가 번거로울 때)
            Toggle dialogue = UiFactory.CreateToggle(root, "DialogueToggle",
                "대사 표시 (두루마리)", GameSettings.DialogueEnabled, on =>
                {
                    GameSettings.DialogueEnabled = on;
                    GameSettings.Save();
                });
            PlaceRow(dialogue.GetComponent<RectTransform>(), y);
            y -= 56f;

            // 군사·모사 자문 표시 on/off (기본 켜짐, 같은 도시에 있을 때만 조언)
            Toggle advisor = UiFactory.CreateToggle(root, "AdvisorToggle",
                "자문 표시 (군사·모사 조언)", GameSettings.AdvisorEnabled, on =>
                {
                    GameSettings.AdvisorEnabled = on;
                    GameSettings.Save();
                });
            PlaceRow(advisor.GetComponent<RectTransform>(), y);
            y -= 56f;

            Text note = UiFactory.CreateText(root, "ResolutionNote",
                L.Get("resolution_note"), 16, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            UiFactory.SetRect(note.rectTransform, new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(800f, 28f));
            note.rectTransform.pivot = new Vector2(0.5f, 1f);
            return root;
        }

        private static void ChangeLanguage(string language, RectTransform root,
            Action onLanguageChanged)
        {
            if (L.Language == language) return;
            L.SetLanguage(language);
            GameSettings.Save();
            DestroyRoot(root);
            if (onLanguageChanged != null) onLanguageChanged();
        }

        private static void DestroyRoot(RectTransform root)
        {
            if (root != null) UiTransitions.PopOutAndDestroy(root.gameObject);
        }

        private static string Percent(float v)
        {
            return Mathf.RoundToInt(Mathf.Clamp01(v) * 100f) + "%";
        }

        private static void AddLabel(RectTransform root, string label, float y)
        {
            Text text = UiFactory.CreateText(root, "Label_" + label, label, 20,
                UiFactory.TextMain);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax =
                new Vector2(0.5f, 1f);
            text.rectTransform.pivot = new Vector2(1f, 0.5f);
            text.rectTransform.anchoredPosition = new Vector2(-170f, y);
            text.rectTransform.sizeDelta = new Vector2(300f, 36f);
            text.alignment = TextAnchor.MiddleRight;
        }

        private static Text AddValueLabel(RectTransform root, string value, float y)
        {
            Text text = UiFactory.CreateText(root, "Value", value, 18,
                UiFactory.TextSub);
            text.rectTransform.anchorMin = text.rectTransform.anchorMax =
                new Vector2(0.5f, 1f);
            text.rectTransform.pivot = new Vector2(0f, 0.5f);
            text.rectTransform.anchoredPosition = new Vector2(240f, y);
            text.rectTransform.sizeDelta = new Vector2(80f, 36f);
            return text;
        }

        private static void PlaceControl(RectTransform rt, float y)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(40f, y);
            rt.sizeDelta = new Vector2(380f, 36f);
        }

        private static void PlaceRow(RectTransform rt, float y)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(40f, y);
            rt.sizeDelta = new Vector2(380f, 40f);
        }

        private static void PlaceHalfButton(RectTransform rt, float y, bool left)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(left ? -58f : 138f, y);
            rt.sizeDelta = new Vector2(184f, 42f);
        }
    }
}
