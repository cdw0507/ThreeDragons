using System;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 오토/패스 진행 엿보기 공용 화면.
    /// 기본은 완료율(%)과 스탑와치 경과시간이 돌아가는 패널이고,
    /// 클릭하면 실제 미니게임을 임무 장수가 능력치에 맞게 AI로
    /// 진행하는 모습을 엿볼 수 있습니다. 엿보기 중에도 진행은
    /// 계속되며, 닫으면 스탑와치로 복귀합니다. 완료 시 원래
    /// 패스 정산 콜백을 그대로 호출하므로 결과는 자동 결과와
    /// 일치하고 패스 상한 규칙도 그대로 유지됩니다.
    /// 잠입처럼 실제 미니게임 AI가 있는 경우는 해당 뷰가 자체
    /// 오버레이를 쓰며, 이 공용 화면은 나머지 미니게임의
    /// 자동 플레이 연출(장수 토큰이 작업 지점을 돌며 수행)을
    /// 담당합니다.
    /// </summary>
    public class AutoProgressView : MonoBehaviour
    {
        private Action _onDone;
        private Officer _officer;
        private int _stat = 50;
        private string _icon = "⚔";
        private float _elapsed;
        private float _duration = 8f;
        private bool _done;
        private bool _peeking;

        private RectTransform _watchPanel;
        private RectTransform _peekPanel;
        private Text _percentText;
        private Text _watchText;
        private Text _peekPercentText;
        private RectTransform _barFill;
        private RectTransform _token;
        private Text _tokenLabel;
        private readonly Vector2[] _stations =
        {
            new Vector2(-420, -120), new Vector2(-210, 90),
            new Vector2(0, -60), new Vector2(210, 110),
            new Vector2(420, -110),
        };

        public float Progress01
        {
            get
            {
                float t = Mathf.Clamp01(_elapsed / _duration);
                // 초반 빠르게, 끝에서 천천히 차오르는 완료율
                return 1f - (1f - t) * (1f - t);
            }
        }

        public static AutoProgressView Show(RectTransform parent,
            string title, Officer officer, int stat, string capLabel,
            string icon, Action onDone)
        {
            GameObject go = new GameObject("AutoProgress",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            AutoProgressView view =
                go.AddComponent<AutoProgressView>();
            view.Build(parent, title, officer, stat, capLabel,
                icon, onDone);
            return view;
        }

        private void Build(RectTransform parent, string title,
            Officer officer, int stat, string capLabel,
            string icon, Action onDone)
        {
            _officer = officer;
            _stat = Mathf.Clamp(stat, 1, 100);
            _icon = string.IsNullOrEmpty(icon) ? "⚔" : icon;
            _onDone = onDone;
            // 능력치가 높을수록 빨리 끝납니다 (약 5~12초)
            _duration = Mathf.Clamp(13.5f - _stat * 0.085f,
                5f, 12f);

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.05f, 0.08f, 0.55f);
            // 배경 클릭 = 엿보기 토글
            Button bgButton = gameObject.AddComponent<Button>();
            bgButton.onClick.AddListener(TogglePeek);

            BuildWatch(root, title, capLabel);
            BuildPeek(root, title);
            Refresh();
        }

        private void BuildWatch(RectTransform root, string title,
            string capLabel)
        {
            _watchPanel = UiFactory.CreatePanel(root, "Watch",
                new Color(0.08f, 0.09f, 0.14f, 0.97f));
            Place(_watchPanel, 0, 0, 640, 460);
            Button panelButton =
                _watchPanel.gameObject.AddComponent<Button>();
            panelButton.onClick.AddListener(TogglePeek);

            Text titleText = UiFactory.CreateText(_watchPanel,
                "Title", title, 26, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            Place(titleText.rectTransform, 0, 185, 600, 40);

            if (_officer != null)
            {
                OfficerPortraitView portrait =
                    OfficerPortraits.Create(_watchPanel, _officer,
                        120f);
                Place(portrait.GetComponent<RectTransform>(),
                    -200, 70, 120, 120);
            }
            Text who = UiFactory.CreateText(_watchPanel, "Who",
                (_officer != null ? L.Name(_officer) : "-") +
                "\n" + L.F("auto_stat", _stat) +
                (string.IsNullOrEmpty(capLabel)
                    ? "" : "\n" + capLabel),
                19, UiFactory.TextMain, TextAnchor.MiddleLeft);
            Place(who.rectTransform, 70, 70, 380, 120);

            _percentText = UiFactory.CreateText(_watchPanel,
                "Percent", "0%", 64, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            Place(_percentText.rectTransform, 0, -45, 500, 80);

            RectTransform barBg = UiFactory.CreatePanel(
                _watchPanel, "BarBg",
                new Color(0.16f, 0.17f, 0.22f, 1f));
            Place(barBg, 0, -105, 520, 22);
            _barFill = UiFactory.CreatePanel(barBg, "BarFill",
                UiFactory.Accent);
            _barFill.anchorMin = new Vector2(0f, 0.5f);
            _barFill.anchorMax = new Vector2(0f, 0.5f);
            _barFill.pivot = new Vector2(0f, 0.5f);
            _barFill.anchoredPosition = Vector2.zero;
            _barFill.sizeDelta = new Vector2(0, 22);

            _watchText = UiFactory.CreateText(_watchPanel,
                "Stopwatch", "⏱ 00:00.0", 30,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_watchText.rectTransform, 0, -150, 500, 42);

            Text hint = UiFactory.CreateText(_watchPanel, "Hint",
                L.Get("auto_peek_hint"), 17, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            Place(hint.rectTransform, 0, -175, 600, 28);

            Button peek = UiFactory.CreateButton(_watchPanel,
                "Peek", L.Get("auto_peek"), 19,
                UiFactory.PanelLight, TogglePeek);
            Place(peek.GetComponent<RectTransform>(),
                -150, -205, 260, 44);
            Button skip = UiFactory.CreateButton(_watchPanel,
                "Skip", L.Get("auto_finish_now"), 19,
                UiFactory.Accent, Complete);
            Place(skip.GetComponent<RectTransform>(),
                150, -205, 260, 44);
        }

        private void BuildPeek(RectTransform root, string title)
        {
            _peekPanel = UiFactory.CreatePanel(root, "Peek",
                new Color(0.07f, 0.10f, 0.09f, 0.98f));
            Place(_peekPanel, 0, 0, 1180, 640);
            Text titleText = UiFactory.CreateText(_peekPanel,
                "Title",
                L.F("auto_peeking", title,
                    _officer != null ? L.Name(_officer) : "-"),
                25, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(titleText.rectTransform, 0, 285, 1100, 38);
            _peekPercentText = UiFactory.CreateText(_peekPanel,
                "Percent", "", 24, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            Place(_peekPercentText.rectTransform, 0, 245, 800, 36);

            // 작업 지점들: 장수 토큰이 능력치 속도로 돌며 수행
            for (int i = 0; i < _stations.Length; i++)
            {
                Text station = UiFactory.CreateText(_peekPanel,
                    "Station" + i, _icon, 54,
                    new Color(1f, 0.9f, 0.55f, 0.9f),
                    TextAnchor.MiddleCenter);
                Place(station.rectTransform, _stations[i].x,
                    _stations[i].y, 110, 80);
                Text check = UiFactory.CreateText(_peekPanel,
                    "Check" + i, "✔", 34,
                    new Color(0.45f, 1f, 0.55f),
                    TextAnchor.MiddleCenter);
                check.name = "StationCheck" + i;
                Place(check.rectTransform, _stations[i].x + 42,
                    _stations[i].y + 42, 50, 44);
                check.gameObject.SetActive(false);
            }

            _token = UiFactory.CreatePanel(_peekPanel, "Token",
                new Color(0.10f, 0.11f, 0.16f, 0.95f));
            Place(_token, _stations[0].x, _stations[0].y, 92, 92);
            if (_officer != null)
            {
                OfficerPortraitView portrait =
                    OfficerPortraits.Create(_token, _officer, 84f);
                Place(portrait.GetComponent<RectTransform>(),
                    0, 0, 84, 84);
            }
            _tokenLabel = UiFactory.CreateText(_peekPanel,
                "TokenLabel",
                "▼ " + (_officer != null
                    ? L.Name(_officer) : "-"),
                17, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(_tokenLabel.rectTransform, _stations[0].x,
                _stations[0].y + 66, 220, 28);

            Button close = UiFactory.CreateButton(_peekPanel,
                "ClosePeek", L.Get("auto_peek_close"), 19,
                UiFactory.PanelLight, TogglePeek);
            Place(close.GetComponent<RectTransform>(),
                0, -285, 320, 50);
            _peekPanel.gameObject.SetActive(false);
        }

        private void TogglePeek()
        {
            if (_done) return;
            _peeking = !_peeking;
            _watchPanel.gameObject.SetActive(!_peeking);
            _peekPanel.gameObject.SetActive(_peeking);
            SoundManager.Ensure().PlaySfx("tick");
        }

        private void Update()
        {
            if (_done) return;
            _elapsed += Time.deltaTime;
            Refresh();
            if (_elapsed >= _duration) Complete();
        }

        private void Refresh()
        {
            float p = Progress01;
            int pct = Mathf.RoundToInt(p * 100f);
            if (_percentText != null)
                _percentText.text =
                    L.F("auto_progress", pct);
            if (_watchText != null)
            {
                int m = (int)(_elapsed / 60f);
                float s = _elapsed - m * 60f;
                _watchText.text = string.Format(
                    "⏱ {0:00}:{1:00.0}", m, s);
            }
            if (_barFill != null)
                _barFill.sizeDelta = new Vector2(520f * p, 22f);
            if (_peekPercentText != null)
                _peekPercentText.text =
                    L.F("auto_progress", pct) + " · ⏱ " +
                    string.Format("{0:00}:{1:00.0}",
                        (int)(_elapsed / 60f),
                        _elapsed % 60f);
            if (_peeking && _token != null)
            {
                // 진행률에 따라 작업 지점을 차례로 수행.
                // 능력치가 높을수록 지점 사이 이동이 빠르고
                // 머무는 시간이 짧습니다.
                float seg = p * (_stations.Length - 1);
                int idx = Mathf.Min(_stations.Length - 2,
                    Mathf.FloorToInt(seg));
                float frac = seg - idx;
                float moveFrac = Mathf.Clamp01(
                    frac * (0.55f + _stat / 90f));
                Vector2 pos = Vector2.Lerp(_stations[idx],
                    _stations[idx + 1], moveFrac);
                pos.y += Mathf.Abs(Mathf.Sin(
                    Time.time * (4f + _stat / 12f))) * 10f;
                Place(_token, pos.x, pos.y, 92, 92);
                Place(_tokenLabel.rectTransform, pos.x,
                    pos.y + 66, 220, 28);
                for (int i = 0; i < _stations.Length; i++)
                {
                    Transform check = _peekPanel.Find(
                        "StationCheck" + i);
                    if (check != null)
                        check.gameObject.SetActive(
                            p >= (float)i /
                                 (_stations.Length - 1) - 0.001f &&
                            i < _stations.Length - 1 || p >= 0.999f);
                }
            }
        }

        private void Complete()
        {
            if (_done) return;
            _done = true;
            Action done = _onDone;
            Destroy(gameObject);
            if (done != null) done();
        }

        private static void Place(RectTransform rt, float x,
            float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
