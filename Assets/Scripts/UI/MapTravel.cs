using System;
using System.Collections.Generic;
using System.Linq;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    public partial class MapView
    {
        readonly Dictionary<Journey,MarchingColumn> columns=new Dictionary<Journey,MarchingColumn>();
        readonly Dictionary<string,RectTransform> targets=new Dictionary<string,RectTransform>();
        RectTransform clockPanel;
        Text calendar;
        Action finished;
        bool skipDays,paused;
        float fraction,secondsPerDay;
        readonly System.Random travelRandom=new System.Random();
        public bool InTransit => finished!=null;
        public int TravelDate => reviewing && !returning?current.day:Mathf.Clamp(_state.Day+(paused?0:1),1,30);

        void RideButton(City dest)
        {
            var actor=_state.PlayerOfficer??_state.RulerOf(_state.PlayerFactionId);
            var trip=_state.RidePlan(actor?.id,dest.id);
            if(trip==null)return;
            var button=UiFactory.CreateButton(_cityView.transform.parent,"Ride",
                $"기마 이동  {trip.Speed}km/일 · {trip.Days}일",15,UiFactory.PanelLight,()=>{
                    RideTo(actor,dest);
                });
            var rt=(RectTransform)button.transform;
            rt.anchorMin=rt.anchorMax=Vector2.up;
            rt.sizeDelta=new Vector2(215,42);
            rt.anchoredPosition=new Vector2(415,-36);
        }

        void RideTo(Officer actor,City dest)
        {
            if(InTransit || !_state.StartRide(_state.RidePlan(actor.id,dest.id)))return;
            LeaveCity();
            PlayMonth(()=>{
                if(_state.OfficerCity.TryGetValue(actor.id,out string city)&&city==dest.id)
                    SelectCity3D(dest);
                else UiPolish.Toast((RectTransform)transform,"다음 달에 이동을 계속합니다");
                _onStateChanged?.Invoke();
            });
        }

        public void SyncColumns()
        {
            foreach(var pair in columns){
                pair.Value.gameObject.SetActive(false);
                Destroy(pair.Value.gameObject);
            }
            columns.Clear();
            foreach(var icon in targets.Values){
                icon.gameObject.SetActive(false);
                Destroy(icon.gameObject);
            }
            targets.Clear();
            if(_state==null || !_mapRoot)return;
            foreach(var j in _state.Journeys){
                if(j.Departure>_state.TurnCount || InTransit && j!=liveTrip)continue;
                if(!InTransit && _state.CanFight(j)&&!targets.ContainsKey(j.To)){
                    var icon=new GameObject("Attack_"+j.To,typeof(RectTransform)).GetComponent<RectTransform>();
                    icon.SetParent(_mapRoot,false);
                    icon.localScale=Vector3.one/_fit;
                    BattleMapOverlay.Mark(icon);
                    targets.Add(j.To,icon);
                }
                var root=new GameObject("March_"+j.From,typeof(RectTransform)).GetComponent<RectTransform>();
                root.SetParent(_mapRoot,false);
                root.localScale=Vector3.one/_fit;
                var column=root.gameObject.AddComponent<MarchingColumn>();
                column.Build(root,MapColor(j.Owner),j.Riding);
                columns.Add(j,column);
            }
            DrawConnections();
            DrawColumns(0);
        }

        void DrawColumns(float progress)
        {
            Vector2 half=_viewport.rect.size*.5f+Vector2.one*80;
            bool Visible(Vector2 point)=>Mathf.Abs(point.x*_fit)<half.x && Mathf.Abs(point.y*_fit)<half.y;
            foreach(var icon in targets){
                var point=_cityPos[icon.Key];
                icon.Value.anchoredPosition=point;
                bool visible=!InTransit && Visible(point);
                if(icon.Value.gameObject.activeSelf!=visible)icon.Value.gameObject.SetActive(visible);
            }
            foreach(var pair in columns){
                var trip=pair.Key;
                bool show=!InTransit || trip==liveTrip;
                if(pair.Value.gameObject.activeSelf!=show)pair.Value.gameObject.SetActive(show);
                if(!show)continue;
                trip.Position(_state,progress,out var road,out float t);
                var point=road.Sample(t,out var dir);
                var p=_planet.Position(point.x,point.y);
                ((RectTransform)pair.Value.transform).anchoredPosition=p;
                if(!Visible(p))continue;
                bool waiting=road.Delay>0 && Mathf.Abs(t-road.cross)<.0001f;
                pair.Value.Draw(Vector2.zero,dir,InTransit&&!paused&&!waiting);
            }
        }

        public void PlayMonth(Action done)
        {
            if(InTransit||done==null)return;
            finished=done;
            skipDays=paused=false;
            fraction=0;
            LeaveCity();
            _viewport.SetAsLastSibling();
            RefreshColors();
            var focus=_state.Journeys.FirstOrDefault(j=>j.Departure<=_state.TurnCount && j.Owner==_state.PlayerFactionId);
            liveTrip=focus;
            foreach(var j in _state.Journeys){
                if(j.Riding || j.Departure>_state.TurnCount)continue;
                j.Position(_state,0,out _,out float start);
                departures[j]=start;
            }
            // Give short trips enough screen time without changing their dates.
            secondsPerDay=focus==null?.025f:Mathf.Max(.38f,1.8f/Math.Max(1,focus.Days));
            if(focus!=null){
                City a=_state.Cities[focus.From].Def,b=_state.Cities[focus.To].Def;
                var center=new Vector2((a.longitude+b.longitude)/2,(a.latitude+b.latitude)/2);
                _zoom=_fit;
                RotateGlobe(center);
                float span=Vector2.Distance(_cityPos[a.id],_cityPos[b.id])*_fit;
                _zoom=focus.Route.Length>2?_fit:Mathf.Clamp(_fit*320/Mathf.Max(1,span),_fit,Mathf.Max(_fit,MaxZoom));
                RotateGlobe(center);
            }else _zoom=_fit*.68f;
            ApplyZoomScale();
            foreach(var mark in _caravanMarks.Values)if(mark.Go)mark.Go.SetActive(false);
            SyncColumns();
            clockPanel=UiFactory.CreateFullPanel(transform,"CampaignClock",new Color(0,0,0,.10f));
            var skip=UiFactory.CreateButton(clockPanel,"SkipDays","건너뛰기 »",16,UiFactory.PanelLight,()=>skipDays=true);
            var rt=(RectTransform)skip.transform;
            rt.anchorMin=rt.anchorMax=new Vector2(.5f,0);
            rt.sizeDelta=new Vector2(160,44);
            rt.anchoredPosition=new Vector2(224,52);
            var date=UiFactory.CreatePanel(clockPanel,"Day",new Color(.06f,.04f,.03f,.92f));
            date.anchorMin=date.anchorMax=new Vector2(.5f,0);
            date.sizeDelta=new Vector2(430,44);
            date.anchoredPosition=new Vector2(-82,52);
            calendar=UiFactory.CreateText(date,"Date","",16,Color.white,TextAnchor.MiddleCenter);
            UiFactory.Stretch(calendar.rectTransform);
            UpdateCalendar();
        }

        void UpdateCalendar()
        {
            var trip=liveTrip!=null && columns.ContainsKey(liveTrip)?liveTrip:null;
            string where=trip==null?"":$" · {L.Name(_state.Cities[trip.To].Def)}까지 {trip.Distance-trip.Done}km";
            if(trip!=null){
                trip.Position(_state,0,out var road,out float t);
                if(road.Delay>0 && Mathf.Abs(t-road.cross)<.0001f)
                    where=$" · {road.Terrain} 대기";
                if(!trip.Riding)where+=$" · 군량 {trip.Grain}";
            }
            calendar.text=$"{_state.Year}년 {_state.Month}월 {TravelDate}일"+where;
        }

        // Resolve arrivals in calendar order. Play their visual records by faction,
        // keeping multiple battles for the same destination in chronological order.
        sealed class Engagement
        {
            public Journey march;
            public string defender,winner;
            public int day;
            public float start,end;
        }
        readonly List<Engagement> reports=new List<Engagement>();
        readonly Dictionary<Journey,float> departures=new Dictionary<Journey,float>();
        readonly Dictionary<string,string> displayedOwners=new Dictionary<string,string>();
        string DisplayedOwner(CityState city)=>displayedOwners.TryGetValue(city.Id,out var owner)?owner:city.OwnerFactionId;
        Journey liveTrip;
        Engagement current;
        bool reviewing,returning;
        float elapsed,fromZoom;
        Vector2 fromFocus,goal;
        RectTransform clash,standard,headline;
        Text reportLine,flagName;
        VictoryBanner banner;
        MarchingColumn marching;
        const float Pan=.68f, Advance=1.20f, Fight=1.65f, Hold=3.1f, HomePan=1.2f;

        void Record(Journey march,string defender)
        {
            if(skipDays)return;
            var city=_state.Cities[march.To];
            departures.TryGetValue(march,out float start);
            march.Position(_state,0,out _,out float end);
            reports.Add(new Engagement{march=march,day=_state.Day,start=start,end=defender==null?end:1,
                defender=defender,winner=defender==null?null:city.OwnerFactionId});
        }

        void BeginReview()
        {
            foreach(var j in _state.Journeys)
                if(departures.ContainsKey(j) && j.Done<j.Distance && j!=liveTrip)Record(j,null);
            if(skipDays || reports.Count==0){EndTravel();return;}
            reviewing=true;
            foreach(var column in columns.Values)column.gameObject.SetActive(false);
            foreach(var icon in targets.Values)icon.gameObject.SetActive(false);
            headline=UiFactory.CreatePanel(clockPanel,"BattleReport",new Color(.08f,.045f,.027f,.96f));
            headline.anchorMin=headline.anchorMax=new Vector2(.5f,1);
            headline.anchoredPosition=Vector2.down*57;
            headline.sizeDelta=new Vector2(Mathf.Min(_viewport.rect.width-30,770),76);
            UiTheme.AddFrame(headline,UiTheme.Gold);
            reportLine=UiFactory.CreateText(headline,"Result","",22,UiFactory.Accent,TextAnchor.MiddleCenter);
            UiFactory.Stretch(reportLine.rectTransform);
            reportLine.resizeTextForBestFit=true;
            reportLine.resizeTextMinSize=13;
            reportLine.resizeTextMaxSize=22;
            reportLine.verticalOverflow=VerticalWrapMode.Truncate;
            reportLine.rectTransform.offsetMin=new Vector2(18,4);
            reportLine.rectTransform.offsetMax=new Vector2(-18,-4);
            clash=new GameObject("Swords",typeof(RectTransform)).GetComponent<RectTransform>();
            clash.SetParent(clockPanel,false);
            BattleMapOverlay.Mark(clash);
            clash.localScale=Vector3.one*1.65f;
            standard=UiFactory.CreatePanel(clockPanel,"Victory",UiTheme.Gold);
            standard.sizeDelta=new Vector2(5,96);
            standard.pivot=new Vector2(.5f,0);
            banner=new GameObject("Cloth",typeof(RectTransform),typeof(CanvasRenderer),typeof(VictoryBanner)).GetComponent<VictoryBanner>();
            banner.transform.SetParent(standard,false);
            banner.rectTransform.anchoredPosition=new Vector2(2,19);
            banner.raycastTarget=false;
            flagName=UiFactory.CreateText(standard,"Winner","",25,Color.white,TextAnchor.MiddleCenter);
            flagName.gameObject.AddComponent<Outline>();
            flagName.rectTransform.sizeDelta=new Vector2(54,38);
            flagName.rectTransform.anchoredPosition=new Vector2(31,19);
            NextReport();
        }

        void NextReport()
        {
            if(marching){marching.gameObject.SetActive(false);Destroy(marching.gameObject);}
            clash.gameObject.SetActive(false);
            standard.gameObject.SetActive(false);
            elapsed=0;
            fromFocus=_planet.Focus;
            fromZoom=_zoom;
            if(reports.Count==0){
                returning=true;
                headline.gameObject.SetActive(false);
                goal=OfficerFocus();
                calendar.text="전황 보고 종료 · 내 위치로 이동";
                return;
            }
            int index=0;
            if(current!=null){
                var earlier=new HashSet<string>();
                for(int i=0;i<reports.Count;i++){
                    var j=reports[i].march;
                    if(j.Owner==current.march.Owner && !earlier.Contains(j.To) && !earlier.Contains(j.From)){
                        index=i;break;
                    }
                    earlier.Add(j.To);
                    earlier.Add(j.From);
                }
            }
            current=reports[index];
            reports.RemoveAt(index);
            var march=current.march;
            var dest=_state.Cities[march.To].Def;
            var src=_state.Cities[march.From].Def;
            var road=CampaignRoad.Get(src,dest);
            goal=road.Sample(current.end,out _);
            var rt=new GameObject("ReviewColumn",typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(clockPanel,false);
            marching=rt.gameObject.AddComponent<MarchingColumn>();
            marching.Build(rt,MapColor(march.Owner),false);
            marching.gameObject.SetActive(false);
            calendar.text=$"{_state.Year}년 {_state.Month}월 {current.day}일 · {L.Name(src)} → {L.Name(dest)}";
            reportLine.text=AttackTitle()+"\n"+(current.defender==null?"행군 중":"진격");
        }

        string AttackTitle()
        {
            var j=current.march;
            string target=L.Name(_state.Cities[j.To].Def);
            return _state.FactionName(j.Owner)+"   ·   "+L.Name(_state.Cities[j.From].Def)+"  →  "+
                target+(current.defender==null?"":" 침공   ·   수비 "+_state.FactionName(current.defender));
        }

        // The catchment of each city is fixed. Tint only the captured district
        // during playback and rebuild the exact border shading once at the end.
        void RevealOwner(CityState city,string winner)
        {
            bool changed=DisplayedOwner(city)!=winner;
            displayedOwners[city.Id]=winner;
            if(!changed)return;
            var color=MapColor(winner);
            if(_cityDots.TryGetValue(city.Id,out var dot))dot.color=Color.Lerp(color,Color.white,.38f);
            if(_playerMarks.TryGetValue(city.Id,out var mark))mark.SetActive(winner==_state.PlayerFactionId);
            if(_district==null || !_districtIndex.TryGetValue(city.Id,out var district) ||
                !_territoryImg.sprite)return;
            var texture=_territoryImg.sprite.texture;
            var pixels=texture.GetPixels32();
            color.a=.62f;
            Color32 tint=color;
            for(int i=0;i<_district.Length;i++)if(_district[i]==district)pixels[i]=tint;
            texture.SetPixels32(pixels);
            texture.Apply();
            _planet.Territory(texture,_territoryOn);
            _territorySig=null;
        }

        void ReviewFrame(float dt)
        {
            if(skipDays){EndTravel();return;}
            elapsed+=dt;
            if(returning){
                float u=Mathf.SmoothStep(0,1,elapsed/HomePan);
                _zoom=Mathf.Lerp(fromZoom,_fit,u);
                RotateGlobe(Vector2.Lerp(fromFocus,goal,u));
                if(u>=1)EndTravel();
                return;
            }
            var j=current.march;
            if(elapsed<Pan){
                float u=Mathf.SmoothStep(0,1,elapsed/Pan);
                _zoom=Mathf.Lerp(fromZoom,Mathf.Min(MaxZoom,_fit*1.8f),u);
                RotateGlobe(Vector2.Lerp(fromFocus,goal,u));
                return;
            }
            if(!marching.gameObject.activeSelf && elapsed<Pan+Advance){
                _zoom=Mathf.Min(MaxZoom,_fit*1.8f);
                RotateGlobe(goal);
                marching.gameObject.SetActive(true);
            }
            if(elapsed<Pan+Advance){
                var road=CampaignRoad.Get(_state.Cities[j.From].Def,_state.Cities[j.To].Def);
                var point=road.Sample(Mathf.Lerp(current.start,current.end,(elapsed-Pan)/Advance),out var dir);
                marching.Draw(_planet.Position(point.x,point.y)*_fit,dir,true);
                return;
            }
            marching.gameObject.SetActive(false);
            if(current.defender==null){NextReport();return;}
            RotateGlobe(goal);
            Vector2 city=_cityPos[j.To]*_fit;
            if(elapsed<Pan+Advance+Fight){
                if(!clash.gameObject.activeSelf){
                    clash.anchoredPosition=city;
                    clash.gameObject.SetActive(true);
                    reportLine.text=AttackTitle()+"\n교전 중";
                    SoundManager.Ensure().PlaySfx("parry");
                }
                return;
            }
            if(!standard.gameObject.activeSelf){
                clash.gameObject.SetActive(false);
                RevealOwner(_state.Cities[j.To],current.winner);
                standard.anchoredPosition=city+Vector2.up*10;
                standard.gameObject.SetActive(true);
                banner.color=MapColor(current.winner);
                string winner=_state.FactionName(current.winner);
                flagName.text=winner.Length>0?winner.Substring(0,1):"★";
                string outcome=current.winner==j.Owner?"점령 성공":"방어 성공";
                reportLine.text=AttackTitle()+"\n"+winner+" 승리   ·   "+L.Name(_state.Cities[j.To].Def)+" "+outcome;
                SoundManager.Ensure().PlaySfx("seal");
            }
            if(elapsed>=Pan+Advance+Fight+Hold)NextReport();
        }

        void EndTravel()
        {
            _state.Day=Math.Max(1,_state.Day);
            clockPanel.gameObject.SetActive(false);
            Destroy(clockPanel.gameObject);
            reports.Clear();
            displayedOwners.Clear();
            departures.Clear();
            current=null;
            reviewing=returning=false;
            liveTrip=null;
            var callback=finished;
            finished=null;
            _viewport.SetAsFirstSibling();
            RefreshColors();
            Recenter();
            if(_state.OnRoad)SyncColumns();
            else DrawColumns(0);
            callback();
        }

        void TickTravel(float dt)
        {
            if(paused || !InTransit)return;
            if(reviewing){ReviewFrame(dt);return;}
            fraction+=skipDays?31:dt/secondsPerDay;
            while(true){
                var j=_state.Arrived;
                if(j!=null){
                    string defender=_state.CanFight(j)?_state.Cities[j.To].OwnerFactionId:null;
                    if(defender!=null && !skipDays && !displayedOwners.ContainsKey(j.To))
                        displayedOwners.Add(j.To,defender);
                    if(defender!=null && j.Owner==_state.PlayerFactionId){
                        paused=true;
                        clockPanel.gameObject.SetActive(false);
                        var a=_state.Cities[j.From].Def;
                        var b=_state.Cities[j.To].Def;
                        void Resume(){
                            if(!paused)return;
                            Record(j,defender);
                            ContinueTravel();
                        }
                        if(j.Manual)StartManualBattle(a,b,j,Resume);
                        else ExecuteOrder(a,b,null,j,Resume);
                        return;
                    }
                    _state.Arrive(j,travelRandom);
                    if(defender!=null)Record(j,defender);
                    RemoveColumn(j);
                    UpdateCalendar();
                    continue;
                }
                if(!_state.OnRoad||_state.Day>=30||_state.GameOver){
                    BeginReview();
                    return;
                }
                if(fraction<1)break;
                fraction--;
                _state.TravelDay(travelRandom);
                UpdateCalendar();
            }
            DrawColumns(fraction);
        }

        void RemoveColumn(Journey j)
        {
            if(j.Owner==_state.PlayerFactionId)DrawConnections();
            if(columns.TryGetValue(j,out var column)){
                column.gameObject.SetActive(false);
                Destroy(column.gameObject);
                columns.Remove(j);
            }
            if(targets.TryGetValue(j.To,out var target)&&!columns.Keys.Any(x=>x.To==j.To&&!x.Riding)){
                target.gameObject.SetActive(false);
                Destroy(target.gameObject);
                targets.Remove(j.To);
            }
        }

        void ContinueTravel()
        {
            if(!paused)return;
            foreach(var j in columns.Keys.ToArray())if(!_state.Journeys.Contains(j))RemoveColumn(j);
            paused=false;
            clockPanel.gameObject.SetActive(true);
            UpdateCalendar();
        }
    }
}
