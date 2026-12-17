using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    internal static class ChoiceSheet
    {
        public static void Show(Transform root,string title,string info,List<(string label,Action run)> choices,
            int page=0,Action cancel=null)
        {
            var layer=UiFactory.CreateFullPanel(root,"Choices",new Color(0,0,0,.72f));
            layer.GetComponent<Image>().raycastTarget=true;

            void Place(RectTransform rt,float x,float y,float w,float h)
            {
                rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(.5f,.5f);
                rt.sizeDelta=new Vector2(w,h);
                rt.anchoredPosition=new Vector2(x,y);
            }
            var box=UiFactory.CreatePanel(layer,"Options",UiFactory.Panel);
            Place(box,0,0,720,520);
            Place(UiFactory.CreateText(box,"Title",title,26,UiFactory.Accent,TextAnchor.MiddleCenter).rectTransform,0,211,680,44);
            Place(UiFactory.CreateText(box,"Info",info,18,UiFactory.TextMain,TextAnchor.MiddleCenter).rectTransform,0,150,680,72);
            void Button(string label,float x,float y,float width,Action run)
            {
                var b=UiFactory.CreateButton(box,label,label,19,UiFactory.PanelLight,()=>{
                    layer.gameObject.SetActive(false);
                    UnityEngine.Object.Destroy(layer.gameObject);
                    run?.Invoke();
                });
                Place((RectTransform)b.transform,x,y,width,46);
            }
            for(int i=page*5;i<Math.Min(choices.Count,page*5+5);i++)
                Button(choices[i].label,0,76-(i%5)*55,610,choices[i].run);
            if(page>0)Button("이전",-220,-209,150,()=>Show(root,title,info,choices,page-1,cancel));
            if((page+1)*5<choices.Count)Button("다음",220,-209,150,()=>Show(root,title,info,choices,page+1,cancel));
            Button("닫기",0,-209,180,cancel);
        }
    }
}
