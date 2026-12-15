using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 유명 여성(대교·소교·초선·두씨·변씨 등)이 판돈 담보 몰수나
    /// 포로/멸망 등으로 혼인관계가 될 때 한 번만 뜨는 특별 연출.
    /// 기존 초상화를 재사용하고 눈물은 코드 오버레이(반투명 물방울
    /// 도형이 볼을 타고 떨어지는 애니메이션)로 표현합니다.
    /// 이미지 생성이나 성적 묘사는 없습니다.
    /// </summary>
    public class MarriageSceneView : MonoBehaviour
    {
        private Action _onClose;
        private bool _closed;
        private readonly List<RectTransform> _tears =
            new List<RectTransform>();
        private readonly List<Image> _tearImages = new List<Image>();
        private readonly List<float> _tearPhase = new List<float>();
        private float _portraitSize;
        private float _time;

        public static MarriageSceneView Show(RectTransform parent,
            GameState state, PendingMarriageScene scene,
            Action onClose)
        {
            GameObject go = new GameObject("MarriageScene",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            MarriageSceneView view =
                go.AddComponent<MarriageSceneView>();
            view.Build(state, scene, onClose);
            Officer spouse = null;
            if (state != null && state.Data != null &&
                !string.IsNullOrEmpty(scene.SpouseOfficerId))
                state.Data.OfficerById.TryGetValue(
                    scene.SpouseOfficerId, out spouse);
            if (spouse != null)
                DialogueScroll.ShowContext(parent, "marriage", spouse);
            else
                DialogueScroll.Show(parent,
                    new List<DialogueLine> { new DialogueLine(
                        MarriageSystem.SceneSpouseName(state, scene),
                        DialogueLines.Pick("marriage", null).Text,
                        new CommonWomanProfile
                        {
                            FaceSeed = (scene.SpouseNameKey ?? "wife")
                                .GetHashCode(),
                        }) });
            return view;
        }

        private void Build(GameState state,
            PendingMarriageScene scene, Action onClose)
        {
            _onClose = onClose;
            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.95f);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.04f, 0.07f, 0.99f);

            Officer spouse = null;
            bool spouseIsOfficer = false;
            if (state != null && state.Data != null &&
                !string.IsNullOrEmpty(scene.SpouseOfficerId))
                spouseIsOfficer = state.Data.OfficerById
                    .TryGetValue(scene.SpouseOfficerId, out spouse);
            string spouseName =
                MarriageSystem.SceneSpouseName(state, scene);
            if (spouse == null)
            {
                // 두씨·추씨처럼 장수 데이터에 없는 인물은 이름만으로
                // 절차적 초상화(세력 색+첫 글자)를 씁니다.
                spouse = new Officer
                {
                    id = "",
                    name_ko = spouseName,
                    name_en = spouseName,
                    faction = "",
                    stats = new OfficerStats
                    {
                        leadership = 50, might = 40,
                        intelligence = 70, politics = 60,
                        charm = 90,
                    },
                };
            }

            Text title = UiFactory.CreateText(root, "Title",
                L.Get("marriage_scene_title"), 30, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            Place(title.rectTransform, 70f, 302f, 860f, 42f);

            // 초상화 왼쪽, 이름/대사/설명 오른쪽 카드 배치
            _portraitSize = 300f;
            RectTransform portraitRt;
            if (spouseIsOfficer)
            {
                // 장수 데이터에 있는 인물: 생성 초상화 우선,
                // 없으면 얼굴 실루엣 (OfficerPortraits 내부 처리)
                OfficerPortraitView portrait =
                    OfficerPortraits.Create(root, spouse,
                        _portraitSize);
                portraitRt = portrait.Rect;
            }
            else
            {
                // 장수 데이터에 없는 인물(두씨 등): 이름 해시 시드의
                // 여성 얼굴 절차 초상화 + 금테 프레임
                int seed = 5381;
                foreach (char c in spouseName ?? "")
                    seed = seed * 33 + c;
                CommonWomanPortraitView portrait =
                    CommonWomanPortraitView.Create(root,
                        _portraitSize, new CommonWomanProfile
                        {
                            FaceSeed = seed & 0x7fffffff,
                        });
                portraitRt =
                    portrait.GetComponent<RectTransform>();
            }
            Place(portraitRt, -320f, 45f, _portraitSize,
                _portraitSize);
            portraitRt.gameObject.SetActive(true);
            AddTearOverlay(portraitRt);

            Text name = UiFactory.CreateText(root, "Name",
                spouseName, 28, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            name.alignment = TextAnchor.MiddleLeft;
            Place(name.rectTransform, 185f, 150f, 640f, 38f);

            // 대사: "왜...어째서?!" (유명 여성은 고유 대사)
            Text line = UiFactory.CreateText(root, "Line",
                "\"" + L.Get(scene.LineKey) + "\"", 30,
                new Color(0.75f, 0.85f, 1f), TextAnchor.MiddleCenter);
            line.alignment = TextAnchor.MiddleLeft;
            Place(line.rectTransform, 185f, 90f, 640f, 72f);

            Officer holder = null;
            if (state != null && state.Data != null)
                state.Data.OfficerById.TryGetValue(
                    scene.HolderOfficerId ?? "", out holder);
            Text desc = UiFactory.CreateText(root, "Desc",
                L.F("marriage_scene_desc", spouseName,
                    holder != null ? L.Name(holder) : "",
                    MarriageSystem.RankName(scene.Rank)), 18,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            desc.alignment = TextAnchor.MiddleLeft;
            Place(desc.rectTransform, 185f, 5f, 640f, 80f);

            // 닫기는 뒤로 버튼 하나로 통일 (하단 닫기 중복 제거)
            UiFactory.CreateBackButton(root, Close);
        }

        /// <summary>
        /// 초상화 위에 눈물 오버레이를 얹습니다. 양쪽 눈 아래
        /// 눈물 자국(얇은 반투명 선)과 떨어지는 물방울(마름모
        /// 도형)이 반복 애니메이션됩니다. 얼굴 위치는 상반신
        /// 초상화 기준 근사치입니다.
        /// </summary>
        private void AddTearOverlay(RectTransform portrait)
        {
            float size = _portraitSize;
            float[] eyeX = { -0.135f, 0.135f };
            for (int side = 0; side < eyeX.Length; side++)
            {
                // 눈물 자국
                RectTransform streak = UiFactory.CreatePanel(portrait,
                    "TearStreak" + side,
                    new Color(0.65f, 0.80f, 1f, 0.35f));
                streak.anchorMin = streak.anchorMax =
                    new Vector2(0.5f, 0.5f);
                streak.pivot = new Vector2(0.5f, 1f);
                streak.anchoredPosition = new Vector2(
                    eyeX[side] * size, size * 0.20f);
                streak.sizeDelta = new Vector2(
                    Mathf.Max(3f, size * 0.018f), size * 0.30f);
                streak.GetComponent<Image>().raycastTarget = false;

                // 떨어지는 물방울 3개씩 (위상 차이)
                for (int i = 0; i < 3; i++)
                {
                    RectTransform drop = UiFactory.CreatePanel(
                        portrait, "TearDrop" + side + "_" + i,
                        new Color(0.70f, 0.85f, 1f, 0.85f));
                    drop.anchorMin = drop.anchorMax =
                        new Vector2(0.5f, 0.5f);
                    drop.pivot = new Vector2(0.5f, 0.5f);
                    float dropSize = size * 0.045f;
                    drop.sizeDelta = new Vector2(dropSize * 0.7f,
                        dropSize * 1.4f);
                    drop.localRotation =
                        Quaternion.Euler(0f, 0f, 45f);
                    Image img = drop.GetComponent<Image>();
                    img.raycastTarget = false;
                    // x 위치를 phase와 함께 기억하기 위해 이름 대신
                    // anchoredPosition.x를 유지하고 y만 움직입니다.
                    drop.anchoredPosition = new Vector2(
                        eyeX[side] * size, size * 0.20f);
                    _tears.Add(drop);
                    _tearImages.Add(img);
                    _tearPhase.Add(i / 3f + side * 0.17f);
                }
            }
        }

        private void Update()
        {
            if (_tears.Count == 0) return;
            _time += Time.deltaTime;
            float top = _portraitSize * 0.20f;
            float bottom = -_portraitSize * 0.12f;
            for (int i = 0; i < _tears.Count; i++)
            {
                float cycle = _time * 0.45f + _tearPhase[i];
                float t = cycle - Mathf.FloorToInt(cycle);
                RectTransform drop = _tears[i];
                if (drop == null) continue;
                drop.anchoredPosition = new Vector2(
                    drop.anchoredPosition.x,
                    Mathf.Lerp(top, bottom, t));
                // 떨어질수록 옅어집니다.
                Color c = _tearImages[i].color;
                c.a = 0.85f * (1f - t * 0.75f);
                _tearImages[i].color = c;
            }
        }

        private void Close()
        {
            if (_closed) return;
            _closed = true;
            UiTransitions.PopOutAndDestroy(gameObject);
            if (_onClose != null) _onClose();
        }

        private static void Place(RectTransform rt, float x, float y,
            float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }
    }
}
