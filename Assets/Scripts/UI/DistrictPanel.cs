using UnityEngine;
using UnityEngine.UI;
using ThreeDragons.Core;
using ThreeDragons.Data;

namespace ThreeDragons.UI
{
    public static class DistrictPanel
    {
        public static void Show(RectTransform parent, CityState city, DistrictIntel report, string message="")
        {
            var overlay=UiFactory.CreatePanel(parent,"DistrictReport",new Color(.025f,.05f,.08f,.98f));
            UiFactory.Stretch(overlay);
            UiFactory.CreateBackButton(overlay,()=>Object.Destroy(overlay.gameObject));
            var title=UiFactory.CreateText(overlay,"Title",L.Name(city.Def)+"  ·  "+
                L.YearMonthText(report.Year,report.Month)+(L.IsEnglish?"   District report":"   도시 조사 보고서"),
                23,UiFactory.Accent);
            title.rectTransform.anchorMin=title.rectTransform.anchorMax=new Vector2(.5f,1);
            title.rectTransform.anchoredPosition=new Vector2(0,-35);
            title.rectTransform.sizeDelta=new Vector2(760,50);
            var content=UiFactory.CreateScrollList(overlay,"Report");
            var frame=(RectTransform)content.parent.parent;
            UiFactory.Stretch(frame);
            frame.offsetMin=new Vector2(60,35);
            frame.offsetMax=new Vector2(-60,-75);
            foreach(string row in (message+"\n"+report.Text).Split('\n')){
                if(string.IsNullOrWhiteSpace(row))continue;
                var line=UiFactory.CreateText(content,"Line",row,19,UiFactory.TextMain,TextAnchor.MiddleLeft);
                line.horizontalOverflow=HorizontalWrapMode.Wrap;
                line.gameObject.AddComponent<LayoutElement>().minHeight=32;
            }
        }
    }
}
