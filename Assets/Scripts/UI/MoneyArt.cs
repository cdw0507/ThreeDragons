using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    // All values remain in the game's existing personal-gold units.
    public static class MoneyArt
    {
        public static readonly int[] Units={1,10,100};
        public static readonly string[] Names={"은화","금화","금괴"};
        static readonly Sprite[,] cache=new Sprite[3,5];
        public static int Count(int value,int kind)=>kind==2?value/100:value/Units[kind]%10;

        public static void Balance(Image image,int amount)
        {
            int kind=amount>=100?2:amount>=10?1:0;
            image.enabled=amount>0;
            image.sprite=Stack(kind,Count(amount,kind));
        }

        public static Sprite Stack(int kind,int number)
        {
            int count=Mathf.Clamp(number,1,5);
            if(cache[kind,count-1])return cache[kind,count-1];
            const int size=128;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true);
            var pixels=new Color32[size*size];
            Color metal=kind==0?new Color(.76f,.85f,.97f):new Color(1,.69f,.16f);
            for(int piece=0;piece<count;piece++){
                float middle=68+(piece-(count-1)*.5f)*12;
                for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                    float u=(x-64)/54f,v=(y-middle)/29f;
                    float d=Mathf.Sqrt(u*u+v*v);
                    float light;
                    if(kind==2){
                        float edge=1-Mathf.Abs(u);
                        if(v<-.97f||v>.85f||edge<0)continue;
                        if(v<-.58f+Mathf.Abs(u)*.29f)light=.62f;
                        else if(edge<.19f+.09f*v)light=u<0?1.28f:.75f;
                        else light=Mathf.Abs(v)<.12f&&Mathf.Abs(u)<.32f?.86f:1.13f;
                    }else{
                        if(d>1){
                            if(v>0 || u*u+(v+.39f)*(v+.39f)>1)continue;
                            light=.65f+.11f*Mathf.Cos(x*.85f);
                        }else if(d>.87f)light=1.35f;
                        else if(d>.79f||Mathf.Max(Mathf.Abs(u),Mathf.Abs(v))<.25f)light=.63f;
                        else light=1.05f;
                    }
                    var color=metal*(light-u*.16f+v*.1f);
                    if(light>1)color=Color.Lerp(color,Color.white,(light-1)*1.65f);
                    color.a=1;
                    pixels[y*size+x]=color;
                }
            }
            texture.SetPixels32(pixels);
            texture.wrapMode=TextureWrapMode.Clamp;
            texture.filterMode=FilterMode.Trilinear;
            texture.Apply(true,true);
            return cache[kind,count-1]=Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }
    }
}
