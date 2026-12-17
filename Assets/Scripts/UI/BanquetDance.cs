using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    // One transparent pass for the entire ensemble.
    public sealed class BanquetDance : MonoBehaviour
    {
        readonly TavernDancer[] troupe=new TavernDancer[3];
        Camera lens;
        RenderTexture target;
        Material silk;
        float elapsed,next;

        public static void Show(Transform parent)
        {
            var go=new GameObject("Banquet dance",typeof(RectTransform),typeof(RawImage));
            var rect=(RectTransform)go.transform;
            rect.SetParent(parent,false);
            rect.sizeDelta=new Vector2(840,272);
            rect.anchoredPosition=new Vector2(0,136);
            go.GetComponent<RawImage>().raycastTarget=false;
            go.AddComponent<BanquetDance>().Build();
        }

        void Build()
        {
            lens=new GameObject("Banquet lens",typeof(Camera)).GetComponent<Camera>();
            lens.enabled=false;
            lens.transform.position=Vector3.down*605;
            lens.orthographic=true;
            lens.orthographicSize=1.05f;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.clear;
            lens.cullingMask=1<<30;
            lens.farClipPlane=8;
            lens.allowHDR=false;
            lens.targetTexture=target=new RenderTexture(840,272,24);
            GetComponent<RawImage>().texture=target;
            silk=new Material(Resources.Load<Shader>("SilkDance/Silk"));
            for(int i=0;i<3;i++){
                troupe[i]=new TavernDancer(lens.transform,false,silk);
                troupe[i].Root.localPosition=new Vector3((i-1)*1.96f,-.98f,4);
            }
            Paint();
        }
        void Update()
        {
            elapsed+=Time.unscaledDeltaTime;
            if(elapsed>=next)Paint();
        }
        void Paint()
        {
            next=elapsed+1f/24;
            for(int i=0;i<3;i++)troupe[i].Pose(elapsed+.38f*i,0,0);
            lens.Render();
        }
        void OnDestroy()
        {
            if(lens){lens.targetTexture=null;Destroy(lens.gameObject);}
            if(target){target.Release();Destroy(target);}
            if(silk)Destroy(silk);
        }
    }
}
