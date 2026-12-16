using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    internal sealed partial class LuoyangGeometry
    {
        public Mesh MarchPiece(int part,int cloth)
        {
            if(part==0){
                Box(0,.48f,0,.66f,.67f,.48f,cloth);
                Box(0,.76f,0,.72f,.53f,.54f,Slate);
                Box(0,.72f,0,.75f,.09f,.55f,Gold);
                Orb(0,1.53f,0,.3f,.32f,0xe5a574);
                Orb(0,1.74f,0,.39f,.26f,Dark);
                Orb(0,1.97f,0,.12f,.16f,cloth);
                Box(0,1.72f,0,.86f,.08f,.81f,Gold);
            }else if(part==1){
                Box(0,-.55f,.045f,.23f,.58f,.32f,Dark);
            }else if(part==2){
                Box(0,-.54f,0,.24f,.57f,.29f,cloth);
                Box(0,-.65f,0,.21f,.18f,.22f,0xe3ae77);
            }else if(part==4){
                Orb(0,1.02f,0,.48f,.53f,0x8e4426);
                Box(0,.76f,0,.78f,.64f,1.8f,0x924021);
                Box(0,1.15f,.68f,.54f,.8f,.55f,0x753116);
                Box(0,1.66f,.99f,.53f,.44f,.94f,0xab5a2d);
                Box(0,1.74f,1.33f,.55f,.32f,.15f,Gold);
                Box(0,.57f,-.96f,.26f,.8f,.22f,Dark);
                Box(0,1.35f,0,.93f,.1f,.83f,cloth);
                foreach(int side in new[]{-1,1})Box(side*.19f,2,.85f,.13f,.25f,.13f,Dark);
            }else if(part==5){
                Box(0,-.88f,0,.18f,.9f,.21f,0x582a19);
                Box(0,-.91f,.04f,.2f,.17f,.29f,Dark);
            }else{
                Box(0,.28f,0,.09f,3.45f,.09f,Wood);
                Orb(0,3.79f,0,.13f,.18f,Gold);
                Box(0,2.35f,-.87f,.09f,1.28f,1.76f,cloth);
                Box(0,3.58f,-.87f,.13f,.09f,1.8f,Gold);
                Box(0,2.32f,-.87f,.13f,.09f,1.8f,Gold);
                Box(0,2.69f,-.84f,.15f,.6f,.58f,Gold);
            }
            return Finish();
        }
    }

    public sealed class MarchingColumn : MonoBehaviour
    {
        readonly Mesh[] pieces=new Mesh[6];
        readonly Transform[] soldiers=new Transform[9], limbs=new Transform[36];
        Transform banner;
        Camera eye;
        RenderTexture canvas;
        RectTransform image;
        Transform formation;
        Material paint;
        float nextFrame;
        bool riding,resting;
        Vector2 facing;
        readonly Transform[] legs=new Transform[4];

        Transform Model(int part,Transform parent,float x,float y,float z,Material material)
        {
            var go=new GameObject("March",typeof(MeshFilter),typeof(MeshRenderer));
            go.layer=26;
            go.GetComponent<MeshFilter>().sharedMesh=pieces[part];
            go.GetComponent<MeshRenderer>().sharedMaterial=material;
            go.transform.SetParent(parent,false);
            go.transform.localPosition=new Vector3(x,y,z);
            return go.transform;
        }

        public void Build(RectTransform layer,Color32 color,bool rider)
        {
            riding=rider;
            var material=paint=new Material(Resources.Load<Shader>("Luoyang"));
            eye=new GameObject("March camera",typeof(Camera)).GetComponent<Camera>();
            eye.enabled=false;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=Color.clear;
            eye.cullingMask=1<<26;
            eye.orthographic=true;
            eye.orthographicSize=4.8f;
            eye.transform.position=new Vector3(0,-160,0);
            eye.targetTexture=canvas=new RenderTexture(256,256,24);
            var raw=new GameObject("Army",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            image=raw.rectTransform;
            image.SetParent(layer,false);
            image.sizeDelta=Vector2.one*(riding?125:106);
            raw.texture=canvas;
            raw.raycastTarget=false;
            formation=new GameObject("Column").transform;
            formation.SetParent(eye.transform,false);
            formation.localPosition=new Vector3(0,-1.25f,12);
            formation.gameObject.SetActive(false);
            for(int i=0;i<(riding?6:4);i++)
                pieces[i]=new LuoyangGeometry().MarchPiece(i,(color.r<<16)|(color.g<<8)|color.b);
            if(riding){
                eye.orthographicSize=3.4f;
                var horse=Model(4,formation,0,0,0,material);
                var riderBody=Model(0,horse,0,1.12f,0,material);
                for(int i=-1;i<=1;i+=2){
                    Model(1,riderBody,i*.46f,.48f,0,material);
                    var arm=Model(2,riderBody,i*.38f,1.14f,0,material);
                    arm.localRotation=Quaternion.Euler(-45,0,0);
                }
                for(int i=0;i<4;i++)legs[i]=Model(5,horse,i%2==0?-.26f:.26f,.91f,i<2?.62f:-.62f,material);
                return;
            }
            for(int i=0;i<soldiers.Length;i++){
                var unit=soldiers[i]=Model(0,formation,(i%3-1)*1.34f,0,(1-i/3)*1.64f,material);
                for(int j=0;j<4;j++)
                    limbs[4*i+j]=Model(j<2?1:2,unit,(j%2==0?-1:1)*(j<2?.19f:.45f),j<2?.56f:1.19f,0,material);
            }
            banner=Model(3,soldiers[1],.51f,0,.12f,material);
        }

        public void Draw(Vector2 position,Vector2 delta,bool moving)
        {
            image.anchoredPosition=position;
            if(!moving && resting && facing==delta)return;
            if(Time.unscaledTime<nextFrame)return;
            resting=!moving;
            facing=delta;
            nextFrame=Time.unscaledTime+1f/20;
            float elapsed=moving?Time.unscaledTime:0;
            formation.localRotation=Quaternion.Euler(35,0,0)*Quaternion.LookRotation(new Vector3(delta.x,0,delta.y));
            if(riding){
                formation.localPosition=new Vector3(0,-1.25f+.1f*Mathf.Abs(Mathf.Sin(elapsed*15)),12);
                for(int i=0;i<4;i++)
                    legs[i].localRotation=Quaternion.Euler(Mathf.Sin(elapsed*15+i*2.3f)*32,0,0);
            }else{
            for(int i=0;i<soldiers.Length;i++){
                float step=Mathf.Sin(elapsed*12+i*.44f);
                var p=soldiers[i].localPosition;
                p.y=.11f*Mathf.Abs(step);
                soldiers[i].localPosition=p;
                for(int j=0;j<4;j++)
                    limbs[i*4+j].localRotation=Quaternion.Euler(step*(j==0||j==3?33:-33),0,0);
            }
            banner.localRotation=Quaternion.Euler(-5,Mathf.Sin(elapsed*8)*17,0);
            }
            formation.gameObject.SetActive(true);
            eye.Render();
            formation.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if(eye){eye.targetTexture=null;Destroy(eye.gameObject);}
            if(canvas)Destroy(canvas);
            if(paint)Destroy(paint);
            foreach(var piece in pieces)if(piece)Destroy(piece);
        }
    }
}
