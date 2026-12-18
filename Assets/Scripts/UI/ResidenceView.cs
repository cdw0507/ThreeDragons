using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 개인 자택 화면. 직급에 따라 작은 방부터 궁궐급 전각까지
    /// 규모와 가구가 달라지고, 정실·측실·하녀·자녀가 각자 맡은
    /// 일을 하며 서 있습니다. 구성원을 누르면 얼굴 초상화 카드와
    /// 대화·선물·식사·외출·일 바꾸기 메뉴가 열립니다.
    /// 가족/가사 생활 표현만 사용하며 성적 묘사는 없습니다.
    /// </summary>
    public class ResidenceView : MonoBehaviour
    {
        private enum MemberKind
        {
            Primary, Secondary, Servant, Child,
            EmptyPrimary, EmptySecondary, EmptyServant,
        }

        private class Member
        {
            public string Key;
            public MemberKind Kind;
            public string Name;
            public string Relation;
            public string Stats;
            public SpouseRecord Spouse;
            public HouseholdServantRecord Servant;
            public ChildRecord Child;
            public bool IsEmpty
            {
                get
                {
                    return Kind == MemberKind.EmptyPrimary ||
                           Kind == MemberKind.EmptySecondary ||
                           Kind == MemberKind.EmptyServant;
                }
            }
        }

        private class AnimatedFigure
        {
            public RectTransform Root;
            public RectTransform Prop;
            public Vector2 Base;
            public float Phase;
        }

        private GameState _state;
        private City _city;
        private Officer _owner;
        private Action<string> _onClose;
        private RectTransform _content;
        private string _selectedKey;
        private string _status = "";
        private bool _closed;
        private readonly List<AnimatedFigure> _figures =
            new List<AnimatedFigure>();

        private static readonly string[] DutyKeys =
        {
            "residence_duty_ledger", "residence_duty_tea",
            "residence_duty_reception", "residence_duty_garden",
            "residence_duty_music", "residence_duty_sewing",
            "residence_duty_reading", "residence_duty_yard",
            "residence_duty_kitchen", "residence_duty_study",
            "residence_duty_play", "residence_duty_training",
        };

        private static readonly MenuIcon[] DutyIcons =
        {
            MenuIcon.Log, MenuIcon.Tavern, MenuIcon.Diplomacy,
            MenuIcon.Cultivate, MenuIcon.Train, MenuIcon.Develop,
            MenuIcon.Help, MenuIcon.Water, MenuIcon.Tavern,
            MenuIcon.Log, MenuIcon.NewOfficer, MenuIcon.Train,
        };

        public static ResidenceView Show(RectTransform parent,
            GameState state, City city, Action<string> onClose)
        {
            GameObject go = new GameObject("Residence",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            ResidenceView view = go.AddComponent<ResidenceView>();
            view.Build(state, city, onClose);
            return view;
        }

        private void Build(GameState state, City city,
            Action<string> onClose)
        {
            _state = state;
            _city = city;
            _onClose = onClose;
            _owner = ResolveOwner();
            ResolveHomeCity();

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.RegisterModal(root);
            root=TavernRoom.Facility(root,3,Close,_owner,state);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.09f, 0.10f, 0.99f);

            _content = UiFactory.CreatePanel(root, "Content",
                new Color(0f, 0f, 0f, 0f));
            UiFactory.Stretch(_content);
            _content.GetComponent<Image>().raycastTarget = false;


            Refresh();
        }

        private Officer ResolveOwner()
        {
            if (_state == null || _state.Data == null) return null;
            if (_state.PlayerOfficer != null)
                return _state.PlayerOfficer;
            FactionState faction = _state.PlayerFaction;
            Officer ruler;
            if (faction != null &&
                !string.IsNullOrEmpty(faction.RulerOfficerId) &&
                _state.Data.OfficerById.TryGetValue(
                    faction.RulerOfficerId, out ruler))
                return ruler;
            return null;
        }

        private void ResolveHomeCity()
        {
            if (_state == null || _state.Data == null ||
                _owner == null) return;
            string cityId;
            City home;
            if (_state.OfficerCity.TryGetValue(_owner.id, out cityId) &&
                _state.Data.CityById.TryGetValue(cityId, out home))
                _city = home;
        }

        private int ResidenceTier()
        {
            if (_state == null || _owner == null) return 0;
            return OfficerLife.HouseTier(_state, _owner.id);
        }

        private string RoleLabel()
        {
            if (_state == null || _owner == null)
                return L.Get("residence_role_officer");
            FactionState faction = _state.PlayerFaction;
            if (faction != null &&
                _owner.id == faction.RulerOfficerId)
                return L.Get("residence_role_ruler");
            if (_state.PlayerIsStrategist)
                return L.Get("residence_role_strategist");
            if (_state.PlayerIsAdvisor)
                return L.Get("residence_role_advisor");
            return _state.RankNameOf(_owner.id);
        }

        private readonly System.Random _recommendRandom = new System.Random();

        private void RosterButton(Transform root,string label,float x,float y,float width,Action click)
        {
            var b=UiFactory.CreateButton(root,"RosterAction",label,17,UiFactory.PanelLight,()=>click());
            Place((RectTransform)b.transform,x,y,width,46);
        }

        private void ShowRoster(int page, Member chosen=null, string role=null)
        {
            Refresh();
            var panel=UiFactory.CreateFullPanel(_content,"Household",new Color(.09f,.06f,.08f,1));
            var list=BuildMembers().FindAll(m=>m.Servant!=null || m.Spouse!=null);
            int pages=Math.Max(1,(list.Count+4)/5);
            page=Math.Min(page,pages-1);
            TextAt(panel,"Heading","인물 목록 · 가문 능력 비교    "+(page+1)+" / "+pages,
                0,303,900,48,26,UiFactory.Accent,TextAnchor.MiddleCenter);
            RosterButton(panel,"자택으로",495,304,160,Refresh);
            for (int i=0;i<5 && page*5+i<list.Count;i++)
            {
                var m=list[page*5+i];
                float y=222-78*i;
                var portrait=CreatePortrait(panel,m,68);
                Place(portrait,-510,y,68,68);
                TextAt(panel,"Name",m.Name+" · "+m.Relation,-355,y,228,64,17,
                    UiFactory.Accent,TextAnchor.MiddleCenter);
                var sv=m.Servant ?? MarriageSystem.HouseholdProfile(_state,m.Spouse);
                string stats=m.Stats;
                if (sv!=null)
                {
                    var a=MarriageSystem.CandidateStats(sv);
                    stats="매력 "+a.charm+"   지력 "+a.intelligence+"   정치 "+a.politics+
                        "   가사 "+sv.Housekeeping+"    |    예상 통솔 "+a.leadership+"   무력 "+a.might;
                    RosterButton(panel,"선택",490,y,144,()=>ShowRoster(page,m));
                }
                TextAt(panel,"Stats",stats,87,y,630,64,17,UiFactory.TextMain,TextAnchor.MiddleLeft);
            }
            if(page>0) RosterButton(panel,"이전",-490,-175,125,()=>ShowRoster(page-1));
            if(page+1<pages) RosterButton(panel,"다음",490,-175,125,()=>ShowRoster(page+1));
            if(chosen==null)
            {
                TextAt(panel,"Help",list.Count==0 ? "등록된 가족이 없습니다." :
                    "인물을 선택해 관계 변경 또는 장수 추천을 진행하세요.",0,-185,810,60,18,
                    UiFactory.TextMain,TextAnchor.MiddleCenter);
                return;
            }
            var selected=chosen.Servant;
            if(role==null)
            {
                TextAt(panel,"Selected",chosen.Name+" · "+chosen.Stats,0,-166,815,55,18,
                    UiFactory.Accent,TextAnchor.MiddleCenter);
                if(chosen.Kind!=MemberKind.Primary)
                    RosterButton(panel,"정실",-369,-257,225,()=>ShowRoster(page,chosen,"primary"));
                if(chosen.Kind!=MemberKind.Secondary)
                    RosterButton(panel,"측실",-123,-257,225,()=>ShowRoster(page,chosen,"secondary"));
                if(chosen.Servant==null)
                    RosterButton(panel,"하인",123,-257,225,()=>ShowRoster(page,chosen,"servant"));
                RosterButton(panel,"장수 추천",369,-257,225,()=>ShowRoster(page,chosen,"recommend"));
                return;
            }
            bool ruler=_state.OfficerFaction.TryGetValue(_owner.id,out string faction) &&
                _state.Factions.TryGetValue(faction,out FactionState f) && f.RulerOfficerId==_owner.id;
            string prompt=role=="recommend" ? (ruler ? "군주 권한으로 직접 임명합니다." :
                "군주 수락 확률 "+MarriageSystem.ApprovalChance(selected ?? MarriageSystem.HouseholdProfile(_state,chosen.Spouse))+"% · 거절 시 타국 재야 장수로 떠납니다.") :
                role=="servant" ? "하인으로 변경합니다." :
                role=="primary" && MarriageSystem.HasPrimary(_state,_owner.id) ?
                    "정실로 맞이하면 기존 정실은 측실이 됩니다." : MarriageSystem.RankName(role)+"로 맞이합니다.";
            TextAt(panel,"Confirm",chosen.Name+" · "+prompt+
                (role=="recommend" ? "\n임명되거나 타국으로 떠나면 가문 명단에서 제외됩니다." : ""),
                0,-177,820,84,18,UiFactory.Accent,TextAnchor.MiddleCenter);
            RosterButton(panel,"확정",-145,-270,245,()=>{
                _status=MarriageSystem.ChooseHouseholdRole(_state,_owner.id,selected,chosen.Spouse,role,_recommendRandom);
                _selectedKey=null;
                Refresh();
            });
            RosterButton(panel,"취소",145,-270,245,()=>ShowRoster(page,chosen));
        }

        private void Refresh()
        {
            if (_content == null) return;
            foreach (Transform child in _content)
                Destroy(child.gameObject);
            _figures.Clear();

            int tier = ResidenceTier();
            string ownerName = _owner != null
                ? L.Name(_owner) : L.Get("residence_role_officer");
            string cityName = _city != null ? L.Name(_city) : "";
            Text title = TextAt(_content, "Title",
                L.F("residence_title", cityName, ownerName),
                0f, 322f, 980f, 42f, 30, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            if (_owner != null)
                RosterButton(_content,"인물 목록",492,321,176,()=>ShowRoster(0));
            title.fontStyle = FontStyle.Bold;
            int stamina = _owner != null
                ? EconomyUnits.StaminaOf(_state, _owner.id) : 100;
            TextAt(_content, "Subtitle",
                L.F("residence_subtitle", RoleLabel(),
                    L.Get("residence_tier_" + tier),
                    _owner != null
                        ? _state.PersonalGoldOf(_owner.id) : 0,
                    stamina) + (_owner == null ? "" :
                    " · 자택 " + (4-tier) + "품 · 하인 " +
                    OfficerLife.ServantCount(_state,_owner.id) + "/" +
                    OfficerLife.ServantLimit(_state,_owner.id) + " · 취사 " +
                    OfficerLife.FedTroops(_state,_owner.id) + "명"),
                0f, 282f, 1120f, 30f, 17, UiFactory.TextSub,
                TextAnchor.MiddleCenter);

            DrawHouse(tier);
            List<Member> members = BuildMembers();
            DrawMembers(members, tier);

            Member selected = null;
            foreach (Member member in members)
                if (member.Key == _selectedKey) selected = member;
            if (selected != null) DrawMemberCard(selected);

            TextAt(_content, "Status", _status, 0f, -326f,
                1120f, 34f, 17, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
        }

        private List<Member> BuildMembers()
        {
            var members = new List<Member>();
            if (_state == null || _owner == null) return members;

            var spouses = MarriageSystem.SpousesOf(_state, _owner.id);
            bool hasPrimary = false;
            bool hasSecondary = false;
            foreach (SpouseRecord spouse in spouses)
            {
                bool primary = spouse.Rank == "primary";
                hasPrimary |= primary;
                hasSecondary |= !primary;
                string name = MarriageSystem.SpouseDisplayName(
                    _state, spouse);
                if (string.IsNullOrEmpty(name))
                    name = MarriageSystem.RankName(spouse.Rank);
                members.Add(new Member
                {
                    Key = "spouse|" + StableMemberId(
                        spouse.SpouseOfficerId, name,
                        spouse.SinceTurn, spouse.FaceSeed),
                    Kind = primary ? MemberKind.Primary
                        : MemberKind.Secondary,
                    Name = name,
                    Relation = MarriageSystem.RankName(spouse.Rank),
                    Stats = L.F("residence_stats_spouse",
                        MarriageSystem.EffectiveSpouseCharm(
                            _state, spouse),
                        MarriageSystem.EffectiveSpouseIntelligence(
                            _state, spouse),
                        MarriageSystem.EffectiveSpousePolitics(
                            _state, spouse),
                        MarriageSystem.EffectiveSpouseHousekeeping(
                            _state, spouse),
                        Math.Max(0, spouse.Children)),
                    Spouse = spouse,
                });
            }
            if (!hasPrimary)
                members.Insert(0, EmptyMember(
                    MemberKind.EmptyPrimary,
                    L.Get("residence_empty_primary")));
            if (!hasSecondary)
                members.Insert(Math.Min(1, members.Count),
                    EmptyMember(MemberKind.EmptySecondary,
                        L.Get("residence_empty_secondary")));

            var servants = MarriageSystem.ServantsOf(
                _state, _owner.id);
            foreach (HouseholdServantRecord servant in servants)
            {
                string name = MarriageSystem.ServantDisplayName(
                    servant);
                members.Add(new Member
                {
                    Key = "servant|" + StableMemberId(
                        "", name, servant.SinceTurn,
                        servant.FaceSeed),
                    Kind = MemberKind.Servant,
                    Name = name,
                    Relation = L.Get("residence_servant"),
                    Stats = L.F("residence_stats_servant",
                        Math.Max(0, servant.Charm),
                        Math.Max(0, servant.Intelligence),
                        Math.Max(0, servant.Politics),
                        Math.Max(0, servant.Housekeeping)),
                    Servant = servant,
                });
            }
            if (servants.Count == 0)
                members.Add(EmptyMember(MemberKind.EmptyServant,
                    L.Get("residence_empty_servant")));

            foreach (ChildRecord child in
                     MarriageSystem.ChildrenRecordsOf(
                         _state, _owner.id))
            {
                if (child == null || child.Matured) continue;
                string name = MarriageSystem.ChildDisplayName(child);
                int age = Math.Max(0, _state.Year - child.BirthYear);
                members.Add(new Member
                {
                    Key = "child|" + StableMemberId(
                        child.OfficerId, name, child.BirthTurn,
                        child.Potential),
                    Kind = MemberKind.Child,
                    Name = name,
                    Relation = L.Get("residence_child"),
                    Stats = L.F("residence_stats_child", age,
                        child.Potential, child.Leadership,
                        child.Might, child.Intelligence,
                        child.Politics, child.Charm),
                    Child = child,
                });
            }
            if (members.Count > 8)
                members.RemoveRange(8, members.Count - 8);
            return members;
        }

        private static Member EmptyMember(MemberKind kind, string name)
        {
            return new Member
            {
                Key = "empty|" + kind,
                Kind = kind,
                Name = name,
                Relation = name,
                Stats = L.Get("residence_empty_hint"),
            };
        }

        private static string StableMemberId(string officerId,
            string name, int turn, int seed)
        {
            if (!string.IsNullOrEmpty(officerId)) return officerId;
            return (name ?? "") + "|" + turn + "|" + seed;
        }

        private string StateKey(Member member)
        {
            return (_owner != null ? _owner.id : "") + "|" +
                   member.Key;
        }

        private int AffinityOf(Member member)
        {
            int value;
            if (_state != null &&
                _state.ResidenceAffinity.TryGetValue(
                    StateKey(member), out value))
                return Math.Max(0, Math.Min(100, value));
            if (member.Kind == MemberKind.Child) return 70;
            if (member.Kind == MemberKind.Servant) return 50;
            return 60;
        }

        private int[] DutyOptions(Member member)
        {
            switch (member.Kind)
            {
                case MemberKind.Primary:
                    return new[] { 0, 1, 2, 3 };
                case MemberKind.Secondary:
                    return new[] { 4, 5, 6, 3 };
                case MemberKind.Servant:
                    return new[] { 7, 8 };
                case MemberKind.Child:
                    return new[] { 9, 10, 11, 6 };
                default:
                    return new int[0];
            }
        }

        private int DutyOf(Member member)
        {
            int[] options = DutyOptions(member);
            if (options.Length == 0) return -1;
            if (member.Servant != null)
                return member.Servant.Duty == "kitchen" ? 8 : 7;
            int saved;
            if (_state != null &&
                _state.ResidenceDuty.TryGetValue(
                    StateKey(member), out saved))
                foreach (int option in options)
                    if (option == saved) return saved;
            return options[0];
        }

        private bool InteractionDone(Member member)
        {
            int turn;
            return _state != null &&
                   _state.ResidenceLastInteractionTurn.TryGetValue(
                       StateKey(member), out turn) &&
                   turn == _state.TurnCount;
        }

        private void DrawHouse(int tier)
        {
            float width = tier == 0 ? 760f : tier == 1 ? 980f
                : tier == 2 ? 1120f : 1200f;
            float height = tier == 0 ? 430f : tier == 1 ? 500f
                : 540f;
            float centerY = -28f;
            Color wall = tier == 3
                ? new Color(0.30f, 0.20f, 0.16f)
                : new Color(0.42f, 0.34f, 0.24f);
            Color floor = new Color(0.34f, 0.23f, 0.15f);
            Color wood = new Color(0.24f, 0.15f, 0.10f);
            Color paper = new Color(0.88f, 0.80f, 0.64f, 0.92f);

            // 집 본체와 지붕. 직급이 오를수록 폭·기둥·장식이 늘어납니다.
            PanelAt(_content, "HouseWall", wall, 0f, centerY,
                width, height);
            PanelAt(_content, "HouseFloor", floor, 0f,
                centerY - height * 0.36f, width, height * 0.28f);
            RectTransform roofL = PanelAt(_content, "RoofL",
                new Color(0.16f, 0.20f, 0.24f),
                -width * 0.25f, centerY + height * 0.54f,
                width * 0.58f, 42f);
            roofL.localRotation = Quaternion.Euler(0f, 0f, 7f);
            RectTransform roofR = PanelAt(_content, "RoofR",
                new Color(0.16f, 0.20f, 0.24f),
                width * 0.25f, centerY + height * 0.54f,
                width * 0.58f, 42f);
            roofR.localRotation = Quaternion.Euler(0f, 0f, -7f);
            PanelAt(_content, "Beam", wood, 0f,
                centerY + height * 0.43f, width * 0.96f, 24f);

            int pillars = tier == 0 ? 2 : tier == 1 ? 4
                : tier == 2 ? 5 : 6;
            for (int i = 0; i < pillars; i++)
            {
                float x = pillars == 1 ? 0f
                    : Mathf.Lerp(-width * 0.46f, width * 0.46f,
                        i / (float)(pillars - 1));
                PanelAt(_content, "Pillar_" + i,
                    tier == 3
                        ? new Color(0.55f, 0.18f, 0.14f) : wood,
                    x, centerY, 24f, height * 0.88f);
                PanelAt(_content, "Lantern_" + i,
                    new Color(0.95f, 0.62f, 0.22f, 0.92f),
                    x, centerY + height * 0.34f, 30f, 42f, true);
            }

            // 창호지와 병풍, 방 구분선
            int windows = tier + 2;
            for (int i = 0; i < windows; i++)
            {
                float x = Mathf.Lerp(-width * 0.36f,
                    width * 0.36f,
                    windows == 1 ? 0.5f : i / (float)(windows - 1));
                PanelAt(_content, "Window_" + i, paper, x,
                    centerY + height * 0.20f, 118f, 104f);
                PanelAt(_content, "WindowBarV_" + i, wood, x,
                    centerY + height * 0.20f, 5f, 104f);
                PanelAt(_content, "WindowBarH_" + i, wood, x,
                    centerY + height * 0.20f, 118f, 5f);
            }
            if (tier >= 1)
                PanelAt(_content, "PartitionL",
                    new Color(0f, 0f, 0f, 0.20f),
                    -width * 0.22f, centerY - 18f, 5f,
                    height * 0.72f);
            if (tier >= 2)
                PanelAt(_content, "PartitionR",
                    new Color(0f, 0f, 0f, 0.20f),
                    width * 0.24f, centerY - 18f, 5f,
                    height * 0.72f);

            // 바닥 판자, 양탄자, 탁자와 책장
            for (int i = 0; i < 7; i++)
                PanelAt(_content, "FloorLine_" + i,
                    new Color(0f, 0f, 0f, 0.16f), 0f,
                    centerY - height * 0.48f + i * 24f,
                    width * 0.96f, 3f);
            PanelAt(_content, "Rug",
                tier == 3
                    ? new Color(0.48f, 0.16f, 0.18f, 0.88f)
                    : new Color(0.30f, 0.38f, 0.34f, 0.82f),
                0f, centerY - height * 0.34f,
                width * (0.42f + tier * 0.07f), 76f);
            PanelAt(_content, "TableTop", wood, 0f,
                centerY - height * 0.18f, 250f + tier * 45f, 22f);
            PanelAt(_content, "TableLegL", wood, -105f - tier * 18f,
                centerY - height * 0.27f, 18f, 78f);
            PanelAt(_content, "TableLegR", wood, 105f + tier * 18f,
                centerY - height * 0.27f, 18f, 78f);
            PanelAt(_content, "TeaSet",
                new Color(0.78f, 0.84f, 0.80f), -52f,
                centerY - height * 0.13f, 58f, 30f, true);
            PanelAt(_content, "Ledger",
                new Color(0.88f, 0.82f, 0.66f), 58f,
                centerY - height * 0.13f, 82f, 24f);

            if (tier >= 1)
            {
                float shelfX = -width * 0.39f;
                PanelAt(_content, "Shelf", wood, shelfX,
                    centerY - 72f, 150f, 190f);
                Color[] books =
                {
                    new Color(0.55f, 0.25f, 0.22f),
                    new Color(0.25f, 0.42f, 0.48f),
                    new Color(0.72f, 0.58f, 0.28f),
                    new Color(0.38f, 0.52f, 0.34f),
                };
                for (int shelf = 0; shelf < 3; shelf++)
                    for (int book = 0; book < 5; book++)
                        PanelAt(_content,
                            "Book_" + shelf + "_" + book,
                            books[(shelf + book) % books.Length],
                            shelfX - 52f + book * 26f,
                            centerY - 128f + shelf * 56f,
                            18f, 42f);
            }
            if (tier >= 2)
            {
                // 오른쪽 정원: 잔디, 연못, 꽃과 나무
                PanelAt(_content, "Garden",
                    new Color(0.22f, 0.42f, 0.24f, 0.90f),
                    width * 0.39f, centerY - height * 0.30f,
                    width * 0.20f, 150f);
                PanelAt(_content, "Pond",
                    new Color(0.25f, 0.52f, 0.62f, 0.92f),
                    width * 0.40f, centerY - height * 0.34f,
                    150f, 58f, true);
                for (int i = 0; i < 9; i++)
                    PanelAt(_content, "Flower_" + i,
                        i % 2 == 0
                            ? new Color(0.92f, 0.48f, 0.58f)
                            : new Color(0.96f, 0.80f, 0.35f),
                        width * 0.32f + (i % 3) * 58f,
                        centerY - height * 0.24f - (i / 3) * 34f,
                        16f, 16f, true);
                PanelAt(_content, "TreeTrunk", wood,
                    width * 0.46f, centerY - height * 0.12f,
                    18f, 110f);
                PanelAt(_content, "TreeTop",
                    new Color(0.24f, 0.50f, 0.28f),
                    width * 0.46f, centerY + height * 0.02f,
                    118f, 104f, true);
            }
            if (tier >= 3)
            {
                // 궁궐급: 단상, 붉은 현수막, 금색 장식
                PanelAt(_content, "Dais",
                    new Color(0.42f, 0.28f, 0.16f), 0f,
                    centerY - height * 0.40f, 430f, 42f);
                PanelAt(_content, "BannerL",
                    new Color(0.62f, 0.16f, 0.14f),
                    -width * 0.34f, centerY + height * 0.12f,
                    54f, 230f);
                PanelAt(_content, "BannerR",
                    new Color(0.62f, 0.16f, 0.14f),
                    width * 0.34f, centerY + height * 0.12f,
                    54f, 230f);
                PanelAt(_content, "GoldCrest", UiFactory.Accent,
                    0f, centerY + height * 0.34f, 72f, 72f, true);
            }
        }

        private void DrawMembers(List<Member> members, int tier)
        {
            Vector2[] slots =
            {
                new Vector2(-430f, -42f), new Vector2(-215f, -68f),
                new Vector2(0f, -42f), new Vector2(215f, -68f),
                new Vector2(430f, -42f), new Vector2(-320f, -218f),
                new Vector2(0f, -228f), new Vector2(320f, -218f),
            };
            float xScale = tier == 0 ? 0.68f : tier == 1 ? 0.86f
                : tier == 2 ? 0.97f : 1f;
            for (int i = 0; i < members.Count && i < slots.Length; i++)
            {
                Member member = members[i];
                Vector2 pos = new Vector2(slots[i].x * xScale,
                    slots[i].y);
                DrawMemberFigure(member, pos, i);
            }
        }

        private void DrawMemberFigure(Member member, Vector2 pos,
            int index)
        {
            Member captured = member;
            Button button = UiFactory.CreateButton(_content,
                "Member_" + index, "", 14,
                member.IsEmpty
                    ? new Color(0.10f, 0.10f, 0.12f, 0.42f)
                    : new Color(0.10f, 0.10f, 0.12f, 0.18f),
                () =>
                {
                    _selectedKey = captured.Key;
                    _status = captured.IsEmpty
                        ? L.Get("residence_empty_hint") : "";
                    Refresh();
                });
            RectTransform rt = button.GetComponent<RectTransform>();
            Place(rt, pos.x, pos.y, 164f, 214f);

            // 바닥 그림자와 옷자락으로 서 있는 인물처럼 보이게 합니다.
            PanelAt(rt, "Shadow", new Color(0f, 0f, 0f, 0.28f),
                0f, -88f, 118f, 24f, true);
            Color robe = member.Kind == MemberKind.Primary
                ? new Color(0.58f, 0.24f, 0.28f)
                : member.Kind == MemberKind.Secondary
                    ? new Color(0.34f, 0.42f, 0.62f)
                    : member.Kind == MemberKind.Servant
                        ? new Color(0.42f, 0.52f, 0.42f)
                        : member.Kind == MemberKind.Child
                            ? new Color(0.72f, 0.52f, 0.24f)
                            : new Color(0.35f, 0.35f, 0.38f, 0.55f);
            PanelAt(rt, "Robe", robe, 0f, -58f, 112f, 92f, true);
            PanelAt(rt, "Sash", UiFactory.Accent, 0f, -48f,
                86f, 10f);

            RectTransform portraitRoot = CreatePortrait(rt, member,
                member.Kind == MemberKind.Child ? 88f : 104f);
            Place(portraitRoot, 0f, 38f,
                member.Kind == MemberKind.Child ? 88f : 104f,
                member.Kind == MemberKind.Child ? 88f : 104f);

            RectTransform prop = null;
            int duty = DutyOf(member);
            if (duty >= 0)
            {
                GameObject propGo = new GameObject("DutyProp",
                    typeof(RectTransform));
                propGo.transform.SetParent(rt, false);
                prop = propGo.GetComponent<RectTransform>();
                Place(prop, 58f, -28f, 46f, 46f);
                Image propImage = propGo.AddComponent<Image>();
                propImage.sprite = MenuIcons.Get(DutyIcons[duty]);
                propImage.preserveAspect = true;
                propImage.raycastTarget = false;
            }

            TextAt(rt, "Name", member.Name, 0f, -82f, 158f, 26f,
                17, UiFactory.TextMain, TextAnchor.MiddleCenter)
                .fontStyle = FontStyle.Bold;
            string dutyText = duty >= 0
                ? L.Get(DutyKeys[duty]) : member.Relation;
            TextAt(rt, "Duty", dutyText, 0f, -104f, 158f, 24f,
                14, UiFactory.Accent, TextAnchor.MiddleCenter);

            _figures.Add(new AnimatedFigure
            {
                Root = rt,
                Prop = prop,
                Base = pos,
                Phase = index * 1.37f,
            });
            RealFx.PopIn(rt, index * 0.05f, 0.38f);
        }

        internal static void ShowProfile(RectTransform parent,GameState state,Officer officer)
        {
            var overlay=UiFactory.CreateFullPanel(parent,"Choices",new Color(0,0,0,.64f));
            UiFactory.CreateBackButton(overlay,()=>Destroy(overlay.gameObject));
            Profile(overlay,state,officer,0);
        }

        internal static void Profile(RectTransform parent,GameState state,Officer officer,float offset)
        {
            string id=officer.id;
            var card=UiFactory.CreatePanel(parent,"OfficerProfile",new Color(.105f,.075f,.054f,.99f));
            card.sizeDelta=new Vector2(392,510);
            card.localScale=Vector3.one*Mathf.Clamp((parent.rect.height-120)/510,.6f,1);
            card.anchoredPosition=Vector2.right*offset;
            var header=UiFactory.CreateText(card,"Purse",L.Name(officer)+"   ·   소지금  "+
                state.PersonalGoldOf(id).ToString("N0")+" 금",21,UiFactory.Accent,TextAnchor.MiddleCenter);
            header.rectTransform.sizeDelta=new Vector2(374,48);
            header.rectTransform.anchoredPosition=Vector2.up*228;
            var content=UiFactory.CreateScrollList(card,"Inventory");
            var frame=(RectTransform)content.parent.parent;
            UiFactory.Stretch(frame);
            frame.offsetMin=new Vector2(9,10);frame.offsetMax=new Vector2(-9,-54);

            RectTransform Row(string value,bool heading=false,bool face=false){
                var row=UiFactory.CreatePanel(content,"Entry",heading?new Color(.26f,.16f,.09f):new Color(.13f,.16f,.21f));
                row.gameObject.AddComponent<LayoutElement>().preferredHeight=face?82:39;
                var text=UiFactory.CreateText(row,"Name",value,18,heading?UiFactory.Accent:UiFactory.TextMain,TextAnchor.MiddleLeft);
                UiFactory.Stretch(text.rectTransform);
                text.rectTransform.offsetMin=new Vector2(face?96:18,0);
                text.rectTransform.offsetMax=new Vector2(-12,0);
                text.resizeTextForBestFit=true;text.resizeTextMinSize=13;text.resizeTextMaxSize=18;
                return row;
            }
            var shift=state.FacilityShifts.Find(x=>x.officer==id);
            if(shift!=null && state.Cities.TryGetValue(shift.city,out var site)){
                Row("이번 달 근무 · "+L.Name(site.Def),true);
                Row($"{shift.Label} +{shift.gain:0.##}    금 +{OfficerLife.ShiftPay}    기력 -{EconomyUnits.CommandStaminaCost}");
            }
            var items=OfficerLife.ItemsOf(state,id);
            Row("명품   "+items.Count,true);
            foreach(var item in items)Row(item.Name);
            if(items.Count==0)Row("보유한 명품 없음");
            var family=Row("가족",true);
            int count=0;
            var listed=new HashSet<string>{id};
            void Relative(string role,string name,string key,Member member=null){
                bool known=!string.IsNullOrEmpty(key);
                if(known && !listed.Add(key))return;
                if(known && !state.Data.OfficerById.ContainsKey(key))known=false;
                if(known)name=L.Name(state.Data.OfficerById[key]);
                if(string.IsNullOrEmpty(name))return;
                count++;
                var row=Row(role+"   ·   "+name,false,known || member!=null);
                if(!known && member==null)return;
                var face=known?OfficerPortraits.Create(row,state.Data.OfficerById[key],72).Rect:Portrait(row,member,72,state);
                face.anchorMin=face.anchorMax=new Vector2(0,.5f);
                face.pivot=Vector2.one*.5f;
                face.anchoredPosition=Vector2.right*44;
                face.sizeDelta=Vector2.one*72;
            }
            foreach(var spouse in MarriageSystem.SpousesOf(state,id)){
                string name=MarriageSystem.SpouseDisplayName(state,spouse);
                Relative(MarriageSystem.RankName(spouse.Rank),name,spouse.SpouseOfficerId,new Member{
                    Spouse=spouse,Name=name,Kind=MemberKind.Primary,
                    Key="spouse|"+StableMemberId(spouse.SpouseOfficerId,name,spouse.SinceTurn,spouse.FaceSeed)});
            }
            foreach(var spouse in state.OfficerSpouses)
            {
                if(spouse==null)continue;
                if(spouse.SpouseOfficerId==id)Relative("배우자","",spouse.HolderOfficerId);
                if(spouse.OriginOfficerId==id && spouse.Kind=="daughter" && spouse.HolderOfficerId!=id)
                    Relative("딸",MarriageSystem.SpouseDisplayName(state,spouse),spouse.SpouseOfficerId);
            }
            foreach(var child in state.OfficerChildren){
                if(child==null)continue;
                if(child.OfficerId==id){
                    Relative("부친","",child.FatherOfficerId);
                    Relative("모친",L.IsEnglish?child.MotherNameEn:child.MotherNameKo,child.MotherOfficerId);
                }
                if(child.FatherOfficerId!=id && child.MotherOfficerId!=id)continue;
                string name=MarriageSystem.ChildDisplayName(child);
                Relative(child.Gender=="female"?"딸":"아들",name,child.OfficerId,new Member{
                    Child=child,Name=name,Kind=MemberKind.Child,
                    Key="child|"+StableMemberId(child.OfficerId,name,child.BirthTurn,child.Potential)});
            }
            foreach(var relation in MarriageSystem.InLawRelationsOf(state,id))
                Relative("사돈","",relation.OfficerAId==id?relation.OfficerBId:relation.OfficerAId);
            if(!MarriageSystem.IsFemaleOfficer(id) && MarriageSystem.HasAdultDaughter(state,officer) &&
                !state.OfficerChildren.Exists(x=>x!=null && x.FatherOfficerId==id && x.Gender=="female"))
                Relative("딸",MarriageSystem.DaughterDisplayName(state,officer),
                    MarriageSystem.FamousSpouseFor(id,"daughter")?.SpouseOfficerId);
            family.GetComponentInChildren<Text>().text="가족   "+count;
            if(count==0)Row("등록된 가족 없음");
        }

        private RectTransform CreatePortrait(Transform parent,
            Member member, float size) => Portrait(parent,member,size,_state);

        static RectTransform Portrait(Transform parent,Member member,float size,GameState _state)
        {
            if (member.Servant!=null && !string.IsNullOrEmpty(member.Servant.OfficerId) &&
                _state.Data.OfficerById.TryGetValue(member.Servant.OfficerId,out Officer former))
                return OfficerPortraits.Create(parent,former,size).Rect;
            if (member.Spouse != null &&
                !string.IsNullOrEmpty(member.Spouse.SpouseOfficerId))
            {
                Officer officer;
                if (_state.Data.OfficerById.TryGetValue(
                        member.Spouse.SpouseOfficerId, out officer))
                    return OfficerPortraits.Create(parent, officer,
                        size).Rect;
            }
            if (member.Child != null &&
                !string.IsNullOrEmpty(member.Child.OfficerId))
            {
                Officer officer;
                if (_state.Data.OfficerById.TryGetValue(
                        member.Child.OfficerId, out officer))
                    return OfficerPortraits.Create(parent, officer,
                        size).Rect;
            }
            if (member.Child != null &&
                member.Child.Gender != "female")
            {
                var fake = new Officer
                {
                    id = "residence_child_" + member.Key,
                    name_ko = member.Name,
                    name_en = member.Name,
                    faction = "",
                    stats = new OfficerStats
                    {
                        leadership = member.Child.Leadership,
                        might = member.Child.Might,
                        intelligence = member.Child.Intelligence,
                        politics = member.Child.Politics,
                        charm = member.Child.Charm,
                    },
                };
                return OfficerPortraits.Create(parent, fake, size).Rect;
            }

            CommonWomanProfile profile;
            if (member.Spouse != null)
                profile = new CommonWomanProfile
                {
                    FaceSeed = member.Spouse.FaceSeed != 0
                        ? member.Spouse.FaceSeed
                        : StableHash(member.Key),
                    Charm = member.Spouse.Charm,
                    Intelligence = member.Spouse.Intelligence,
                    Politics = member.Spouse.Politics,
                    Housekeeping = member.Spouse.Housekeeping,
                };
            else if (member.Servant != null)
                profile = new CommonWomanProfile
                {
                    FaceSeed = member.Servant.FaceSeed != 0
                        ? member.Servant.FaceSeed
                        : StableHash(member.Key),
                    Charm = member.Servant.Charm,
                    Intelligence = member.Servant.Intelligence,
                    Politics = member.Servant.Politics,
                    Housekeeping = member.Servant.Housekeeping,
                };
            else
                profile = new CommonWomanProfile
                {
                    FaceSeed = StableHash(member.Key),
                    Charm = member.Child != null
                        ? member.Child.Charm : 50,
                    Intelligence = member.Child != null
                        ? member.Child.Intelligence : 50,
                    Politics = member.Child != null
                        ? member.Child.Politics : 50,
                    Housekeeping = 50,
                };
            CommonWomanPortraitView view =
                CommonWomanPortraitView.Create(parent, size, profile);
            if (member.IsEmpty)
            {
                CanvasGroup group =
                    view.gameObject.AddComponent<CanvasGroup>();
                group.alpha = 0.32f;
            }
            return view.GetComponent<RectTransform>();
        }

        private static int StableHash(string text)
        {
            int hash = 5381;
            if (text != null)
                foreach (char c in text) hash = hash * 33 + c;
            return (hash & 0x7fffffff) + 1;
        }

        private void DrawMemberCard(Member member)
        {
            RectTransform card = PanelAt(_content, "MemberCard",
                new Color(0.10f, 0.10f, 0.13f, 0.97f),
                438f, -24f, 340f, 560f);
            Image cardImage = card.GetComponent<Image>();
            cardImage.raycastTarget = true;
            PanelAt(card, "CardFrame", UiFactory.Accent,
                0f, 274f, 340f, 5f);

            RectTransform portrait = CreatePortrait(card, member,
                150f);
            Place(portrait, 0f, 178f, 150f, 150f);
            TextAt(card, "CardName", member.Name, 0f, 82f,
                316f, 36f, 26, UiFactory.Accent,
                TextAnchor.MiddleCenter).fontStyle = FontStyle.Bold;
            int duty = DutyOf(member);
            string detail = member.Relation;
            if (!member.IsEmpty)
                detail += " · " + L.F("residence_affinity",
                    AffinityOf(member));
            if (duty >= 0)
                detail += "\n" + L.F("residence_duty_label",
                    L.Get(DutyKeys[duty]));
            detail += "\n" + member.Stats;
            TextAt(card, "CardDetail", detail, 0f, 18f,
                316f, 92f, 16, UiFactory.TextMain,
                TextAnchor.MiddleCenter);

            Button close = UiFactory.CreateIconButton(card,
                "CardClose", MenuIcon.Close, L.Get("close"), 15,
                UiFactory.PanelLight, () =>
                {
                    _selectedKey = null;
                    Refresh();
                }, 30f);
            Place(close.GetComponent<RectTransform>(), 112f, 244f,
                104f, 38f);

            if (member.IsEmpty) return;
            bool done = InteractionDone(member);
            float y = -58f;
            AddInteractionButton(card, member, "talk",
                done ? L.Get("residence_done_turn")
                    : L.Get("residence_talk"),
                0, 3, 2, y, done);
            y -= 52f;
            AddInteractionButton(card, member, "gift",
                L.Get("residence_gift"), 20, 8, 0, y, done);
            y -= 52f;
            AddInteractionButton(card, member, "meal",
                L.Get("residence_meal"), 15, 5, 8, y, done);
            y -= 52f;
            AddInteractionButton(card, member, "outing",
                L.Get("residence_outing"), 30, 10, 5, y, done);
            y -= 52f;
            Button dutyButton = UiFactory.CreateIconButton(card,
                "ChangeDuty", MenuIcon.Auto,
                L.Get("residence_change_duty"), 16,
                new Color(0.30f, 0.42f, 0.38f),
                () => ChangeDuty(member), 34f);
            Place(dutyButton.GetComponent<RectTransform>(),
                0f, y, 292f, 44f);
            RealFx.PopIn(card, 0f, 0.34f);
        }

        private void AddInteractionButton(RectTransform card,
            Member member, string action, string label, int cost,
            int affinityGain, int staminaGain, float y, bool done)
        {
            Member captured = member;
            Button button = UiFactory.CreateButton(card,
                "Interact_" + action, label, 16,
                new Color(0.38f, 0.30f, 0.20f),
                () => Interact(captured, action, cost,
                    affinityGain, staminaGain));
            Place(button.GetComponent<RectTransform>(), 0f, y,
                292f, 44f);
            button.interactable = !done &&
                (_owner == null ||
                 _state.PersonalGoldOf(_owner.id) >= cost);
        }

        private void Interact(Member member, string action, int cost,
            int affinityGain, int staminaGain)
        {
            if (_state == null || _owner == null || member == null ||
                member.IsEmpty || InteractionDone(member)) return;
            if (cost > 0 && !_state.SpendPersonalGold(_owner.id, cost))
            {
                _status = L.Get("residence_no_gold");
                Refresh();
                return;
            }
            string key = StateKey(member);
            int affinity = Math.Max(0, Math.Min(100,
                AffinityOf(member) + affinityGain));
            _state.ResidenceAffinity[key] = affinity;
            _state.ResidenceLastInteractionTurn[key] =
                _state.TurnCount;

            int stamina = EconomyUnits.StaminaOf(_state, _owner.id);
            if (staminaGain > 0)
            {
                int cap = EconomyUnits.IllnessOf(_state, _owner.id) >= 2
                    ? 60 : 100;
                stamina = Math.Min(cap, stamina + staminaGain);
                _state.OfficerStamina[_owner.id] = stamina;
            }
            string actionLabel = L.Get("residence_" + action);
            _status = L.F("residence_result", member.Name,
                actionLabel, affinity, stamina);
            _state.AddLog(_status);
            SoundManager.Ensure().PlaySfx(
                action == "gift" || action == "outing"
                    ? "coin" : "chime");
            Refresh();
            MinigameFx.Burst(_content, new Vector2(438f, 120f),
                new Color(1f, 0.82f, 0.42f), 16, 220f);
        }

        private void ChangeDuty(Member member)
        {
            int[] options = DutyOptions(member);
            if (options.Length == 0) return;
            int current = DutyOf(member);
            int index = Array.IndexOf(options, current);
            int next = options[(index + 1) % options.Length];
            if (member.Servant != null)
                member.Servant.Duty = next == 8 ? "kitchen" : "yard";
            else if (_state != null)
                _state.ResidenceDuty[StateKey(member)] = next;
            _status = L.F("residence_duty_changed", member.Name,
                L.Get(DutyKeys[next]));
            SoundManager.Ensure().PlaySfx("plateSlide");
            Refresh();
        }

        private void Update()
        {
            float time = Time.unscaledTime;
            foreach (AnimatedFigure figure in _figures)
            {
                if (figure.Root == null) continue;
                float bob = Mathf.Sin(time * 2.1f + figure.Phase) *
                            3.5f;
                figure.Root.anchoredPosition =
                    figure.Base + new Vector2(0f, bob);
                figure.Root.localRotation = Quaternion.Euler(0f, 0f,
                    Mathf.Sin(time * 1.6f + figure.Phase) * 1.4f);
                if (figure.Prop != null)
                {
                    figure.Prop.anchoredPosition = new Vector2(
                        58f + Mathf.Sin(time * 3.2f +
                            figure.Phase) * 5f,
                        -28f + Mathf.Abs(Mathf.Sin(time * 3.2f +
                            figure.Phase)) * 7f);
                    figure.Prop.localRotation =
                        Quaternion.Euler(0f, 0f,
                            Mathf.Sin(time * 3.2f +
                                figure.Phase) * 9f);
                }
            }
        }

        private void Close()
        {
            if (_closed) return;
            _closed = true;
            if (_onClose != null) _onClose(null);
            UiTransitions.PopOutAndDestroy(gameObject);
        }

        private static void Place(RectTransform rt, float x, float y,
            float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static RectTransform PanelAt(Transform parent,
            string name, Color color, float x, float y,
            float w, float h, bool circle = false)
        {
            RectTransform rt = UiFactory.CreatePanel(parent, name,
                color);
            Place(rt, x, y, w, h);
            Image image = rt.GetComponent<Image>();
            image.raycastTarget = false;
            if (circle) image.sprite = UiFactory.CircleSprite();
            return rt;
        }

        private static Text TextAt(Transform parent, string name,
            string content, float x, float y, float w, float h,
            int fontSize, Color color, TextAnchor anchor)
        {
            Text text = UiFactory.CreateText(parent, name, content,
                fontSize, color, anchor);
            Place(text.rectTransform, x, y, w, h);
            text.raycastTarget = false;
            return text;
        }
    }
}
