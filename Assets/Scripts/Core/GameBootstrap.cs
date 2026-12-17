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
            float unit=Mathf.Min(Screen.width,Screen.height);
            var track=UiFactory.CreatePanel(background,"Progress",new Color(.19f,.15f,.10f));
            track.sizeDelta=new Vector2(unit*.62f,Mathf.Max(4,unit*.007f));
            track.anchoredPosition=Vector2.down*(unit*.383f);
            var fill=UiFactory.CreateFullPanel(track,"Fill",new Color(1,.78f,.38f));
            var label=UiFactory.CreateText(background,"Loading","",Mathf.RoundToInt(unit*.026f),
                new Color(1,.89f,.7f),TextAnchor.MiddleCenter);
            label.rectTransform.sizeDelta=new Vector2(unit*.86f,unit*.045f);
            label.rectTransform.anchoredPosition=Vector2.down*(unit*.427f);
            void Report(int percent,string step)
            {
                fill.anchorMax=new Vector2(percent/100f,1);
                label.text=step+"   "+percent+"%";
            }
            Report(0,L.IsEnglish?"Loading officers":"장수 불러오는 중");
            yield return null;
            GameData loaded=null;
            yield return GameDataLoader.LoadAll(data=>loaded=data,error=>{
                Debug.LogError("[ThreeDragons] " + error);
                MainScreen.ShowMessage(L.F("data_load_failed",error));
            },Report);
            if(loaded!=null){
                var main=new GameObject("MainScreen").AddComponent<MainScreen>();
                yield return main.BuildStages(loaded,Report);
                Report(100,L.IsEnglish?"Ready":"준비 완료");
                yield return null;
            }
            Destroy(splash);
        }
    }
}
