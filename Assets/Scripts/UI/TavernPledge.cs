using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    public partial class TavernGamblingView
    {
        sealed class Security
        {
            public string name,kind;
            public ItemDef item;
            public int advance;
        }

        Officer borrower,lender;
        Security collateral;
        RectTransform offerList;
        bool offered,matchFinished;

        List<Security> Options()
        {
            var choices=new List<Security>();
            // Keep enough on both sides to contest at least one more stake.
            int limit=_state.PersonalGoldOf(lender.id)/2;
            if(limit<=0)return choices;
            foreach(var item in OfficerLife.ItemsOf(_state,borrower.id)){
                int credit=StakeDuelSession.ItemCollateralCredit(item);
                choices.Add(new Security{name="명품 · "+item.Name,item=item,advance=Math.Min(limit,credit)});
            }
            if(_state.OfficerFamilyHeldBy.ContainsKey(borrower.id))return choices;
            foreach(var spouse in MarriageSystem.SpousesOf(_state,borrower.id)){
                if(spouse.Rank!="primary" || MarriageSystem.SpouseAge(_state,spouse)<18 ||
                    _state.DeadOfficers.Contains(spouse.SpouseOfficerId))continue;
                string name=spouse.SpouseNameKo;
                if(!string.IsNullOrEmpty(spouse.SpouseOfficerId)&&_state.Data.OfficerById.TryGetValue(spouse.SpouseOfficerId,out var wife))
                    name=L.Name(wife);
                choices.Add(new Security{name="배우자 "+name,kind="wife",
                    advance=Math.Min(limit,StakeDuelSession.FamilyCollateralCredit("wife"))});
                break;
            }
            var child=MarriageSystem.AdultDaughterChild(_state,borrower.id);
            if(child!=null && _state.TurnCount-child.BirthTurn>=216 && !_state.DeadOfficers.Contains(child.OfficerId))
                choices.Add(new Security{name="성인 딸 "+child.NameKo,kind="daughter",
                    advance=Math.Min(limit,StakeDuelSession.FamilyCollateralCredit("daughter"))});
            return choices;
        }

        void OnBust()
        {
            if(collateral!=null){
                if(_state.PersonalGoldOf(borrower.id)==0)Forfeit();
                else Redeem();
                matchFinished=true;
                RefreshInfo();
                return;
            }
            if(offered)return;
            offered=true;
            borrower=_state.PersonalGoldOf(_gambler.id)==0?_gambler:_opponent;
            lender=borrower==_opponent?_gambler:_opponent;
            var choices=Options();
            if(choices.Count==0){matchFinished=true;return;}
            ShowDecisionButtons(null,null,null,"거절하고 마치기");
            _decisionDesc.text=L.Name(borrower)+"의 소지금 소진 · 담보 제의\n"+
                L.Name(lender)+"의 개인금에서 지급합니다. 원금을 갚으면 회수하고, 다시 소진하면 담보가 넘어갑니다.";
            var list=UiFactory.CreateScrollList(_decisionCardInner,"Collateral");
            offerList=(RectTransform)list.parent.parent;
            Place(offerList,0,-10,912,304);
            foreach(var choice in choices){
                string amount=choice.advance.ToString("N0")+"  ("+UnitsText(choice.advance)+")";
                var row=UiFactory.CreateButton(list,"Offer",choice.name+"    ·    "+amount+"    ·    "+
                    (borrower==_gambler?"제안하기":"수락하기"),19,UiFactory.PanelLight,()=>Accept(choice));
                row.gameObject.AddComponent<LayoutElement>().preferredHeight=64;
                var icon=UiFactory.CreatePanel(row.transform,"Credit",Color.white);
                Place(icon,-370,0,54,54);
                MoneyArt.Balance(icon.GetComponent<Image>(),choice.advance);
                icon.GetComponent<Image>().raycastTarget=false;
            }
        }

        static string UnitsText(int value)
        {
            var units=new List<string>();
            for(int i=2;i>=0;i--){
                int count=MoneyArt.Count(value,i);
                if(count>0)units.Add(MoneyArt.Names[i]+" "+count);
            }
            return string.Join(" · ",units);
        }

        void CloseOffers()
        {
            offerList.gameObject.SetActive(false);
            Destroy(offerList.gameObject);
            offerList=null;
            HideDecisionButtons();
        }

        void Accept(Security asset)
        {
            if(!offerList || collateral!=null || _state.PersonalGoldOf(borrower.id)!=0 ||
                !_state.SpendPersonalGold(lender.id,asset.advance))return;
            _state.AddPersonalGold(borrower.id,asset.advance);
            collateral=asset;
            CloseOffers();
            matchFloor=10;matchRounds=0;
            MatchStake(matchFloor);
            _resultText.text=asset.name+" 담보 · "+L.Name(borrower)+"에게 "+UnitsText(asset.advance)+" 지급";
            _state.AddLog(_resultText.text);
            _guestBubbleText.text="담보를 걸고 다시 겨뤄 보세.";
            RefreshInfo();
            var from=borrower==_gambler?_guestSeat:_playerSeat;
            var to=borrower==_gambler?_playerSeat:_guestSeat;
            int kind=asset.advance>=100?2:asset.advance>=10?1:0;
            RealFx.ArcFlight((RectTransform)transform,MoneyArt.Stack(kind,MoneyArt.Count(asset.advance,kind)),
                Color.white,from.anchoredPosition,to.anchoredPosition,60,115,.65f,()=>SoundManager.Ensure().PlaySfx("coin"),360);
        }

        bool Redeem()
        {
            if(!_state.SpendPersonalGold(borrower.id,collateral.advance)){
                _resultText.text="담보 원금 "+collateral.advance+"을 갚을 수 있어야 마칠 수 있습니다.";
                return false;
            }
            _state.AddPersonalGold(lender.id,collateral.advance);
            _resultText.text=L.Name(borrower)+" · 원금 "+collateral.advance+" 상환, "+collateral.name+" 회수";
            _state.AddLog(_resultText.text);
            collateral=null;
            return true;
        }

        void Forfeit()
        {
            if(collateral.item!=null){
                if(!_state.OfficerItems.TryGetValue(lender.id,out var owned))
                    _state.OfficerItems[lender.id]=owned=new HashSet<string>();
                if(_state.OfficerItems[borrower.id].Remove(collateral.item.Id))owned.Add(collateral.item.Id);
            }else{
                _state.OfficerFaction.TryGetValue(lender.id,out string faction);
                _state.OfficerFamilyHeldBy[borrower.id]=string.IsNullOrEmpty(faction)?"Neutral":faction;
                _state.OfficerFamilyHostageKind[borrower.id]=collateral.kind;
                _state.OfficerFamilyHostageSinceTurn[borrower.id]=_state.TurnCount;
                _state.OfficerFamilyBond[borrower.id]=Math.Max(-100,SpyStakeDuel.FamilyBondOf(_state,borrower.id)-20);
                _state.AddPairGrudge(borrower.id,lender.id,30);
                _state.AddTrust(lender.id,-4);
            }
            _resultText.text=L.Name(borrower)+" 재소진 · "+collateral.name+" 담보가 "+L.Name(lender)+"에게 넘어갔습니다.";
            _state.AddLog(_resultText.text);
            collateral=null;
        }
    }
}
