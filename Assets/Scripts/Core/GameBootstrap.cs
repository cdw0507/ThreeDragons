using ThreeDragons.Data;
using ThreeDragons.UI;
using UnityEngine;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 게임 시작점. 첫 씬의 빈 오브젝트에 붙이면 데이터 로드 후
    /// 장수 목록 / 지도 화면이 코드로 생성되어 표시됩니다.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        private System.Collections.IEnumerator Start()
        {
            GameSettings.Load();
            GameSettings.ApplyDisplay();
            Debug.Log("[ThreeDragons] Game started. 데이터 로드 중...");
            var splash = new GameObject("Studio", typeof(Canvas));
            var canvas = splash.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;
            var background = UiFactory.CreateFullPanel((RectTransform)splash.transform,
                "Black", Color.black);
            var logo = new GameObject("DSL", typeof(UnityEngine.UI.RawImage))
                .GetComponent<UnityEngine.UI.RawImage>();
            logo.transform.SetParent(background, false);
            logo.texture = Resources.Load<Texture2D>("DSL");
            logo.rectTransform.sizeDelta = Vector2.one * Mathf.Min(Screen.width, Screen.height) * .68f;
            // Present a frame before synchronous data parsing and map construction.
            yield return null;
            yield return GameDataLoader.LoadAll(
                data =>
                {
                    GameObject go = new GameObject("MainScreen");
                    go.AddComponent<MainScreen>().Build(data);
                },
                error =>
                {
                    Debug.LogError("[ThreeDragons] " + error);
                    MainScreen.ShowMessage(L.F("data_load_failed", error));
                });
            Destroy(splash);
        }
    }
}
