using System;
using ThreeDragons.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    public static class RelicArt
    {
        static readonly string[] Arms={"qinglong","zhangba","fangtian","shuanggu","yitian","qinggang",
            "longdan","tietai","hudou","guding","sanjian","plain"};
        static readonly string[] Goods={"chitu","jueying","dilu","zhaohuang","wancheng",
            "baima","baoyu","mingjia","chuanguo_yuxi","yuxi","sunzi","gushu","bingfa","nongshu","yinyang"};
        static readonly int[][] Edges={
            new[]{0,344,659,968,1286,1619},new[]{0,350,656,958,1309,1619},new[]{0,357,650,974,1288,1619}};
        static readonly int[] Rows={0,304,648,971};

        public static RawImage Picture(Transform parent,string id)
        {
            int i=Array.IndexOf(Arms,id);
            var go=new GameObject("Art_"+id,typeof(RectTransform),typeof(RawImage));
            go.transform.SetParent(parent,false);
            var image=go.GetComponent<RawImage>();
            image.raycastTarget=false;
            image.texture=Resources.Load<Texture2D>(i>=0?"Relics/Weapons":"Relics/Goods");
            if(i>=0){
                image.uvRect=new Rect((i%6)/6f,i<6?.5f:0,1/6f,.5f);
                image.rectTransform.sizeDelta=new Vector2(102,204);
                image.rectTransform.localRotation=Quaternion.Euler(0,0,i>=3 && i<=5?144:-36);
            }else{
                i=Array.IndexOf(Goods,id);
                if(i<0)throw new ArgumentException(id);
                int row=i/5,col=i%5;
                float w=Edges[row][col+1]-Edges[row][col],h=Rows[row+1]-Rows[row];
                image.uvRect=new Rect(Edges[row][col]/1619f,1-Rows[row+1]/971f,w/1619,h/971);
                image.rectTransform.sizeDelta=new Vector2(w,h)*(174/Mathf.Max(w,h));
            }
            return image;
        }

        static Material metal;
        public static Transform Weapon(Transform parent,string id)
        {
            if(!metal){
                metal=new Material(Resources.Load<Shader>("SilkDance/Silk"));
                metal.mainTexture=Resources.Load<Texture2D>("Relics/Weapons");
            }
            var model=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Relics/"+id),parent,false);
            foreach(var t in model.GetComponentsInChildren<Transform>())t.gameObject.layer=parent.gameObject.layer;
            foreach(var part in model.GetComponentsInChildren<MeshRenderer>())part.sharedMaterial=metal;
            return model.transform;
        }
    }

}
