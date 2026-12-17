using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    // Keep duel positions, hits and input in field coordinates. Each fighter owns
    // a transparent camera so jumps and throws also move the skinned character.
    public sealed class DuelFigure:MonoBehaviour
    {
        readonly Material[] cloth=new Material[6];
        Transform stage,weapon,pair;
        Camera eye;
        RawImage surface;
        RenderTexture output;
        TavernDancer model;
        float lastX,march,attack,clock,next;
        bool kick,bow;

        public static DuelFigure Create(RectTransform parent,GameState game,Officer officer,
            CityCommoner local,string item,bool left,float x)
        {
            var go=new GameObject("DuelModel",typeof(RectTransform),typeof(RawImage));
            go.transform.SetParent(parent,false);
            var v=go.AddComponent<DuelFigure>();
            v.surface=go.GetComponent<RawImage>();
            v.surface.raycastTarget=false;
            v.surface.rectTransform.sizeDelta=new Vector2(376,376);
            v.surface.rectTransform.anchoredPosition=Vector2.up*36;
            v.stage=new GameObject("Duel stage").transform;
            v.stage.position=Vector3.down*(left?1800:1840);
            var outfit=local!=null?TavernDancer.ForLocal(local.IsMerchant,local.Female):
                officer!=null && officer.id.StartsWith("tax_merchant_")?TavernDancer.Costume.Merchant:
                game!=null && officer!=null?TavernDancer.ForOfficer(game,officer):TavernDancer.Costume.Officer;
            v.model=TavernDancer.Figure(v.stage,v.cloth,outfit,left?1:0);
            v.weapon=RelicArt.Weapon(v.model.Root,item??"plain");
            if(item=="shuanggu")v.pair=RelicArt.Weapon(v.model.Root,item);
            v.bow=item=="tietai";
            v.eye=new GameObject("Duel camera",typeof(Camera)).GetComponent<Camera>();
            v.eye.enabled=false;
            v.eye.transform.SetParent(v.stage,false);
            v.eye.transform.localPosition=new Vector3(0,1.47f,-6);
            v.eye.orthographic=true;
            v.eye.orthographicSize=2.37f;
            v.eye.clearFlags=CameraClearFlags.SolidColor;
            v.eye.backgroundColor=Color.clear;
            v.eye.cullingMask=1<<30;
            v.eye.farClipPlane=13;
            v.output=new RenderTexture(448,448,24,RenderTextureFormat.ARGB32);
            v.eye.targetTexture=v.output;
            v.surface.texture=v.output;
            v.lastX=x;
            v.Pose(x,left?1:-1,0,0,false,0);
            return v;
        }

        public void Swing(bool foot)
        {
            attack=.25f;
            kick=foot;
            next=0;
        }
        public void Pose(float x,int direction,float wind,float hit,bool flash,float dt)
        {
            clock+=dt;
            attack=Mathf.Max(0,attack-dt);
            surface.color=flash?new Color(1,.48f,.42f):Color.white;
            if(Time.unscaledTime<next)return;
            next=Time.unscaledTime+.03f;
            float travel=Mathf.Abs(x-lastX);
            march+=travel*.057f;
            lastX=x;
            float swing=Mathf.Sin(Mathf.PI*attack*4);
            model.Root.localRotation=Quaternion.Euler(0,-direction*64,0);
            model.Combat(clock,travel>.05f?Mathf.Sin(march):0,wind,
                kick?0:swing,kick?swing:0,hit,weapon,pair,bow);
            eye.Render();
        }

        void OnDestroy()
        {
            if(eye)eye.targetTexture=null;
            if(output){output.Release();Destroy(output);}
            if(stage)Destroy(stage.gameObject);
            foreach(var m in cloth)if(m)Destroy(m);
        }
    }
}
