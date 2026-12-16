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
        public int TravelDate => Mathf.Clamp(_state.Day+(paused?0:1),1,30);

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
                if(j.Departure>_state.TurnCount)continue;
                if(_state.CanFight(j)&&!targets.ContainsKey(j.To)){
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
                bool visible=Visible(point);
                if(icon.Value.gameObject.activeSelf!=visible)icon.Value.gameObject.SetActive(visible);
            }
            foreach(var pair in columns){
                var trip=pair.Key;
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
            RefreshColors();
            var focus=_state.Journeys.FirstOrDefault(j=>j.Departure<=_state.TurnCount && j.Owner==_state.PlayerFactionId);
            // Give short trips enough screen time without changing their dates.
            secondsPerDay=focus==null?.38f:Mathf.Max(.38f,1.8f/Math.Max(1,focus.Days));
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
            rt.anchoredPosition=new Vector2(166,52);
            var date=UiFactory.CreatePanel(clockPanel,"Day",new Color(.06f,.04f,.03f,.92f));
            date.anchorMin=date.anchorMax=new Vector2(.5f,0);
            date.sizeDelta=new Vector2(430,44);
            date.anchoredPosition=new Vector2(-130,52);
            calendar=UiFactory.CreateText(date,"Date","",16,Color.white,TextAnchor.MiddleCenter);
            UiFactory.Stretch(calendar.rectTransform);
            UpdateCalendar();
        }

        void UpdateCalendar()
        {
            var trip=columns.Keys.FirstOrDefault(j=>j.Owner==_state.PlayerFactionId);
            string where=trip==null?"":$" · {L.Name(_state.Cities[trip.To].Def)}까지 {trip.Distance-trip.Done}km";
            if(trip!=null){
                trip.Position(_state,0,out var road,out float t);
                if(road.Delay>0 && Mathf.Abs(t-road.cross)<.0001f)
                    where=$" · {road.Terrain} 대기";
                if(!trip.Riding)where+=$" · 군량 {trip.Grain}";
            }
            calendar.text=$"{_state.Year}년 {_state.Month}월 {TravelDate}일"+where;
        }

        void TickTravel(float dt)
        {
            if(paused || !InTransit)return;
            fraction+=skipDays?31:dt/secondsPerDay;
            while(true){
                var j=_state.Arrived;
                if(j!=null){
                    if(_state.CanFight(j)&&j.Owner==_state.PlayerFactionId){
                        paused=true;
                        clockPanel.gameObject.SetActive(false);
                        var a=_state.Cities[j.From].Def;
                        var b=_state.Cities[j.To].Def;
                        if(j.Manual)StartManualBattle(a,b,j,ContinueTravel);
                        else ExecuteOrder(a,b,null,j,ContinueTravel);
                        return;
                    }
                    _state.Arrive(j,travelRandom);
                    RemoveColumn(j);
                    UpdateCalendar();
                    continue;
                }
                if(!_state.OnRoad||_state.Day>=30||_state.GameOver){
                    _state.Day=Math.Max(1,_state.Day);
                    clockPanel.gameObject.SetActive(false);
                    Destroy(clockPanel.gameObject);
                    var callback=finished;
                    finished=null;
                    RefreshColors();
                    Recenter();
                    DrawColumns(0);
                    callback();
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
