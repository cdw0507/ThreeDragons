using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ThreeDragons.Core;
using V=UnityEngine.Vector3;

namespace ThreeDragons.UI
{
    internal sealed partial class LuoyangGeometry
    {
        const int Hair=0x271929, Skin=0xffc396, Wine=0x9b2035, Silk=0x188783;
        void Round(float x,float y,float z,float bottom,float top,float h,int color,float depth=1,int count=24,float pleat=0)
        {
            V Ring(int i,float r,float dy){
                float a=i*2*Mathf.PI/count;
                float size=r*(1+(i%2==0?pleat:0));
                return P(x+size*Mathf.Cos(a),y+dy,z+depth*size*Mathf.Sin(a));
            }
            for(int i=0;i<count;i++)
                Face(Ring(i,bottom,0),Ring(i,top,h),Ring(i+1,top,h),Ring(i+1,bottom,0),color);
        }
        void Pearl(float x,float y,float z,float w,float h,int color,float depth=1)
        {
            for(int j=0;j<9;j++){
                float a=Mathf.PI*j/9,b=Mathf.PI*(j+1)/9;
                Round(x,y-Mathf.Cos(a)*h,z,w*Mathf.Sin(a),w*Mathf.Sin(b),
                    h*(Mathf.Cos(a)-Mathf.Cos(b)),color,depth,18);
            }
        }
        void Goblet()
        {
            Round(0,0,0,.067f,.03f,.028f,Gold);
            Round(0,.028f,0,.027f,.025f,.07f,Teal);
            Round(0,.098f,0,.049f,.11f,.096f,Silk);
            Round(0,.17f,0,.10f,.113f,.026f,Gold);
            Round(0,.196f,0,.113f,.096f,0,Ivory);
            Round(0,.195f,0,.096f,0,0,0xaa451d);
        }
        void Bodice(bool dance,int silk)
        {
            // Collar follows the neckline around the shoulders.
            V Contour(float a,int ring){
                float front=Mathf.Max(0,-Mathf.Sin(a));
                float neck=.35f-.113f*Mathf.Pow(front,6);
                float x=Mathf.Cos(a),z=Mathf.Sin(a);
                switch(ring){
                    case 0:return P(.144f*x,.008f,.113f*z);
                    case 1:return P(.14f*x,.15f,.107f*z);
                    case 2:return P(.19f*x,.224f,.148f*z-.012f);
                    case 3:return P(.202f*x,neck-.016f,.151f*z-.012f);
                    case 4:return P(.203f*x,neck,.152f*z-.012f);
                    case 5:return P(.196f*x,.378f,.116f*z);
                    default:return P(.058f*x,.45f,.058f*z);
                }
            }
            for(int j=0;j<40;j++){
                float a=j*Mathf.PI/20,b=(j+1)*Mathf.PI/20;
                for(int k=0;k<6;k++){
                    int color=k>=4 || (dance && k==0)?Skin:k==3 || (dance&&k==1&&j%5==0)?Gold:silk;
                    Face(Contour(a,k),Contour(a,k+1),Contour(b,k+1),Contour(b,k),color);
                }
            }
            Round(0,.439f,0,.058f,.061f,.127f,Skin);
            Round(0,.455f,0,.063f,.065f,.014f,Gold);
            Round(0,-.038f,0,.177f,.149f,.107f,Gold,.79f);
            Round(0,-.025f,0,.177f,.158f,.068f,dance?0x551737:0x103643,.80f);
            Pearl(0,.01f,-.14f,.036f,.042f,Gold);
            Pearl(0,.01f,-.16f,.019f,.028f,dance?Silk:Wine);
            for(int side=-1;side<=1;side+=2){
                Pearl(side*.18f,.353f,0,.067f,.062f,Skin,1.1f);
                for(int j=0;j<8;j++){
                    float t=j/7f;
                    Pearl(side*.105f*(1-t),.404f-.084f*t,-.094f-.054f*t,.009f,.009f,Gold);
                }
                if(!dance){
                    Face(P(.16f*side,.324f,-.112f),P(.189f*side,.319f,-.094f),
                        P(-.059f*side,.028f,-.124f),P(-.094f*side,.041f,-.115f),0x52cdc4);
                }
            }
            Pearl(0,.306f,-.154f,.016f,.023f,dance?Silk:Wine);
        }

        public Mesh InterludePart(string part,bool dance)
        {
            int robe=dance?Wine:Silk;
            switch(part){
                case "Pavilion":
                    Box(0,-.08f,0,12,.08f,10,0x461f22);
                    for(int i=-10;i<=10;i++)Box(i*.49f,-.02f,0,.483f,.02f,7,0x784032,i%2==0?1:.87f);
                    Round(0,.002f,0,1.54f,0,0,0x9f432d,1,48);
                    foreach(float r in new[]{1.48f,1.41f,1.2f,.54f})Round(0,.006f,0,r,r-.019f,0,Gold,1,48);
                    Box(0,0,3.18f,12,5,.15f,0x132039);
                    Pearl(.09f,1.76f,3,1.26f,1.26f,0xffd68c,.04f);
                    for(int j=0;j<36;j++){
                        float a=j*10*Mathf.Deg2Rad;
                        float x=1.35f*Mathf.Cos(a),y=1.76f+1.35f*Mathf.Sin(a);
                        Pearl(x,y,2.96f,.023f,.023f,Gold);
                    }
                    for(int i=-13;i<=13;i++){
                        if(Mathf.Abs(i)>5)Box(i*.26f,0,2.74f,.043f,3.8f,.08f,0xa84c2a);
                        if(i==0)Box(0,.35f,2.68f,8,.08f,.09f,Gold);
                    }
                    for(int s=-1;s<=1;s+=2){
                        for(int j=0;j<3;j++){
                            float x=s*(1.73f+j*.42f);
                            Round(x,0,2-j*1.7f,.14f,.12f,3.8f,Wine);
                            for(int k=0;k<3;k++)Round(x,.18f+.07f*k,2-j*1.7f,.15f,.15f,.028f,Gold);
                        }
                        for(int i=0;i<5;i++){
                            float x=s*(1.28f+i*.47f), y=2.25f-(i%3)*.35f,z=1.1f+i*.22f;
                            Box(x,y,z,.018f,2,.018f,Gold);
                            Pearl(x,y,z,.18f,.245f,0xff5328);
                            for(int j=-1;j<=1;j++)Round(x,y+j*.183f,z,.19f-.06f*Mathf.Abs(j),.19f-.06f*Mathf.Abs(j),.027f,Gold);
                            Box(x,y-.47f,z,.036f,.24f,.036f,Red);
                        }
                        for(int i=0;i<12;i++){
                            float x=s*(2.2f+i*.18f);
                            Box(x,1.05f+.08f*i,1.9f,.19f,2,.14f,i%2==0?Wine:0x70142b);
                        }
                    }
                    break;
                case "Banquet":
                    Box(0,-.09f,0,4,.09f,1.35f,0x5d241c);
                    Box(0,-.04f,0,.98f,.05f,1.35f,0xa6342b);
                    foreach(int s in new[]{-1,1})Box(s*.48f,.01f,0,.022f,.008f,1.35f,Gold);
                    foreach(float x in new[]{-1.12f,.97f}){
                        Round(x,.01f,0,.24f,.32f,.09f,Teal);
                        Round(x,.10f,0,.33f,0,0,Ivory);
                        for(int i=0;i<14;i++)Pearl(x+R(-.19f,.19f),R(.13f,.21f),R(-.13f,.13f),.074f,.076f,i%2==0?Red:Gold);
                    }
                    Pearl(-.62f,.19f,-.15f,.165f,.19f,Silk);
                    Round(-.62f,.28f,-.15f,.14f,.06f,.13f,Silk);
                    Round(-.62f,.41f,-.15f,.06f,.06f,.095f,Teal);
                    Round(-.62f,.5f,-.15f,.084f,.084f,.03f,Gold);
                    Round(-.62f,.53f,-.15f,.084f,0,0,Dark);
                    break;
                case "Cup":Goblet();break;
                case "Toast":
                    Goblet();
                    Pearl(.062f,.066f,-.039f,.068f,.062f,Skin,1.3f);
                    for(int i=0;i<3;i++)Pearl(.018f,.05f+i*.022f,-.064f,.058f,.014f,Skin,.31f);
                    for(int i=0;i<14;i++)
                        Pearl(.105f+i*.03f,.047f-i*.041f,-.103f-i*.033f,.069f+i*.009f,.087f,
                            i==1?Gold:i==0?Skin:0x243655);
                    break;
                case "Skirt":
                    // A narrow hip yoke opens into a pleated silk hem.
                    Round(0,-.23f,0,.224f,.142f,.235f,robe,.76f,40,.04f);
                    Round(0,-.65f,0,.30f,.224f,.42f,robe,.76f,40,.07f);
                    Round(0,-.99f,0,.47f,.30f,.34f,robe,.76f,40,.14f);
                    Round(0,-.985f,0,.473f,.447f,.05f,Gold,.76f,40,.14f);
                    for(int j=0;j<10;j++){
                        float a=j*Mathf.PI/5;
                        float x=Mathf.Cos(a),z=.76f*Mathf.Sin(a);
                        Face(P(.153f*x,-.01f,.153f*z),P(.246f*x,-.23f,.246f*z),
                            P(.227f*x,-.315f,.227f*z),P(.218f*x,-.23f,.218f*z),Gold);
                    }
                    break;
                case "Coat":
                    Bodice(dance,robe);
                    break;
                case "Face":
                    // Mature oval face, tapered chin, side locks and a flower comb.
                    Round(0,-.016f,0,.036f,.108f,.073f,Skin,1.04f);
                    Round(0,.057f,0,.108f,.151f,.073f,Skin,.99f);
                    Round(0,.13f,0,.151f,.155f,.107f,Skin,.99f);
                    Pearl(0,.218f,.046f,.175f,.185f,Hair);
                    Pearl(0,.393f,.069f,.108f,.11f,Hair);
                    Round(0,.344f,.069f,.111f,.108f,.031f,Gold);
                    Box(0,.395f,.06f,.46f,.009f,.015f,Gold);
                    for(int side=-1;side<=1;side+=2){
                        Pearl(side*.142f,.20f,-.056f,.044f,.124f,Hair);
                        Pearl(side*.126f,.052f,.009f,.034f,.19f,Hair);
                        Pearl(side*.152f,.105f,-.078f,.014f,.016f,Gold);
                        Round(side*.154f,.036f,-.085f,.005f,.005f,.065f,Gold);
                        Pearl(side*.154f,.022f,-.085f,.014f,.028f,dance?Wine:Silk);
                        Pearl(side*.079f,.106f,-.122f,.025f,.009f,0xf3947a,.28f);
                        Face(P(side*.024f,.184f,-.151f),P(side*.082f,.202f,-.136f),
                            P(side*.113f,.194f,-.11f),P(side*.077f,.192f,-.139f),Hair);
                    }
                    Pearl(0,.103f,-.145f,.013f,.021f,0xefaa87);
                    Pearl(0,.061f,-.118f,.026f,.009f,0xae1838,.49f);
                    Pearl(0,.053f,-.113f,.019f,.006f,0xf84c62,.56f);
                    Pearl(0,.212f,-.154f,.009f,.014f,Wine);
                    for(int n=0;n<6;n++){
                        float a=n*Mathf.PI/3;
                        Pearl(.138f+.041f*Mathf.Cos(a),.326f+.041f*Mathf.Sin(a),-.089f,.033f,.032f,dance?0xf25569:0xf79085,.53f);
                    }
                    Pearl(.138f,.326f,-.109f,.023f,.023f,Gold);
                    break;
                case "Eyes":
                    for(int side=-1;side<=1;side+=2){
                        Pearl(side*.061f,0,-.139f,.036f,.0135f,Ivory,.35f);
                        Pearl(side*.054f,0,-.151f,.014f,.014f,Hair,.48f);
                        Pearl(side*.054f-.004f,.004f,-.157f,.004f,.004f,Ivory);
                        Face(P(side*.025f,.005f,-.157f),P(side*.073f,.018f,-.152f),
                            P(side*.111f,.022f,-.125f),P(side*.077f,.008f,-.155f),Hair);
                    }
                    break;
                case "Upper":
                    Round(0,0,0,.065f,.047f,1,Skin);
                    Round(0,.34f,0,.064f,.062f,.10f,Gold);
                    Round(0,.44f,0,.062f,.057f,.21f,robe);
                    break;
                case "Sleeve":
                    Pearl(0,.03f,0,.055f,.14f,robe);
                    Round(0,0,0,.054f,.101f,.73f,robe);
                    Round(0,.69f,0,.102f,.107f,.062f,Gold);
                    Round(0,.752f,0,.107f,.04f,0,0x48162b);
                    Round(0,.75f,0,.041f,.031f,.19f,Skin);
                    Round(0,.86f,0,.045f,.043f,.041f,Gold);
                    Pearl(0,.99f,0,.042f,.135f,Skin,.76f);
                    break;
                case "Ribbon":
                    Box(0,-.067f,0,.126f,.077f,.014f,0xffdec4);
                    Box(.055f,-.069f,-.01f,.011f,.08f,.01f,Gold);
                    Box(-.055f,-.069f,-.01f,.011f,.08f,.01f,Gold);
                    break;
            }
            return Finish();
        }
    }

    public sealed class TavernPerformance : MonoBehaviour
    {
        readonly Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
        readonly Transform[] upper=new Transform[2],sleeve=new Transform[2],cups=new Transform[2];
        readonly Transform[,] ribbons=new Transform[2,14];
        Transform stage,body,face,eyes,skirt;
        float closeness;
        Camera eye;
        Material material;
        RenderTexture target;
        bool dancing,clink;
        float next;
        public float Duration=>dancing?6.4f:4.6f;

        Transform Part(string name,Transform parent)
        {
            if(!meshes.TryGetValue(name,out var mesh))
                meshes[name]=mesh=new LuoyangGeometry().InterludePart(name,dancing);
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.layer=30;
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial=material;
            go.transform.SetParent(parent,false);
            return go.transform;
        }

        AffinityHearts hearts;
        int initialScore,finalScore;

        public void Build(bool dance,int before=0,int after=0)
        {
            dancing=dance;
            closeness=Mathf.Clamp01(before/100f);
            if(before!=after){
                initialScore=before;
                finalScore=after;
                hearts=new AffinityHearts((RectTransform)transform,0);
                hearts.Row.localScale=V.one*1.6f;
            }
            stage=new GameObject("Moon pavilion").transform;
            stage.position=new V(0,-500,0);
            material=new Material(Resources.Load<Shader>("TavernEvening"));
            eye=stage.gameObject.AddComponent<Camera>();
            eye.enabled=false;
            eye.cullingMask=1<<30;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color(.05f,.03f,.08f);
            eye.nearClipPlane=.15f;
            eye.farClipPlane=15;
            eye.fieldOfView=dance?33:29;
            eye.targetTexture=target=new RenderTexture(1120,630,24);
            GetComponent<RawImage>().texture=target;
            var room=new GameObject("Stage").transform;
            room.SetParent(stage,false);
            room.localPosition=new V(0,-1.54f,dance?4.2f:3.2f);
            Part("Pavilion",room);
            Part("Banquet",room).localPosition=new V(0,dance?.58f:.90f,-1.11f);
            body=Part("Coat",room);
            face=Part("Face",body);
            face.localPosition=V.up*.525f;
            face.localScale=V.one*.84f;
            eyes=Part("Eyes",face);
            eyes.localPosition=V.up*.147f;
            skirt=Part("Skirt",body);
            for(int i=0;i<2;i++){
                upper[i]=Part("Upper",body);
                sleeve[i]=Part("Sleeve",body);
                cups[i]=Part(!dance && i==1?"Toast":"Cup",room);
                if(dance)for(int j=0;j<14;j++)ribbons[i,j]=Part("Ribbon",body);
            }
            Sample(0);
        }

        static void Link(Transform t,V a,V b)
        {
            t.localPosition=a;
            t.localScale=new V(1,V.Distance(a,b),1);
            t.localRotation=Quaternion.FromToRotation(V.up,b-a);
        }

        public void Sample(float t)
        {
            if(t<next)return;
            next=t+1f/30;
            float beat=t*Mathf.PI;
            float up=Mathf.SmoothStep(0,1,(t-.36f)/1.12f)*(1-Mathf.SmoothStep(0,1,(t-2.75f)/1.25f));
            float sip=Mathf.SmoothStep(0,1,(t-1.68f)/.7f)*(1-Mathf.SmoothStep(0,1,(t-2.7f)/.8f));
            if(!dancing && t>=1.48f && !clink){clink=true;SoundManager.Ensure().PlaySfx("chime");}
            var room=body.parent;
            room.localRotation=Quaternion.Euler(dancing?-5.5f:-3.8f,0,0);
            // Rotate the entire set around the viewing point, leaving the lens fixed.
            room.localPosition=room.localRotation*new V(0,-1.54f,dancing?4.2f:3.2f);
            float spin=Mathf.SmoothStep(0,1,(t-1.8f)/1.46f)+Mathf.SmoothStep(0,1,(t-4.15f)/1.5f);
            float sway=Mathf.Sin(beat*.7f);
            float look=Mathf.SmoothStep(0,1,(t-2.85f)/.72f);
            float lean=look*(.035f+.095f*closeness);
            float finale=dancing?Mathf.SmoothStep(0,1,(t-5.4f)/.74f):0;
            float turn=dancing?360*spin+25*sway-42*finale:8-11*look;
            body.localPosition=dancing?new V(.36f*sway,1.01f+.028f*Mathf.Cos(beat*2),-(.18f+.21f*closeness)*look):
                new V(.10f-.08f*look,.982f+.012f*Mathf.Sin(beat),-lean);
            body.localRotation=Quaternion.Euler(dancing?-3*sway:-4*up-lean*48,turn,dancing?8*sway:-3*look);
            face.localRotation=Quaternion.Euler(dancing?4*Mathf.Sin(beat):5+9*sip,
                dancing?Mathf.Lerp(-19*sway+12*Mathf.Sin(beat*1.4f),45-25*sway,finale):-turn+10*sip,
                dancing?-8*Mathf.Cos(beat)-closeness*6*finale:3*up+(6+5*closeness)*look);
            float blink=Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(t+.65f,2.24f)-1.12f)/.096f);
            eyes.localScale=new V(1,Mathf.Lerp(.11f,1-.4f*sip,blink),1);
            skirt.localRotation=Quaternion.Euler(0,-19*Mathf.Sin(beat-.45f),dancing?-11*sway:0);
            float flare=dancing?1+.21f*Mathf.Abs(Mathf.Sin(spin*Mathf.PI)):1;
            skirt.localScale=new V(flare,1,flare);
            for(int i=0;i<2;i++){
                int s=i*2-1;
                float wave=beat+s*1.2f;
                V shoulder=new V(s*.19f,.35f,0);
                V hand=new V(s*(.57f+.095f*Mathf.Cos(wave)),.38f+.49f*Mathf.Sin(wave),-.21f);
                if(dancing){
                    var pose=i==0?new V(-.25f,.83f,.02f):new V(.27f,.08f,-.11f);
                    hand=V.Lerp(hand,pose,finale);
                }else{
                    hand=new V(s*.32f,.012f,-.39f);
                    if(i==0)hand=V.Lerp(hand,new V(-.265f,.39f,-.56f),up);
                    else hand=V.Lerp(hand,new V(.117f,.516f,-.118f),look*(.7f+.3f*closeness));
                    hand=V.Lerp(hand,i==0?new V(-.025f,.442f,-.204f):hand,sip);
                }
                V elbow=(shoulder+hand)*.5f+new V(s*.076f,-.119f,.045f);
                Link(upper[i],shoulder,elbow);
                Link(sleeve[i],elbow,hand);
                if(dancing){
                    cups[i].localPosition=new V(s*.36f,.59f,-1.26f);
                    V tail=hand;
                    for(int j=0;j<14;j++){
                        var ribbon=ribbons[i,j];
                        ribbon.localPosition=tail;
                        float lag=wave-j*.34f;
                        ribbon.localRotation=Quaternion.Euler(16*Mathf.Sin(lag),-18*sway,s*(40+52*Mathf.Sin(lag)));
                        tail+=ribbon.localRotation*V.down*.068f;
                    }
                }else{
                    cups[i].localPosition=i==0?room.InverseTransformPoint(body.TransformPoint(hand))-V.up*.05f:
                        V.Lerp(new V(.4f,.91f,-1.32f),new V(.006f,1.297f,-.71f),up*(1-sip));
                    cups[i].localRotation=Quaternion.Euler(i==0?27*sip:0,0,s*up*(1-sip)*8);
                }
            }
            if(hearts!=null){
                var rect=((RectTransform)transform).rect;
                V head=eye.WorldToViewportPoint(face.position+V.up*.58f);
                hearts.Row.anchoredPosition=new Vector2((head.x-.5f)*rect.width,
                    Mathf.Min(rect.height*.5f-22,(head.y-.5f)*rect.height));
                hearts.Change(initialScore,finalScore,t);
            }
            eye.Render();
        }

        void OnDisable(){if(stage)stage.gameObject.SetActive(false);}
        void OnEnable(){if(stage)stage.gameObject.SetActive(true);}

        void OnDestroy()
        {
            if(eye)eye.targetTexture=null;
            if(stage){stage.gameObject.SetActive(false);Destroy(stage.gameObject);}
            foreach(var mesh in meshes.Values)Destroy(mesh);
            if(material)Destroy(material);
            if(target){target.Release();Destroy(target);}
        }
    }
}