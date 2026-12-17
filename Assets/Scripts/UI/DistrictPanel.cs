using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ThreeDragons.Core;
using ThreeDragons.Data;

namespace ThreeDragons.UI
{
    public static class DistrictPanel
    {
        static readonly Color Ink=new Color(.064f,.082f,.10f);
        static readonly Color Tile=new Color(.12f,.16f,.19f);
        static readonly Color Gold=new Color(1,.79f,.4f);
        static readonly Color Jade=new Color(.38f,.85f,.71f);
        static string T(string ko,string en)=>L.IsEnglish?en:ko;

        // Fractions are measured from the left and bottom of each row.
        static void Fit(RectTransform rt,float x,float y,float w,float h,float pad=0)
        {
            rt.anchorMin=new Vector2(x,y);
            rt.anchorMax=new Vector2(x+w,y+h);
            rt.offsetMin=Vector2.one*pad;
            rt.offsetMax=-Vector2.one*pad;
        }

        static RectTransform Box(RectTransform parent,string name,Color color,float x,float y,float w,float h,float pad=0)
        {
            var box=UiFactory.CreatePanel(parent,name,color);
            Fit(box,x,y,w,h,pad);
            box.GetComponent<Image>().raycastTarget=false;
            return box;
        }

        static Text Label(RectTransform parent,string value,int size,Color color,float x,float y,float w,float h,
            TextAnchor align=TextAnchor.MiddleLeft)
        {
            var text=UiFactory.CreateText(parent,"Label",value,size,color,align);
            Fit(text.rectTransform,x,y,w,h);
            text.resizeTextForBestFit=true;
            text.resizeTextMinSize=12;
            text.resizeTextMaxSize=size;
            text.raycastTarget=false;
            return text;
        }

        static void Picture(RectTransform parent,Sprite sprite,float x,float y,float w,float h)
        {
            var image=Box(parent,"Art",Color.white,x,y,w,h).GetComponent<Image>();
            image.preserveAspect=true;
            image.sprite=sprite;
        }

        static void Gauge(RectTransform parent,float x,float y,float w,float amount,Color color)
        {
            var rail=Box(parent,"Rail",Ink,x,y,w,.07f);
            Box(rail,"Fill",color,0,0,Mathf.Clamp01(amount),1);
        }

        static void Number(RectTransform parent,int index,MenuIcon icon,string name,string value,float fraction=-1)
        {
            var card=Box(parent,"Metric",Tile,.34f+index%2*.33f,index<2?.5f:0,.33f,.5f,3);
            Picture(card,MenuIcons.Get(icon),.045f,.16f,.21f,.68f);
            Label(card,name,18,UiFactory.TextMain,.31f,.54f,.66f,.4f);
            Label(card,value,32,Gold,.31f,.13f,.66f,.45f).fontStyle=FontStyle.Bold;
            if(fraction>=0)Gauge(card,.31f,.08f,.62f,fraction,Jade);
        }

        public static void Show(RectTransform parent, CityState city, DistrictIntel report, string message="")
        {
            var overlay=UiFactory.CreateFullPanel(parent,"DistrictReport",Ink);
            UiFactory.CreateBackButton(overlay,()=>Object.Destroy(overlay.gameObject));
            var title=UiFactory.CreateText(overlay,"Title",L.Name(city.Def)+"   /   "+
                L.YearMonthText(report.Year,report.Month),24,Gold,TextAnchor.MiddleCenter);
            title.rectTransform.anchorMin=title.rectTransform.anchorMax=new Vector2(.5f,1);
            title.rectTransform.anchoredPosition=new Vector2(0,-34);
            title.rectTransform.sizeDelta=new Vector2(600,48);
            var content=UiFactory.CreateScrollList(overlay,"Report");
            var frame=(RectTransform)content.parent.parent;
            UiFactory.Stretch(frame);
            frame.offsetMin=new Vector2(38,24);
            frame.offsetMax=new Vector2(-38,-70);
            frame.GetComponent<Image>().color=Ink;
            content.parent.GetComponent<Image>().color=Ink;
            var layout=content.GetComponent<VerticalLayoutGroup>();
            layout.childForceExpandHeight=false;
            layout.spacing=8;
            RectTransform Row(float height){
                var row=UiFactory.CreatePanel(content,"Row",Color.clear);
                row.gameObject.AddComponent<LayoutElement>().preferredHeight=height;
                return row;
            }
            void Section(string label,int count=-1){
                var strip=Row(38);
                Box(strip,"Line",Gold,0,.12f,.004f,.76f);
                Label(strip,label,21,Gold,.016f,0,.8f,1).fontStyle=FontStyle.Bold;
                if(count>=0)Label(strip,count.ToString("N0"),22,Gold,.82f,0,.16f,1,TextAnchor.MiddleRight);
            }
            RectTransform Banner(string art,string label){
                var row=Row(192);
                var scene=Box(row,"Scene",Color.white,0,0,.34f,1,3);
                var pic=scene.GetComponent<Image>();
                pic.sprite=ArtLoader.LoadSprite("DistrictArt/"+art);
                var band=Box(scene,"Caption",new Color(.025f,.04f,.06f,.88f),0,0,1,.22f);
                Label(band,label,21,Gold,.05f,0,.9f,1);
                return row;
            }
            void People(string label,List<DistrictIntel.Entry> list,bool loyalty){
                Section(label,list.Count);
                RectTransform row=null;
                for(int i=0;i<list.Count;i++){
                    var e=list[i];
                    if(i%3==0)row=Row(loyalty?96:72);
                    var card=Box(row,"Officer",Tile,(i%3)/3f,0,1f/3,1,3);
                    var face=ArtLoader.LoadSprite(e.Portrait);
                    Picture(card,face?face:MenuIcons.Get(MenuIcon.Officers),.018f,.055f,.216f,.89f);
                    Label(card,e.Name,21,UiFactory.TextMain,.26f,loyalty?.56f:0,.38f,loyalty?.44f:1);
                    if(!loyalty)continue;
                    Label(card,T("충성 ","Loyalty ")+e.Loyalty,17,Gold,.61f,.56f,.34f,.44f,TextAnchor.MiddleRight);
                    Gauge(card,.26f,.48f,.69f,e.Loyalty/100f,Jade);
                    Label(card,T("배우자 ","Spouses ")+e.Spouses+"    "+T("자녀 ","Children ")+e.Children,
                        16,UiFactory.TextSub,.26f,.04f,.68f,.38f);
                    if(string.IsNullOrEmpty(e.Family))continue;
                    var hit=card.GetComponent<Image>();
                    hit.raycastTarget=true;
                    var button=card.gameObject.AddComponent<Button>();
                    button.targetGraphic=hit;
                    UiPolish.Attach(button);
                    button.onClick.AddListener(()=>ChoiceSheet.Show(overlay,e.Name,e.Family,new List<(string,System.Action)>()));
                }
            }
            if(!string.IsNullOrWhiteSpace(message))
                Label(Row(50),message,18,UiFactory.TextMain,0,0,1,1,TextAnchor.MiddleCenter);
            // Earlier saves contain only the text captured on the mission date.
            if(report.Format==0){
                foreach(string row in (report.Text??"").Split('\n'))
                    if(!string.IsNullOrWhiteSpace(row))Label(Row(55),row,19,UiFactory.TextMain,0,0,1,1);
                return;
            }
            if((report.Areas&District.Office)!=0){
                var row=Banner(report.Palace?"Palace":"Office",report.Palace?T("궁전","Palace"):T("관청","Office"));
                Number(row,0,MenuIcon.Commerce,T("보유 금","Gold"),report.Gold.ToString("N0"));
                Number(row,1,MenuIcon.Cultivate,T("보유 쌀","Rice"),report.Rice.ToString("N0"));
                Number(row,2,MenuIcon.Market,T("월 금 수입","Gold / month"),"+"+report.GoldFlow.ToString("N0"));
                Number(row,3,MenuIcon.Develop,T("월 쌀 생산","Rice / month"),"+"+report.RiceFlow.ToString("N0"));
                if(report.GrainAid>0)
                    Label(Row(44),T("수도 군량 지원금 +","Capital grain aid +")+report.GrainAid.ToString("N0"),19,Gold,0,0,1,1);
                if(report.ReserveMonths>0){
                    Label(Row(44),T("비축 목표 ","Reserve ")+report.ReserveMonths+
                        T("개월   ·   월 소비 "," mo   ·   Rations ")+report.Rations+
                        T("   ·   미지급 군량 ","   ·   Shortfall ")+report.GrainShortage,19,UiFactory.TextMain,0,0,1,1);
                    Label(Row(44),T("최근 거래   쌀 ","Last trade   Rice ")+report.GrainTrade.ToString("+#,0;-#,0;0")+
                        T("   금 ","   Gold ")+report.GrainGold.ToString("+#,0;-#,0;0")+
                        T("   ·   판매 상납금 ","   ·   Sales tax ")+report.GrainTax,19,Gold,0,0,1,1);
                }
                var indicators=Row(65);
                void Stat(int i,string label,int value){
                    var box=Box(indicators,"Stat",Tile,i/3f,0,1f/3,1,3);
                    Label(box,label,18,UiFactory.TextMain,.05f,.23f,.6f,.7f);
                    Label(box,value.ToString(),23,Gold,.68f,.23f,.27f,.7f,TextAnchor.MiddleRight);
                    Gauge(box,.05f,.14f,.9f,value/100f,Jade);
                }
                Stat(0,T("발전도","Development"),report.Development);
                Stat(1,T("민심","Morale"),report.Morale);
                Stat(2,T("치안","Security"),report.Security);
            }
            void Economy(bool farm,int level,int income){
                var row=Banner(farm?"FarmArt":"Market",farm?T("농장","Farm"):T("시장","Market"));
                var icon=farm?MenuIcon.Cultivate:MenuIcon.Commerce;
                var card=Box(row,"Production",Tile,.34f,0,.66f,1,3);
                Picture(card,MenuIcons.Get(icon),.04f,.22f,.14f,.56f);
                Label(card,farm?T("개간도","Cultivation"):T("상업도","Commerce"),20,UiFactory.TextMain,.23f,.56f,.28f,.3f);
                Label(card,level+" / 100",34,Gold,.23f,.28f,.31f,.32f);
                Gauge(card,.23f,.16f,.28f,level/100f,Jade);
                Label(card,farm?T("월 쌀 생산","Rice / month"):T("월 금 수입","Gold / month"),20,UiFactory.TextMain,.62f,.56f,.36f,.3f);
                Label(card,"+"+income.ToString("N0"),39,Jade,.62f,.23f,.36f,.4f);
            }
            if((report.Areas&District.Farm)!=0)Economy(true,report.Cultivation,report.RiceFlow);
            if((report.Areas&District.Market)!=0)Economy(false,report.Commerce,report.GoldFlow);
            if((report.Areas&District.Barracks)!=0){
                var row=Banner("Army",T("병영","Barracks"));
                var army=Box(row,"Garrison",Tile,.34f,0,.66f,1,3);
                Picture(army,MenuIcons.Get(MenuIcon.War),.04f,.22f,.14f,.56f);
                Label(army,T("주둔 병력","Garrison"),20,UiFactory.TextMain,.23f,.56f,.3f,.3f);
                Label(army,report.Troops.ToString("N0"),40,Gold,.23f,.22f,.34f,.4f);
                Label(army,T("훈련도","Training"),20,UiFactory.TextMain,.6f,.56f,.36f,.3f);
                Label(army,report.Training.ToString("0.#")+" / 100",32,Gold,.6f,.27f,.36f,.36f);
                Gauge(army,.6f,.14f,.32f,report.Training/100f,Jade);
                Section(T("병종","Formation"));
                for(int i=0;i<report.Units.Length;i++){
                    int n=report.Units[i];
                    float share=(float)n/Mathf.Max(1,report.Troops);
                    var unit=Row(43);
                    Label(unit,L.Get(EconomyUnits.UnitKeys[i]),19,UiFactory.TextMain,.02f,0,.2f,1);
                    var bar=Box(unit,"Track",Tile,.225f,.32f,.5f,.36f);
                    Box(bar,"Share",i%2==0?Jade:Gold,0,0,share,1);
                    Label(unit,n.ToString("N0"),22,Gold,.73f,0,.13f,1,TextAnchor.MiddleRight);
                    Label(unit,(share*100).ToString("0.#")+"%",17,UiFactory.TextSub,.87f,0,.11f,1,TextAnchor.MiddleRight);
                }
            }
            if((report.Areas&District.Office)!=0){
                People(T("소속 장수","Officers"),report.Officers,true);
                People(T("재야 장수","Free officers"),report.Free,false);
                People(T("수감 장수","Prisoners"),report.Prisoners,false);
            }
        }
    }
}
