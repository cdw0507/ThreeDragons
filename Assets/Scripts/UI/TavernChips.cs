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
        int BaseStake=>SlotMatch ? (_placed==0?_bet:previousBet) : 0;

        // Two columns per denomination. Keep the exact inventory even when the felt fills.
        void DrawStacks(int cell,RectTransform parent)
        {
            var pool=towers[cell]??(towers[cell]=new List<Image>());
            bool slot=cell==Pot;
            int used=0;
            for(int k=0;k<3;k++){
                int left=pieces[cell,k];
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
        readonly Text[] amounts=new Text[14], counts=new Text[3];
        readonly Image[] reserves=new Image[3];
        readonly Stack<int> history=new Stack<int>();
        RectTransform board, purse, floating;
        Text summary;
        int denomination=1, _placed, previousBet, pointer;
        static readonly Color Felt=new Color(.045f,.23f,.2f,.98f);

        long ChipPayout(int pocket)=>12L*stakes[pocket]+2L*stakes[12+pocket%2];

        void ClearChips()
        {
            if(_placed>0)_bet=previousBet;
            if(_placed>0)_resultText.text="";
            _placed=0;
            history.Clear();
            System.Array.Clear(pieces,0,pieces.Length);
            System.Array.Clear(stakes,0,stakes.Length);
            if(_stakeField)_stakeField.SetTextWithoutNotify(_bet.ToString());
        }

        void ChipAt(int cell,int kind)
        {
            if(_machine.Busy||_duelActive||matchFinished||(_roulette ? cell==Pot : cell!=Pot)||_gambler==null)return;
            int unit=MoneyArt.Units[kind];
            int max=_state.PersonalGoldOf(_gambler.id);
            if(!SlotMatch&&!_capital)max=Mathf.Min(max,CityStakeCap());
            if(_opponent!=null)max=Mathf.Min(max,_state.PersonalGoldOf(_opponent.id));
            if(manager!=null)max=Mathf.Min(max,RivalCash);
            if(SlotMatch)max=Mathf.Min(max,int.MaxValue/2);
            if(unit>max-_placed-BaseStake){
                _resultText.text="보유금 또는 판돈 상한을 확인하세요. 최대 "+max.ToString("N0");
                return;
            }
            if(_placed==0)previousBet=_bet;
            denomination=kind;
            history.Push(cell*3+kind);
            pieces[cell,kind]++;
            stakes[cell]+=unit;
            _placed+=unit;
            _bet=BaseStake+_placed;
            if(_stakeField)_stakeField.SetTextWithoutNotify(_bet.ToString());
            ShowPieces(cell);
            RefreshInfo();
            SoundManager.Ensure().PlaySfx(kind==0?"silverDrop":kind==1?"goldDrop":"barDrop");
        }

        void ShowPieces(int cell)
        {
            string title=cell==Pot?"판돈":cell==12?"홀":cell==13?"짝":(cell+1)+"번";
            _resultText.text=title+"   은화 ×"+pieces[cell,0]+"   금화 ×"+pieces[cell,1]+"   금괴 ×"+pieces[cell,2];
        }

        void UndoChip()
        {
            if(_machine.Busy||history.Count==0)return;
            int entry=history.Pop(),unit=MoneyArt.Units[entry%3];
            pieces[entry/3,entry%3]--;
            stakes[entry/3]-=unit;
            _placed-=unit;
            ShowPieces(entry/3);
            _bet=_placed==0?previousBet:BaseStake+_placed;
            if(_stakeField)_stakeField.SetTextWithoutNotify(_bet.ToString());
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
                    i%2==1?new Color(.51f,.095f,.08f):new Color(.09f,.07f,.09f),()=>ChipAt(n,denomination));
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
            var pot=UiFactory.CreateButton(board,"SlotPot","판돈 놓기",15,new Color(.09f,.36f,.25f),()=>ChipAt(Pot,denomination));
            slotPot=(RectTransform)pot.transform;
            Place(slotPot,132,0,146,74);
            potLabel=pot.GetComponentInChildren<Text>();
            potLabel.alignment=TextAnchor.LowerCenter;
            FitText(potLabel);
            for(int i=0;i<3;i++){
                int k=i;
                var chip=UiFactory.CreateButton(board,"Chip"+i,MoneyArt.Names[i]+" "+MoneyArt.Units[i],16,UiFactory.PanelLight,()=>{
                    denomination=k;
                    RefreshInfo();
                });
                Place((RectTransform)chip.transform,-278+136*i,-66,130,55);
                var label=chip.GetComponentInChildren<Text>();
                label.rectTransform.offsetMin=new Vector2(46,0);
                var coin=UiFactory.CreatePanel(chip.transform,"Token",Color.white);
                Place(coin,-40,0,47,47);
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
            purse=UiFactory.CreatePanel(root,"Holdings",Color.clear);
            Place(purse,364,-120,502,44);
            _gamblingControls.Add(purse.gameObject);
            for(int i=0;i<3;i++){
                float x=(i-1)*166;
                var r=UiFactory.CreatePanel(purse,"Denomination",Color.white);
                Place(r,x-55,0,42,42);
                reserves[i]=r.GetComponent<Image>();
                counts[i]=UiFactory.CreateText(purse,"Count","",16,UiFactory.Accent,TextAnchor.MiddleCenter);
                Place(counts[i].rectTransform,x+21,0,122,34);
                FitText(counts[i]);
            }
        }

        void RefreshChips(int gold)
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
                potLabel.text=_placed==0?"판돈 놓기":"합계 "+_bet.ToString("N0");
                DrawStacks(Pot,slotPot);
            }
            purse.gameObject.SetActive(visible);
            var screen=(RectTransform)_machine.transform;
            screen.localScale=Vector3.one*(table?.82f:slot?.86f:1);
            screen.anchoredPosition=new Vector2(-262,table?125:slot?52:0);
            Place(purse,364,table?-165:-120,502,44);
            foreach(var b in _betButtons)b.gameObject.SetActive(visible&&!table);
            Place(_resultText.rectTransform,364,-69,500,52);
            for(int i=0;i<3;i++){
                Place((RectTransform)board.Find("Chip"+i),-278+136*i,slot?0:-66,130,55);
                int count=MoneyArt.Count(gold,i);
                counts[i].text=MoneyArt.Names[i]+" × "+count.ToString("N0");
                reserves[i].sprite=MoneyArt.Stack(i,count);
                reserves[i].color=count==0?new Color(1,1,1,.34f):Color.white;
                board.Find("Chip"+i).GetComponentInChildren<Text>(true).color=i==denomination?UiFactory.Accent:UiFactory.TextMain;
            }
            if(!table)return;
            summary.text=_placed==0?new[]{"기본 배당","홀 ×2","짝 ×2"}[_parity]+"\n판돈 "+_bet.ToString("N0"):
                "배치한 칩\n합계 "+_placed.ToString("N0");
            for(int i=0;i<cells.Length;i++){
                DrawStacks(i,cells[i]);
                amounts[i].text=stakes[i]==0?"":stakes[i].ToString("N0");
            }
        }
    }
}
