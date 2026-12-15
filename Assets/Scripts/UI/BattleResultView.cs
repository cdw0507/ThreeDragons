using System;
using System.Collections;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>전투 결과 패널에 표시할 데이터. MapView가 공격 전후 상태로 채웁니다.</summary>
    public class BattleReport
    {
        public string CityName;
        public Officer AttackerOfficer;
        public Officer DefenderOfficer;
        public string AttackerFactionName;
        public string DefenderFactionName;
        public Color AttackerColor;
        public Color DefenderColor;
        public int AttackerTroopsBefore;
        public int AttackerTroopsAfter;
        public int DefenderTroopsBefore;
        public int DefenderTroopsAfter;
        public bool AttackerWon;
        public string Message;
        public string SiegeDetail; // 사다리 설치/성벽 사격 희생 (없으면 null)
    }

    /// <summary>
    /// 공격 직후 뜨는 간단한 전투 결과 패널.
    /// 양측 장수 초상화와 병력 숫자가 단계적으로 줄어드는 연출만 합니다.
    /// </summary>
    public class BattleResultView : MonoBehaviour
    {
        private Text _attackerTroops;
        private Text _defenderTroops;
        private RectTransform _attackerBar;
        private RectTransform _defenderBar;
        private BattleReport _report;

        public static BattleResultView Show(RectTransform parent, BattleReport report,
            Action onClose)
        {
            if (report == null) report = new BattleReport();
            RectTransform root = UiFactory.CreateFullPanel(parent, "BattleResult",
                new Color(0.05f, 0.05f, 0.07f, 0.82f));
            BattleResultView view = root.gameObject.AddComponent<BattleResultView>();
            view.Build(root, report, onClose);
            SoundManager.Ensure().PlaySfx(
                report.AttackerWon ? "battle_win" : "battle_lose");
            DialogueScroll.ShowContext(parent,
                report.AttackerWon ? "battle_win" : "battle_lose",
                report.AttackerWon
                    ? report.AttackerOfficer : report.DefenderOfficer);
            return view;
        }

        private void Build(RectTransform root, BattleReport report, Action onClose)
        {
            _report = report;

            RectTransform panel = UiFactory.CreatePanel(root, "Panel", UiFactory.Panel);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0.5f, 0.5f);
            panel.sizeDelta = new Vector2(720f, 420f);

            Text title = UiFactory.CreateText(panel, "Title",
                L.F("battle_title", report.CityName,
                    L.Get(report.AttackerWon ? "attack_success" : "attack_failed")),
                32, report.AttackerWon ? UiFactory.Accent : UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            UiFactory.SetRect(title.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(0f, -24f), new Vector2(0f, 44f), true);

            // 왼쪽: 공격측 / 오른쪽: 수비측
            BuildSide(panel, true, report.AttackerOfficer,
                report.AttackerFactionName, report.AttackerColor, L.Get("attacker_side"),
                out _attackerTroops, out _attackerBar);
            BuildSide(panel, false, report.DefenderOfficer,
                report.DefenderFactionName, report.DefenderColor, L.Get("defender_side"),
                out _defenderTroops, out _defenderBar);

            Text vs = UiFactory.CreateText(panel, "Vs", "VS", 30,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            vs.rectTransform.anchorMin = vs.rectTransform.anchorMax =
                new Vector2(0.5f, 1f);
            vs.rectTransform.pivot = new Vector2(0.5f, 1f);
            vs.rectTransform.anchoredPosition = new Vector2(0f, -150f);
            vs.rectTransform.sizeDelta = new Vector2(80f, 40f);

            Text message = UiFactory.CreateText(panel, "Message", report.Message,
                18, UiFactory.TextSub, TextAnchor.MiddleCenter);
            UiFactory.SetRect(message.rectTransform, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(30f, -292f),
                new Vector2(-30f, 40f), true);

            if (!string.IsNullOrEmpty(report.SiegeDetail))
            {
                Text siege = UiFactory.CreateText(panel, "SiegeDetail",
                    report.SiegeDetail, 16, UiFactory.Accent,
                    TextAnchor.MiddleCenter);
                UiFactory.SetRect(siege.rectTransform, new Vector2(0f, 1f),
                    new Vector2(1f, 1f), new Vector2(30f, -332f),
                    new Vector2(-30f, 28f), true);
            }

            Button close = UiFactory.CreateButton(panel, "Close", L.Get("confirm"), 20,
                UiFactory.Accent, () =>
                {
                    Destroy(root.gameObject);
                    if (onClose != null) onClose();
                });
            close.GetComponent<RectTransform>().anchorMin =
                close.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0f);
            close.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0f);
            close.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, 20f);
            close.GetComponent<RectTransform>().sizeDelta = new Vector2(200f, 48f);

            StartCoroutine(AnimateTroops());
        }

        private void BuildSide(RectTransform panel, bool left, Officer officer,
            string factionName, Color factionColor, string role,
            out Text troopsText, out RectTransform bar)
        {
            float centerX = left ? -190f : 190f;

            OfficerPortraitView portrait = OfficerPortraits.Create(panel, officer, 110f);
            if (officer != null && !portrait.HasSprite)
                portrait.SetOfficer(officer, factionColor);
            RectTransform prt = portrait.Rect;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1f);
            prt.pivot = new Vector2(0.5f, 1f);
            prt.anchoredPosition = new Vector2(centerX, -84f);

            string name = officer != null
                ? L.Name(officer) + " (" + factionName + ")"
                : L.F("no_officer_suffix", factionName);
            Text nameText = UiFactory.CreateText(panel, role + "Name",
                role + " · " + name, 20, UiFactory.TextMain, TextAnchor.MiddleCenter);
            nameText.rectTransform.anchorMin = nameText.rectTransform.anchorMax =
                new Vector2(0.5f, 1f);
            nameText.rectTransform.pivot = new Vector2(0.5f, 1f);
            nameText.rectTransform.anchoredPosition = new Vector2(centerX, -204f);
            nameText.rectTransform.sizeDelta = new Vector2(320f, 28f);

            troopsText = UiFactory.CreateText(panel, role + "Troops", "", 24,
                UiFactory.Accent, TextAnchor.MiddleCenter);
            troopsText.rectTransform.anchorMin = troopsText.rectTransform.anchorMax =
                new Vector2(0.5f, 1f);
            troopsText.rectTransform.pivot = new Vector2(0.5f, 1f);
            troopsText.rectTransform.anchoredPosition = new Vector2(centerX, -236f);
            troopsText.rectTransform.sizeDelta = new Vector2(320f, 32f);

            RectTransform barBg = UiFactory.CreatePanel(panel, role + "BarBg",
                UiFactory.PanelLight);
            barBg.anchorMin = barBg.anchorMax = new Vector2(0.5f, 1f);
            barBg.pivot = new Vector2(0.5f, 1f);
            barBg.anchoredPosition = new Vector2(centerX, -274f);
            barBg.sizeDelta = new Vector2(280f, 14f);
            bar = UiFactory.CreatePanel(barBg, role + "Bar", factionColor);
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(1f, 1f);
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = Vector2.zero;
        }

        private IEnumerator AnimateTroops()
        {
            const float duration = 0.9f;
            float t = 0f;
            SetTroops(0f);
            while (t < duration)
            {
                t += Time.deltaTime;
                SetTroops(Mathf.Clamp01(t / duration));
                yield return null;
            }
            SetTroops(1f);
        }

        private void SetTroops(float ratio)
        {
            if (_report == null || _attackerTroops == null ||
                _defenderTroops == null || _attackerBar == null ||
                _defenderBar == null) return;
            int atk = Mathf.RoundToInt(Mathf.Lerp(
                _report.AttackerTroopsBefore, _report.AttackerTroopsAfter, ratio));
            int def = Mathf.RoundToInt(Mathf.Lerp(
                _report.DefenderTroopsBefore, _report.DefenderTroopsAfter, ratio));
            _attackerTroops.text = L.Get("troops") + " " + atk;
            _defenderTroops.text = L.Get("troops") + " " + def;
            _attackerBar.anchorMax = new Vector2(
                _report.AttackerTroopsBefore > 0
                    ? (float)atk / _report.AttackerTroopsBefore : 0f, 1f);
            _defenderBar.anchorMax = new Vector2(
                _report.DefenderTroopsBefore > 0
                    ? (float)def / _report.DefenderTroopsBefore : 0f, 1f);
        }
    }
}
