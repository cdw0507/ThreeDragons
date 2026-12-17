using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ThreeDragons.Core;
using V=UnityEngine.Vector3;

namespace ThreeDragons.UI
{
    public sealed partial class LuoyangView
    {
        bool inCell;
        V destination;
        public static LuoyangView OpenCell(RectTransform root,GameState s,Action wait,Action refresh)
        {
            var modal=UiFactory.CreatePanel(root,"Prison",new Color(.07f,.05f,.04f));
            UiFactory.Stretch(modal);
            var surface=new GameObject("Cell",typeof(RectTransform),typeof(RawImage));
            surface.transform.SetParent(modal,false);
            UiFactory.Stretch((RectTransform)surface.transform);
            Canvas.ForceUpdateCanvases();
            var v=surface.AddComponent<LuoyangView>();
            v.panel=modal;v.state=s;v.inCell=true;
            v.BuildCell(wait,refresh);
            v.stick=CityStick.Create(modal);
            return v;
        }

        void BuildCell(Action wait,Action refresh)
        {
            string id=state.CustodyId;
            var jail=state.PrisonerCity[id];
            city=state.Cities[jail];
            agent=state.Data.OfficerById[id];
            stage=new GameObject("Prison interior");
            stage.transform.position=Origin;
            var paint=Own(new Material(Resources.Load<Shader>("Luoyang")));
            Place("Cell block",Own(new LuoyangGeometry().Prison()),paint);
            pawn=Place("Captive",Own(new LuoyangGeometry().Person(0)),paint);
            playerModel=Equip(pawn,0,TavernDancer.ForOfficer(state,agent));
            playerModel.OfficerPose(0,0);
            destination=pawn.localPosition=new V(0,.11f,-2.4f);
            pawn.localRotation=Quaternion.Euler(0,180,0);
            eye=new GameObject("Prison camera",typeof(Camera)).GetComponent<Camera>();
            eye.transform.SetParent(stage.transform,false);
            eye.enabled=false;
            eye.cullingMask=1<<Layer;
            eye.orthographic=true;
            eye.aspect=Mathf.Max(1,panel.rect.width/Mathf.Max(1,panel.rect.height));
            eye.orthographicSize=Mathf.Max(5.8f,8.5f/eye.aspect);
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color(.105f,.083f,.075f);
            var rot=Quaternion.Euler(40,0,0);
            eye.transform.SetPositionAndRotation(Origin+V.up*.9f-rot*V.forward*35,rot);
            target=Own(new RenderTexture(1440,Mathf.RoundToInt(1440/eye.aspect),24));
            eye.targetTexture=target;
            GetComponent<RawImage>().texture=target;
            var bar=UiFactory.CreatePanel(panel,"Prison heading",new Color(.04f,.036f,.03f,.91f));
            bar.anchorMin=new Vector2(0,1);bar.anchorMax=Vector2.one;
            bar.sizeDelta=new Vector2(0,94);bar.anchoredPosition=Vector2.down*47;
            bar.GetComponent<Image>().raycastTarget=false;
            Text Caption(string value,float y,int size){
                var label=UiFactory.CreateText(panel,"Caption",value,size,UiFactory.Accent,TextAnchor.MiddleCenter);
                var t=label.rectTransform;
                t.anchorMin=t.anchorMax=new Vector2(.5f,1);
                t.anchoredPosition=new Vector2(0,y);t.sizeDelta=new Vector2(panel.rect.width-40,48);
                label.raycastTarget=false;
                label.gameObject.AddComponent<Shadow>();
                return label;
            }
            Caption(L.Name(city.Def)+T(" 관청 감옥  ·  "," Prison  ·  ")+L.Name(agent)+"  ·  "+L.YearMonthText(state.Year,state.Month),-27,23);
            status=Caption(T("방향키 또는 바닥을 눌러 이동   ·   수감자를 눌러 대화","Move with keys or tap the floor. Tap a prisoner to talk."),-68,17);
            int n=0;
            var body=Own(new LuoyangGeometry().Person(2));
            foreach(var other in state.PrisonersInCity(jail)){
                if(other==id || !state.Data.OfficerById.TryGetValue(other,out var o))continue;
                V p=new V(-5+2.5f*(n%5),.11f,.7f-1.8f*(n/5));n++;
                var inmate=Place(other,body,paint);
                Equip(inmate,n,TavernDancer.ForOfficer(state,o)).OfficerPose(n,0);
                inmate.localPosition=p;
                inmate.localRotation=Quaternion.Euler(0,180,0);
                AffinityHearts meter=null;
                var b=Chip(L.Name(o),()=>{
                    int before=OfficerLife.Affinity(state,id,other);
                    bool first=state.TalkInCustody(other);
                    int after=OfficerLife.Affinity(state,id,other);
                    if(before!=after)StartCoroutine(ShowBond(meter,before,after));
                    status.text=L.Name(o)+(first?T("  “밖에 나가면 술 한잔합시다.”","  “Let’s share a drink when we get out.”"):
                        T("  “이달에는 이야기를 충분히 나눴군요.”","  “Let’s talk again next month.”"))+
                        T("   친밀도 ","   Affinity ")+OfficerLife.Affinity(state,id,other);
                },116);
                b.navigation=new Navigation{mode=Navigation.Mode.None};
                var r=(RectTransform)b.transform;
                meter=new AffinityHearts(r,38);
                r.anchoredPosition=ScreenPoint(p+V.up*2.56f);
                var hit=UiFactory.CreatePanel(r,"Talk",Color.clear);
                hit.sizeDelta=new Vector2(78,100);hit.anchoredPosition=Vector2.down*60;
            }
            void Choice(string title,float x,Action answer){
                var button=Chip(title,()=>{if(finished)return; CloseView();answer();},194);
                button.navigation=new Navigation{mode=Navigation.Mode.None};
                var t=(RectTransform)button.transform;
                t.anchorMin=t.anchorMax=new Vector2(.5f,0);t.anchoredPosition=new Vector2(x,38);
            }
            if(state.CustodyOffer){
                status.text=state.FactionName(state.PrisonerOf[id])+T("에서 등용을 제안했습니다. 수락하면 이 장수의 소속이 바뀝니다."," offers service. Accepting changes this officer’s faction.");
                Choice(T("등용 수락","Accept"),-110,()=>{state.AnswerCustodyOffer(true);refresh();});
                Choice(T("거절하고 남기","Decline"),110,()=>{state.AnswerCustodyOffer(false);refresh();});
            }else Choice(T("한 달 보내기","Wait one month"),0,wait);
            eye.Render();
        }

        System.Collections.IEnumerator ShowBond(AffinityHearts meter,int before,int after)
        {
            for(float t=0;t<2.45f;t+=Time.unscaledDeltaTime){
                meter.Show(Mathf.SmoothStep(before,after,t/.62f),t);
                yield return null;
            }
            meter.Show(after,3);
        }

        void CellTap(PointerEventData e)
        {
            if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(panel,e.position,e.pressEventCamera,out var p))return;
            var ray=eye.ViewportPointToRay(new V(.5f+p.x/panel.rect.width,.5f+p.y/panel.rect.height,0));
            if(new Plane(V.up,Origin+V.up*.11f).Raycast(ray,out float t))destination=ray.GetPoint(t)-Origin;
        }
        void CellFrame()
        {
            if(!state.InCustody){CloseView();return;}
            if(panel.GetSiblingIndex()!=panel.parent.childCount-1)panel.SetAsLastSibling();
            var input=Movement();
            V dir=new V(input.x,0,input.y);
            V p=pawn.localPosition;
            if(dir!=V.zero)destination=p+dir*(4*Time.unscaledDeltaTime);
            destination=new V(Mathf.Clamp(destination.x,-6.6f,6.6f),.11f,Mathf.Clamp(destination.z,-3.9f,1));
            if(p==destination)return;
            pawn.localRotation=Quaternion.LookRotation(destination-p);
            pawn.localPosition=V.MoveTowards(p,destination,4*Time.unscaledDeltaTime);
            march+=V.Distance(p,pawn.localPosition)*4;
            playerModel.OfficerPose(Time.unscaledTime,pawn.localPosition==destination?0:Mathf.Sin(march));
            eye.Render();
        }
    }
}
