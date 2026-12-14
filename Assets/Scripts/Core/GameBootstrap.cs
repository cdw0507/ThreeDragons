using UnityEngine;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 게임 시작점. 첫 씬의 빈 오브젝트에 붙여서 사용합니다.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            Debug.Log("[ThreeDragons] GameBootstrap awake.");
            // TODO: 매니저 초기화, 첫 화면 로드 등을 여기에 연결합니다.
        }

        private void Start()
        {
            Debug.Log("[ThreeDragons] Game started.");
        }
    }
}
