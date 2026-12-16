using System;
using System.Collections.Generic;
using UnityEngine;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    // One geographic polyline for drawing, measuring and following each edge.
    [Serializable]
    public sealed class CampaignRoad
    {
        [Serializable] sealed class Network { public CampaignRoad[] roads=Array.Empty<CampaignRoad>(); }
        public string a,b,tag;
        public int km;
        public float factor,cross;
        public float[] xy;
        static Dictionary<string,CampaignRoad> network;
        [NonSerialized] public Vector2[] Points;
        float[] fractions;

        public static CampaignRoad Get(City start,City end)
        {
            if(network==null){
                network=new Dictionary<string,CampaignRoad>();
                var asset=Resources.Load<TextAsset>("CampaignRoads");
                foreach(var road in JsonUtility.FromJson<Network>(asset.text).roads){
                    road.Index();
                    var reverse=new CampaignRoad{a=road.b,b=road.a,tag=road.tag,km=road.km,
                        factor=road.factor,cross=1-road.cross,xy=new float[road.xy.Length]};
                    for(int i=0;i<road.xy.Length;i+=2)
                        Array.Copy(road.xy,i,reverse.xy,road.xy.Length-i-2,2);
                    reverse.Index();
                }
            }
            if(network.TryGetValue(start.id+"|"+end.id,out var route))return route;
            throw new InvalidOperationException("Missing road "+start.id+" / "+end.id);
        }

        void Index()
        {
            Points=new Vector2[xy.Length/2];
            fractions=new float[Points.Length];
            for(int i=0;i<Points.Length;i++){
                Points[i]=new Vector2(xy[i*2],xy[i*2+1]);
                if(i==0)continue;
                var d=Points[i]-Points[i-1];
                d.x*=Mathf.Cos(Points[i].y*Mathf.Deg2Rad);
                fractions[i]=fractions[i-1]+d.magnitude;
            }
            float total=fractions[Points.Length-1];
            for(int i=1;i<Points.Length;i++)fractions[i]=total>0?fractions[i]/total:1;
            network.Add(a+"|"+b,this);
        }

        public Vector2 Sample(float t,out Vector2 direction)
        {
            int i=1;
            while(i<Points.Length-1 && fractions[i]<t)i++;
            direction=Points[i]-Points[i-1];
            return Vector2.Lerp(Points[i-1],Points[i],Mathf.InverseLerp(fractions[i-1],fractions[i],t));
        }

        public int Delay => tag=="yangtze"?3:tag=="yellow_river"?2:tag=="huai_river"?1:tag=="sea"?2:0;
        public float MovingDays(int speed)=>km*factor/speed;
        public int Days(int speed)=>Mathf.CeilToInt(MovingDays(speed))+Delay;
        public int ArmyDays=>Days(GameState.ArmyKmPerDay);
        public string Terrain => tag=="mountain"?"산악":tag=="yangtze"?"장강 도하":
            tag=="yellow_river"?"황하 도하":tag=="huai_river"?"회수 도하":tag=="sea"?"해로":"육로";

        public float Progress(float elapsed,int speed)
        {
            float moving=MovingDays(speed);
            float waiting=Mathf.Clamp(elapsed-cross*moving,0,Delay);
            return Mathf.Clamp01((elapsed-waiting)/moving);
        }
    }
}
