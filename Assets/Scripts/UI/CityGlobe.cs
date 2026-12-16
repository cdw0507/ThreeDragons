using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    static class CityGlobe
    {
        static Sprite disc;
        public static Sprite Disc {
            get {
                if(disc)return disc;
                const int size=160;
                var t=new Texture2D(size,size,TextureFormat.RGBA32,false);
                for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                    float r=Vector2.Distance(new Vector2(x,y),Vector2.one*79.5f);
                    t.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(80-r)));
                }
                t.Apply(false,true);
                return disc=Sprite.Create(t,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            }
        }
        public static Image Layer(RectTransform root,Sprite sprite)
        {
            var layer=UiFactory.CreatePanel(root,"Map",Color.white);
            UiFactory.Stretch(layer);
            var image=layer.GetComponent<Image>();
            image.sprite=sprite;
            image.raycastTarget=false;
            return image;
        }
    }
}
