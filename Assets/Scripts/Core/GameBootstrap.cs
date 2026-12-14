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
        private void Start()
        {
            GameSettings.Load();
            GameSettings.ApplyDisplay();
            Debug.Log("[ThreeDragons] Game started. 데이터 로드 중...");
            StartCoroutine(GameDataLoader.LoadAll(
                data =>
                {
                    GameObject go = new GameObject("MainScreen");
                    go.AddComponent<MainScreen>().Build(data);
                },
                error =>
                {
                    Debug.LogError("[ThreeDragons] " + error);
                    MainScreen.ShowMessage(L.F("data_load_failed", error));
                }));
        }
    }
}
