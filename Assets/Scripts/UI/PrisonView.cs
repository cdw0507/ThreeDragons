using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 감옥 화면. 구속된 포로가 창살 뒤 감방에 초상화로 보이고,
    /// 플레이어/도시 무장이 찾아가 등용을 요청할 수 있습니다.
    /// 수감이 오래될수록 원한이 자연히 내려가 등용 확률이 오릅니다.
    /// 해방·몸값·보석금·처형도 여기서 정합니다. 처형하면 실제로
    /// 사망합니다.
    /// </summary>
    public static class PrisonView
    {
        public static void Show(RectTransform parent, GameState state,
            City city, Action<string> onClose)
        {
            if (parent == null || state == null || city == null)
                return;
            GameObject go = new GameObject("PrisonModal",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform root = go.GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            Image bg = go.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.04f, 0.07f, 0.98f);

            Text title = UiFactory.CreateText(root, "Title",
                L.Name(city) + " — " + L.Get("prison_title") +
                " · " + L.F("prison_capacity",
                    state.PrisonOccupancyOf(city.id),
                    state.PrisonCapacityOf(city.id)),
                28, UiFactory.Accent, TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            title.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0, -18);
            title.rectTransform.sizeDelta = new Vector2(1100, 40);

            RectTransform listRoot = UiFactory.CreatePanel(root,
                "PrisonListRoot", UiFactory.Panel);
            listRoot.anchorMin = new Vector2(0.5f, 0.5f);
            listRoot.anchorMax = new Vector2(0.5f, 0.5f);
            listRoot.pivot = new Vector2(0.5f, 0.5f);
            listRoot.anchoredPosition = new Vector2(0, -30);
            listRoot.sizeDelta = new Vector2(980, 560);
            RectTransform content = UiFactory.CreateScrollList(
                listRoot, "PrisonList");
            UiFactory.Stretch(content.parent.parent
                as RectTransform);

            string status = "";
            Action rebuild = null;
            rebuild = () =>
            {
                for (int i = content.childCount - 1; i >= 0; i--)
                    UnityEngine.Object.Destroy(
                        content.GetChild(i).gameObject);
                if (!string.IsNullOrEmpty(status))
                    AddInfo(content, status);
                List<string> prisoners =
                    state.PrisonersInCity(city.id);
                if (prisoners.Count == 0)
                    AddInfo(content, L.Get("prison_empty"));
                Officer visitor = Visitor(state, city);
                foreach (string id in prisoners)
                {
                    Officer o;
                    if (!state.Data.OfficerById.TryGetValue(id, out o))
                        continue;
                    string capturedId = id;
                    string captor;
                    state.PrisonerOf.TryGetValue(id, out captor);
                    int chance = state.PrisonerRecruitChance(
                        captor, o, visitor);
                    // 감방 행: 초상화 + 창살
                    RectTransform cell = UiFactory.CreatePanel(
                        content, "Cell_" + id,
                        new Color(0.10f, 0.10f, 0.14f, 1f));
                    LayoutElement cellLayout = cell.gameObject
                        .AddComponent<LayoutElement>();
                    cellLayout.preferredHeight = 96f;
                    OfficerPortraitView portrait =
                        OfficerPortraits.Create(cell, o, 84f);
                    RectTransform prt = portrait.Rect;
                    prt.anchorMin = prt.anchorMax =
                        new Vector2(0f, 0.5f);
                    prt.pivot = new Vector2(0f, 0.5f);
                    prt.anchoredPosition = new Vector2(48f, 0f);
                    for (int b = 0; b < 5; b++)
                    {
                        RectTransform bar = UiFactory.CreatePanel(
                            cell, "Bar" + b,
                            new Color(0.35f, 0.36f, 0.42f, 1f));
                        bar.anchorMin = bar.anchorMax =
                            new Vector2(0f, 0.5f);
                        bar.pivot = new Vector2(0.5f, 0.5f);
                        bar.anchoredPosition =
                            new Vector2(16f + b * 16f, 0f);
                        bar.sizeDelta = new Vector2(5f, 92f);
                        bar.GetComponent<Image>().raycastTarget =
                            false;
                    }
                    int release;
                    state.PrisonerReleaseTurn.TryGetValue(id,
                        out release);
                    string sentence = release >= 0
                        ? L.F("prison_sentence",
                            Math.Max(0, release - state.TurnCount),
                            state.PrisonBailAmount(id))
                        : L.Get("prison_indefinite");
                    Text info = UiFactory.CreateText(cell, "Info",
                        L.F("prison_row", L.Name(o),
                            state.PrisonMonthsOf(id),
                            state.GrudgeOf(id), chance) +
                        "\n" + L.StatLine(o) + "\n" + sentence,
                        16, UiFactory.TextMain,
                        TextAnchor.MiddleLeft);
                    info.rectTransform.anchorMin =
                        new Vector2(0f, 0f);
                    info.rectTransform.anchorMax =
                        new Vector2(1f, 1f);
                    info.rectTransform.offsetMin =
                        new Vector2(104f, 4f);
                    info.rectTransform.offsetMax =
                        new Vector2(-10f, -4f);

                    if (captor == state.PlayerFactionId)
                    {
                        if (visitor != null)
                            AddButton(content,
                                L.F("prison_recruit_visit",
                                    L.Name(visitor)) + " " +
                                L.F("success_chance", chance),
                                UiFactory.Accent, () =>
                                {
                                    status = state
                                        .RecruitPrisonerInPrison(
                                            capturedId, visitor,
                                            new System.Random());
                                    rebuild();
                                });
                        AddButton(content,
                            L.Get("prisoner_release"),
                            UiFactory.PanelLight, () =>
                            {
                                status = state.ReleasePrisoner(
                                    capturedId);
                                rebuild();
                            });
                        AddButton(content,
                            L.F("prisoner_ransom",
                                state.PrisonerRansomAmount(o)),
                            UiFactory.PanelLight, () =>
                            {
                                status = state.DecidePrisonerChoice(
                                    capturedId, "ransom",
                                    new System.Random());
                                rebuild();
                            });
                        AddButton(content,
                            L.Get("prisoner_execute"),
                            new Color(0.45f, 0.18f, 0.18f), () =>
                            {
                                status = state.DecidePrisonerChoice(
                                    capturedId, "execute",
                                    new System.Random());
                                rebuild();
                            });
                    }
                    else
                    {
                        string origin;
                        state.PrisonerOrigin.TryGetValue(id,
                            out origin);
                        if (origin == state.PlayerFactionId)
                        {
                            int bail = state.PrisonBailAmount(id);
                            if (bail >= 0)
                                AddButton(content,
                                    L.F("prison_bail", bail),
                                    UiFactory.Accent, () =>
                                    {
                                        status = state
                                            .PayPrisonBail(capturedId);
                                        rebuild();
                                    });
                            AddButton(content,
                                L.F("prisoner_ransom",
                                    state.PrisonerRansomAmount(o)),
                                UiFactory.PanelLight, () =>
                                {
                                    status = state
                                        .DecidePrisonerChoice(
                                            capturedId, "ransom",
                                            new System.Random());
                                    rebuild();
                                });
                        }
                    }
                }
            };
            rebuild();
            UiFactory.CreateBackButton(root, () =>
            {
                UnityEngine.Object.Destroy(go);
                if (onClose != null) onClose(status);
            });
        }

        /// <summary>감옥 방문 무장: 플레이어 장수 우선, 없으면 그
        /// 도시 아군 중 매력 최고, 없으면 군주.</summary>
        private static Officer Visitor(GameState state, City city)
        {
            Officer best = null;
            foreach (Officer o in state.OfficersOf(
                         state.PlayerFactionId))
            {
                string cityId;
                if (!state.OfficerCity.TryGetValue(o.id, out cityId) ||
                    cityId != city.id ||
                    state.PrisonerOf.ContainsKey(o.id)) continue;
                if (state.IsPlayerOfficer(o.id)) return o;
                if (best == null || (o.stats != null &&
                    best.stats != null &&
                    o.stats.charm > best.stats.charm)) best = o;
            }
            return best ?? state.RulerOf(state.PlayerFactionId);
        }

        private static void AddInfo(RectTransform content,
            string label)
        {
            Text text = UiFactory.CreateText(content, "Info", label,
                17, UiFactory.TextSub, TextAnchor.MiddleLeft);
            LayoutElement layout = text.gameObject
                .AddComponent<LayoutElement>();
            layout.preferredHeight = 44f;
        }

        private static void AddButton(RectTransform content,
            string label, Color color, Action onClick)
        {
            Button b = UiFactory.CreateButton(content, "Row", label,
                17, color, () => { if (onClick != null) onClick(); });
            LayoutElement layout = b.gameObject
                .AddComponent<LayoutElement>();
            layout.preferredHeight = 46f;
        }
    }
}
