using System.Collections.Generic;
using ThreeDragons.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    public partial class TavernGamblingView
    {
        // Pockets 0..11 are numbered 1..12. The last two bets cover odd and even.
        const int Pot=14;
        readonly int[] stakes=new int[15];
        readonly int[,] pieces=new int[15,3];
        readonly List<Image>[] towers=new List<Image>[15];
        RectTransform slotPot;
        Text potLabel;
        int reserved,selected=-1;
        readonly Color[] feltColors=new Color[14];
        readonly List<Drop> falling=new List<Drop>();
        sealed class Drop
        {
            public int cell,kind,level;
            public Image token;
            public float height,speed;
            public bool hit;
        }

        void DropChip(int cell,int kind)
        {
            bool slot=cell==Pot;
            var parent=slot?slotPot:cells[cell];
            var token=UiFactory.CreatePanel(parent,"Falling",Color.white).GetComponent<Image>();
            token.sprite=MoneyArt.Stack(kind,1);
            token.raycastTarget=false;
            var drop=new Drop{cell=cell,kind=kind,level=pieces[cell,kind],token=token,height=slot?65:44};
            falling.Add(drop);
            Position(drop);
        }

        void Position(Drop d)
        {
            bool slot=d.cell==Pot;
            float size=slot?32:20;
            int column=Mathf.Min(1,(d.level-1)/5);
            float x=(slot?0:11)+(d.kind-1)*(slot?45:22)+column*size*.38f-3;
            float y=(slot?7:6)+column*4+Mathf.Min(4,d.level-1-column*5)*size*.094f;
            Place(d.token.rectTransform,x,y+d.height,size,size);
            d.token.rectTransform.localRotation=Quaternion.Euler(0,0,d.height*(d.kind==2?.18f:.65f));
        }

        void AnimateChips()
        {
            for(int i=falling.Count-1;i>=0;i--){
                var d=falling[i];
                float dt=Mathf.Min(.05f,Time.unscaledDeltaTime);
                d.speed+=4000*dt;
                d.height-=d.speed*dt;
                if(d.height<=0){
                    if(d.hit){
                        falling.RemoveAt(i);
                        Destroy(d.token.gameObject);
                        continue;
                    }
                    d.hit=true;
                    d.height=0;
                    d.speed*=(d.kind==2?-.13f:-.26f);
                    SoundManager.Ensure().PlaySfx(d.kind==0?"silverDrop":d.kind==1?"goldDrop":"barDrop");
                    DrawStacks(d.cell,d.cell==Pot?slotPot:cells[d.cell]);
                }
                Position(d);
            }
        }

        void CancelDrops(int cell=-1,int kind=-1)
        {
            for(int i=falling.Count-1;i>=0;i--){
                var d=falling[i];
                if(cell>=0 && (cell!=d.cell||kind!=d.kind||d.level<=pieces[cell,kind]))continue;
                d.token.gameObject.SetActive(false);
                Destroy(d.token.gameObject);
                falling.RemoveAt(i);
            }
        }

        void Refund()
        {
            if(reserved>0)_state.AddPersonalGold(_gambler.id,reserved);
            reserved=0;
        }

        void OnDestroy()=>Refund();

        // Two columns per denomination. Keep the exact inventory even when the felt fills.
        void DrawStacks(int cell,RectTransform parent)
        {
            var pool=towers[cell]??(towers[cell]=new List<Image>());
            bool slot=cell==Pot;
            int used=0;
            for(int k=0;k<3;k++){
                int left=pieces[cell,k];
                foreach(var d in falling)if(!d.hit && d.cell==cell && d.kind==k)left--;
                for(int column=0;column<2 && left>0;column++,left-=5){
                    if(used==pool.Count){
                        var image=UiFactory.CreatePanel(parent,"Stack",Color.white).GetComponent<Image>();
                        image.raycastTarget=false;
                        pool.Add(image);
                    }
                    var tile=pool[used++];
                    tile.enabled=true;
                    tile.sprite=MoneyArt.Stack(k,left);
                    float size=slot?32:20;
                    Place(tile.rectTransform,(slot?0:11)+(k-1)*(slot?45:22)+column*size*.38f-3,
                        (slot?7:6)+column*4+Mathf.Min(left,5)*size*.046875f,size,size);
                }
            }
            for(int j=used;j<pool.Count;j++)pool[j].enabled=false;
        }
        readonly RectTransform[] cells=new RectTransform[14];
        readonly Text[] amounts=new Text[14];
        readonly Stack<int> history=new Stack<int>();
        RectTransform board, floating;
        Text summary;
        int _placed, pointer;
        static readonly Color Felt=new Color(.045f,.23f,.2f,.98f);

        long ChipPayout(int pocket)=>12L*stakes[pocket]+2L*stakes[12+pocket%2];

        void ClearChips()
        {
            Refund();
            CancelDrops();
            _placed=0;
            history.Clear();
            System.Array.Clear(pieces,0,pieces.Length);
            System.Array.Clear(stakes,0,stakes.Length);
        }

        void ChipAt(int cell,int kind)
        {
            if(_machine.Busy||_duelActive||matchFinished||(_roulette ? cell==Pot : cell!=Pot)||_gambler==null)return;
            int unit=MoneyArt.Units[kind];
            if(cell<0){
                _resultText.text="먼저 번호 또는 홀·짝을 선택하세요.";
                return;
            }
            int max=_state.PersonalGoldOf(_gambler.id)+reserved;
            if(!SlotMatch&&!_capital)max=Mathf.Min(max,CityStakeCap());
            if(_opponent!=null)max=Mathf.Min(max,_state.PersonalGoldOf(_opponent.id));
            if(manager!=null)max=Mathf.Min(max,RivalCash);
            if(SlotMatch)max=Mathf.Min(max,int.MaxValue/2);
            if(unit>max-_placed || !_state.SpendPersonalGold(_gambler.id,unit)){
                _resultText.text="보유금 또는 판돈 상한을 확인하세요. 최대 "+max.ToString("N0");
                return;
            }
            reserved+=unit;
            if(_roulette)selected=cell;
            history.Push(cell*3+kind);
            pieces[cell,kind]++;
            stakes[cell]+=unit;
            _placed+=unit;
            _bet=_placed;
            DropChip(cell,kind);
            _resultText.text="";
            RefreshInfo();
        }

        void SelectPocket(int cell)
        {
            if(_machine.Busy)return;
            selected=cell;
            _resultText.text="";
            RefreshInfo();
        }

        void UndoChip()
        {
            if(_machine.Busy||reserved==0||history.Count==0)return;
            int entry=history.Pop(),unit=MoneyArt.Units[entry%3];
            pieces[entry/3,entry%3]--;
            stakes[entry/3]-=unit;
            _placed-=unit;
            reserved-=unit;
            _state.AddPersonalGold(_gambler.id,unit);
            CancelDrops(entry/3,entry%3);
            _resultText.text="";
            _bet=_placed;
            RefreshInfo();
        }

        void BuildChips(RectTransform root)
        {
            board=UiFactory.CreatePanel(root,"Felt",Felt);
            Place(board,-262,-222,700,212);
            _gamblingControls.Add(board.gameObject);
            for(int i=0;i<14;i++){
                int n=i;
                bool parity=i>=12;
                string name=parity?(i==12?"홀":"짝"):(i+1).ToString();
                var button=UiFactory.CreateButton(board,"Wager"+i,name,19,
                    parity?new Color(.08f,.31f,.26f):i==0?new Color(.05f,.35f,.28f):
                    i%2==1?new Color(.51f,.095f,.08f):new Color(.09f,.07f,.09f),()=>SelectPocket(n));
                feltColors[i]=button.image.color;
                var cell=cells[i]=(RectTransform)button.transform;
                Place(cell,parity?294:-294+98*(i%6),66-59*(parity?i-12:i/6),92,54);
                var label=button.GetComponentInChildren<Text>();
                label.text=parity?name:(i+1).ToString();
                label.alignment=TextAnchor.MiddleLeft;
                amounts[i]=UiFactory.CreateText(cell,"Amount","",13,UiFactory.Accent,TextAnchor.MiddleCenter);
                Place(amounts[i].rectTransform,15,-15,58,18);
                amounts[i].raycastTarget=false;
                FitText(amounts[i]);
            }
            var pot=UiFactory.CreateButton(board,"SlotPot","판돈 놓기",15,new Color(.09f,.36f,.25f),null);
            slotPot=(RectTransform)pot.transform;
            pot.transition=Selectable.Transition.None;
            pot.interactable=false;
            Place(slotPot,132,0,146,74);
            potLabel=pot.GetComponentInChildren<Text>();
            potLabel.alignment=TextAnchor.LowerCenter;
            FitText(potLabel);
            for(int i=0;i<3;i++){
                int k=i;
                var chip=UiFactory.CreateButton(board,"Chip"+i,MoneyArt.Units[i].ToString(),22,UiFactory.PanelLight,()=>{
                    ChipAt(_roulette?selected:Pot,k);
                });
                Place((RectTransform)chip.transform,-278+136*i,-66,130,55);
                var label=chip.GetComponentInChildren<Text>();
                label.rectTransform.offsetMin=new Vector2(46,0);
                var coin=UiFactory.CreatePanel(chip.transform,"Token",Color.white);
                Place(coin,-31,0,47,47);
                coin.GetComponent<Image>().sprite=MoneyArt.Stack(k,1);
                coin.GetComponent<Image>().raycastTarget=false;
                var trigger=chip.gameObject.AddComponent<EventTrigger>();
                void Bind(EventTriggerType type,System.Action<PointerEventData> action){
                    var e=new EventTrigger.Entry{eventID=type};
                    e.callback.AddListener(data=>action((PointerEventData)data));
                    trigger.triggers.Add(e);
                }
                void Move(PointerEventData e){
                    if(floating&&pointer==e.pointerId&&RectTransformUtility.ScreenPointToLocalPointInRectangle(
                        board,e.position,e.pressEventCamera,out var point))floating.anchoredPosition=point;
                }
                Bind(EventTriggerType.BeginDrag,e=>{
                    e.eligibleForClick=false;
                    if(floating||_machine.Busy)return;
                    pointer=e.pointerId;
                    floating=UiFactory.CreatePanel(board,"Moving chip",Color.white);
                    floating.sizeDelta=Vector2.one*58;
                    floating.GetComponent<Image>().sprite=MoneyArt.Stack(k,1);
                    floating.GetComponent<Image>().raycastTarget=false;
                    Move(e);
                });
                Bind(EventTriggerType.Drag,Move);
                Bind(EventTriggerType.EndDrag,e=>{
                    if(!floating||pointer!=e.pointerId)return;
                    Destroy(floating.gameObject);floating=null;
                    if(!_roulette){
                        if(RectTransformUtility.RectangleContainsScreenPoint(slotPot,e.position,e.pressEventCamera))ChipAt(Pot,k);
                        return;
                    }
                    for(int j=0;j<cells.Length;j++)
                        if(RectTransformUtility.RectangleContainsScreenPoint(cells[j],e.position,e.pressEventCamera)){
                            ChipAt(j,k);break;
                        }
                });
            }
            summary=UiFactory.CreateText(board,"Total","",15,UiFactory.Accent,TextAnchor.MiddleCenter);
            Place(summary.rectTransform,132,-65,143,56);
            var undo=UiFactory.CreateButton(board,"Undo","한 개 취소",15,UiFactory.PanelLight,UndoChip);
            Place((RectTransform)undo.transform,276,-51,125,32);
            var clear=UiFactory.CreateButton(board,"Clear","모두 회수",15,UiFactory.PanelLight,()=>{
                if(_machine.Busy)return;
                ClearChips();_resultText.text="";RefreshInfo();
            });
            Place((RectTransform)clear.transform,276,-86,125,30);
        }

        void RefreshChips()
        {
            if(!board||!_machine)return;
            bool visible=!_decisionCard||!_decisionCard.activeSelf;
            bool table=_roulette&&!_duelActive;
            bool slot=!_roulette&&!_duelActive;
            board.gameObject.SetActive((slot||table)&&visible);
            Place(board,-262,slot?-281:-222,700,slot?92:212);
            foreach(var cell in cells)cell.gameObject.SetActive(table);
            slotPot.gameObject.SetActive(slot);
            summary.gameObject.SetActive(table);
            Place((RectTransform)board.Find("Undo"),276,slot?18:-51,125,32);
            Place((RectTransform)board.Find("Clear"),276,slot?-18:-86,125,30);
            if(slot){
                potLabel.text=_placed==0?"판돈":"합계 "+_placed.ToString("N0");
                DrawStacks(Pot,slotPot);
            }

            var screen=(RectTransform)_machine.transform;
            screen.localScale=Vector3.one*(table?.82f:slot?.86f:1);
            screen.anchoredPosition=new Vector2(-262,table?125:slot?52:0);
            Place(_resultText.rectTransform,364,-107,500,124);
            for(int i=0;i<3;i++)
                Place((RectTransform)board.Find("Chip"+i),-278+136*i,slot?0:-66,130,55);
            if(!table)return;
            string target=selected<0?"칸 선택":selected==12?"홀":selected==13?"짝":(selected+1)+"번";
            summary.text=target+"\n합계 "+_placed.ToString("N0");
            for(int i=0;i<cells.Length;i++){
                cells[i].GetComponent<Image>().color=i==selected?new Color(.74f,.46f,.08f):feltColors[i];
                DrawStacks(i,cells[i]);
                amounts[i].text=stakes[i]==0?"":stakes[i].ToString("N0");
            }
        }
    }
}
