using System.Collections.Generic;
namespace ThreeDragons.Core
{
    public partial class GameState
    {
        public string CustodyId;
        public bool CustodyOffer;
        public readonly List<string> CustodyTalks=new List<string>();
        public bool InCustody => !GameOver && !string.IsNullOrEmpty(CustodyId) && PrisonerOf.ContainsKey(CustodyId);
        public void BeginCustody(string id)
        {
            ResetCustody();
            CustodyId=id;
        }
        void ResetCustody()
        {
            CustodyId=null;
            CustodyOffer=false;
            CustodyTalks.Clear();
        }
        public bool TalkInCustody(string other)
        {
            if(!InCustody || CustodyId==other || !PrisonerOf.ContainsKey(other) ||
                !PrisonerCity.TryGetValue(CustodyId,out var jail) ||
                !PrisonerCity.TryGetValue(other,out var there) || jail!=there ||
                CustodyTalks.Contains(other))return false;
            CustodyTalks.Add(other);
            OfficerLife.AddAffinity(this,CustodyId,other,1);
            return true;
        }
        void AdvanceCustody(string captor,int months)
        {
            CustodyTalks.Clear();
            if(!Factions.TryGetValue(captor,out var f) || !f.Alive ||
               !PrisonerCity.TryGetValue(CustodyId,out var jail) ||
               !Cities.TryGetValue(jail,out var c) || c.OwnerFactionId!=captor ||
               months>=4 || (PrisonerReleaseTurn.TryGetValue(CustodyId,out int due) && due>=0 && TurnCount+1>=due))
            {
                string id=CustodyId;
                PrisonerOrigin.TryGetValue(id,out var origin);
                ReleasePrisoner(id);
                if(origin!=null && Factions.TryGetValue(origin,out var home) && home.Alive) JoinFaction(id,origin,70);
            }
            else if(months==2) CustodyOffer=true;
        }
        public void AnswerCustodyOffer(bool accept)
        {
            if(!InCustody || !CustodyOffer)return;
            CustodyOffer=false;
            if(!accept)return;
            string id=CustodyId, side=PrisonerOf[id];
            if(!Factions.TryGetValue(side,out var f) || !f.Alive || CitiesOf(side).Count==0)return;
            ClearPrisoner(id);
            JoinFaction(id,side,45,true);
            OfficerPrisonerRecruitTurn[id]=TurnCount;
            if(IsPlayerOfficer(id)){
                PlayerFaction.IsPlayer=false;
                PlayerFactionId=side;
                f.IsPlayer=true;
            }
            AddLog(L.F("log_prisoner_join",L.Name(Data.OfficerById[id]),FactionName(side)));
        }
    }
}
