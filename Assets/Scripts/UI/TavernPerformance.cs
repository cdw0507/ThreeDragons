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
                    Round(0,-.99f,0,.48f,.164f,.98f,robe,.82f,40,.12f);
                    Round(0,-.97f,0,.49f,.467f,.068f,Gold,.82f,40,.12f);
                    Round(0,-.90f,0,.464f,.45f,.03f,Ivory,.82f,40,.12f);
                    break;
                case "Coat":
                    Round(0,-.04f,0,.17f,.224f,.405f,robe,.68f);
                    Round(0,.365f,0,.224f,.092f,.078f,robe,.68f);
                    Round(0,.42f,0,.069f,.068f,.14f,Skin);
                    Round(0,-.04f,0,.19f,.19f,.098f,Gold,.73f);
                    Round(0,-.015f,0,.195f,.195f,.05f,dance?Teal:Wine,.73f);
                    for(int s=-1;s<=1;s+=2){
                        Face(P(.108f*s,.437f,-.08f),P(.16f*s,.408f,-.09f),
                            P(-.035f*s,.124f,-.15f),P(-.075f*s,.144f,-.15f),Ivory);
                    }
                    Pearl(0,.015f,-.148f,.047f,.047f,Gold);
                    break;
                case "Face":
                    Pearl(0,.14f,0,.158f,.197f,Skin,.94f);
                    Pearl(0,.205f,.043f,.187f,.206f,Hair);
                    Pearl(0,.406f,.062f,.118f,.115f,Hair);
                    Round(0,.34f,.062f,.124f,.117f,.032f,Gold);
                    Box(0,.401f,.065f,.47f,.012f,.019f,Gold);
                    Pearl(.222f,.4f,.055f,.037f,.037f,Wine);
                    for(int s=-1;s<=1;s+=2){
                        Pearl(.142f*s,.237f,-.052f,.054f,.122f,Hair);
                        Pearl(.061f*s,.136f,-.143f,.024f,.011f,Hair,.38f);
                        Pearl(.065f*s,.176f,-.138f,.032f,.006f,Hair,.24f);
                        Pearl(.165f*s,.07f,-.055f,.018f,.047f,Gold);
                        Pearl(.085f*s,.094f,-.121f,.024f,.01f,0xef8866,.28f);
                    }
                    Pearl(0,.056f,-.131f,.026f,.009f,Wine,.44f);
                    break;
                case "Upper":
                    Round(0,0,0,.096f,.088f,1,robe);
                    break;
                case "Sleeve":
                    Round(0,0,0,.09f,.132f,.86f,robe);
                    Round(0,.77f,0,.135f,.14f,.094f,Gold);
                    Pearl(0,.97f,0,.054f,.19f,Skin);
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
        Transform stage,body,face,skirt;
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

        public void Build(bool dance)
        {
            dancing=dance;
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
            face.localPosition=V.up*.49f;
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
            body.localPosition=dancing?new V(.46f*Mathf.Sin(beat*.7f),1.01f+.035f*Mathf.Cos(beat*2),0):
                new V(.12f,.974f+.024f*Mathf.Sin(beat),0);
            body.localRotation=Quaternion.Euler(0,dancing?360*spin+24*Mathf.Sin(beat):6, dancing?8*Mathf.Sin(beat):0);
            face.localRotation=Quaternion.Euler(dancing?-5:6-17*sip,8*Mathf.Sin(beat),-6*Mathf.Cos(beat));
            skirt.localRotation=Quaternion.Euler(0,-18*Mathf.Sin(beat),dancing?-6*Mathf.Sin(beat):0);
            for(int i=0;i<2;i++){
                int s=i*2-1;
                float wave=beat+s*1.2f;
                V shoulder=new V(s*.19f,.35f,0);
                V hand=new V(s*(.57f+.095f*Mathf.Cos(wave)),.38f+.49f*Mathf.Sin(wave),-.21f);
                if(!dancing){
                    hand=new V(s*.32f,.012f,-.39f);
                    if(i==0)hand=V.Lerp(hand,new V(-.265f,.39f,-.56f),up);
                    hand=V.Lerp(hand,i==0?new V(-.018f,.43f,-.235f):hand,sip);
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
                        ribbon.localRotation=Quaternion.Euler(0,0,s*(37+50*Mathf.Sin(wave-j*.34f)));
                        tail+=ribbon.localRotation*V.down*.068f;
                    }
                }else{
                    cups[i].localPosition=i==0?room.InverseTransformPoint(body.TransformPoint(hand))-V.up*.05f:
                        V.Lerp(new V(.4f,.91f,-1.32f),new V(.006f,1.297f,-.71f),up*(1-sip));
                    cups[i].localRotation=Quaternion.Euler(i==0?27*sip:0,0,s*up*(1-sip)*8);
                }
            }
            eye.Render();
        }

        void OnDisable(){if(stage)stage.gameObject.SetActive(false);}
        void OnEnable(){if(stage)stage.gameObject.SetActive(true);}

        void OnDestroy()
        {
            if(eye)eye.targetTexture=null;
            if(stage)Destroy(stage.gameObject);
            foreach(var mesh in meshes.Values)Destroy(mesh);
            if(material)Destroy(material);
            if(target){target.Release();Destroy(target);}
        }
    }
}