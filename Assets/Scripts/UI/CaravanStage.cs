using UnityEngine;
using UnityEngine.UI;
using V=UnityEngine.Vector3;

namespace ThreeDragons.UI
{
    internal sealed partial class LuoyangGeometry
    {
        public Mesh Wagon()
        {
            // Timber bed, tied bales, seat and ox shafts. Travel is along +X.
            Box(-1.42f,.6f,0,2.68f,.24f,1.43f,Dark);
            for(int i=0;i<3;i++){
                Box(-1.78f,.84f+.17f*i,0,1.94f,.15f,1.45f,0xb96b30);
                for(int j=-1;j<=1;j++) Box(-1.8f+.6f*j,1.3f,i*.42f-.42f,.56f,.48f,.4f,0xedd093);
            }
            for(int z=-1;z<=1;z+=2){
                Box(.77f,.93f,z*.51f,2.25f,.13f,.12f,Wood);
                Box(-2.62f,.77f,z*.71f,.12f,1.2f,.11f,Dark);
                Box(-.9f,.77f,z*.71f,.12f,1.2f,.11f,Dark);
            }
            Box(-1.8f,1.65f,0,1.95f,.19f,1.36f,0xd39d51);
            for(int i=0;i<2;i++)Box(-2.3f+i,1.74f,0,.13f,.12f,1.4f,Dark);
            // Seated merchant with bent knees, blue robe and a straw hat.
            Box(-.57f,.84f,0,.59f,.35f,1.1f,Wood);
            Box(-.52f,1.19f,0,.56f,.86f,.66f,0x167488);
            Box(-.52f,1.4f,0,.58f,.13f,.69f,Dark);
            Box(-.47f,2,0,.45f,.5f,.48f,0xffc38b);
            Box(-.47f,2.29f,0,.56f,.18f,.52f,Dark);
            Orb(-.46f,2.48f,0,.65f,.21f,0xffcb61);
            for(int z=-1;z<=1;z+=2){
                Box(-.17f,1.13f,z*.23f,.66f,.27f,.26f,0x275162);
                Box(.08f,.74f,z*.23f,.2f,.46f,.21f,Dark);
                Box(-.18f,1.63f,z*.35f,.68f,.23f,.2f,0x23899a);
                Box(.2f,1.62f,z*.35f,.19f,.2f,.2f,0xffc38b);
            }
            // Ox, yoke and swept horns.
            Box(1.39f,.78f,0,1.54f,.91f,.86f,0x804327);
            Orb(1.79f,1.34f,0,.48f,.58f,0x9f5a33);
            Box(1.96f,1.52f,0,.2f,.2f,1.4f,0xd6a15c);
            Box(2.16f,1.04f,0,.48f,.68f,.65f,0x69361e);
            Box(2.47f,1.16f,0,.57f,.53f,.64f,0x995634);
            Box(2.72f,1.03f,0,.35f,.33f,.55f,0xe4af82);
            Box(2.22f,1.04f,0,.14f,.72f,.7f,Red);
            for(int z=-1;z<=1;z+=2){
                Box(2.43f,1.61f,z*.47f,.17f,.16f,.54f,Ivory);
                Box(2.41f,1.71f,z*.68f,.14f,.25f,.13f,Ivory);
                Box(2.57f,1.44f,z*.33f,.1f,.11f,.04f,Dark);
            }
            return Finish();
        }
        public Mesh CartWheel()
        {
            for(int i=0;i<16;i++){
                V Point(float r,float step,float z){
                    float a=step*Mathf.PI/8;
                    return P(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);
                }
                Face(Point(.7f,i,-.1f),Point(.7f,i+1,-.1f),Point(.7f,i+1,.1f),Point(.7f,i,.1f),Dark);
                for(int side=-1;side<=1;side+=2){
                    float z=.1f*side;
                    Face(Point(.7f,i,z),Point(.7f,i+1,z),Point(.55f,i+1,z),Point(.55f,i,z),0x542818);
                    if(i%2==0)Face(Point(.12f,i-1,z),Point(.12f,i+1,z),Point(.6f,i+.21f,z),Point(.6f,i-.21f,z),Wood);
                }
            }
            Orb(0,0,0,.22f,.22f,Gold);
            return Finish();
        }
        public Mesh OxLeg()
        {
            Box(0,-.69f,0,.21f,.71f,.18f,0x623218);
            Box(.04f,-.81f,0,.26f,.18f,.22f,Dark);
            return Finish();
        }
    }

    // Share a single transparent render target across all columns on the map.
    internal sealed class CaravanStage
    {
        const int Layer=28;
        readonly GameObject stage=new GameObject("Caravan models");
        readonly Mesh body=new LuoyangGeometry().Wagon(),wheel=new LuoyangGeometry().CartWheel(),leg=new LuoyangGeometry().OxLeg();
        readonly Material paint=new Material(Resources.Load<Shader>("Luoyang"));
        readonly RenderTexture atlas=new RenderTexture(512,256,24);
        readonly Camera eye;
        readonly Transform[,] feet=new Transform[8,4],wheels=new Transform[8,2];
        float next;
        public CaravanStage()
        {
            stage.transform.position=new V(0,-150,0);
            eye=stage.AddComponent<Camera>();
            eye.enabled=false;
            eye.orthographic=true;
            eye.orthographicSize=7;
            eye.aspect=2;
            eye.cullingMask=1<<Layer;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=Color.clear;
            eye.allowHDR=false;
            eye.targetTexture=atlas;
            stage.transform.rotation=Quaternion.Euler(33,0,0);
            Transform Place(Transform parent,Mesh mesh,V pos){
                var go=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                go.layer=Layer;
                go.transform.SetParent(parent,false);
                go.transform.localPosition=pos;
                go.GetComponent<MeshFilter>().sharedMesh=mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial=paint;
                return go.transform;
            }
            for(int i=0;i<8;i++){
                var cart=Place(stage.transform,body,new V((i%4-1.5f)*7,(i/4-.5f)*7-1.12f,32));
                cart.rotation=Quaternion.Euler(0,-45*i,0);
                for(int j=0;j<2;j++)
                    wheels[i,j]=Place(cart,wheel,new V(-1.54f,.71f,(2*j-1)*.84f));
                for(int j=0;j<4;j++)
                    feet[i,j]=Place(cart,leg,new V(j<2?.87f:1.92f,.84f,(j%2*2-1)*.31f));
            }
        }
        public void Face(RawImage image,Vector2 travel)
        {
            int i=(Mathf.RoundToInt(Mathf.Atan2(travel.y,travel.x)*4/Mathf.PI)+8)%8;
            image.texture=atlas;
            image.uvRect=new Rect((i%4)*.25f,(i/4)*.5f,.25f,.5f);
        }
        public void Draw()
        {
            if(Time.time<next && atlas.IsCreated())return;
            next=Time.time+1f/15;
            for(int i=0;i<8;i++){
                for(int j=0;j<2;j++)wheels[i,j].localRotation=Quaternion.Euler(0,0,-Time.time*92);
                for(int j=0;j<4;j++)feet[i,j].localRotation=Quaternion.Euler(0,0,
                    23*Mathf.Sin(Time.time*5+i+(j==0||j==3?0:Mathf.PI)));
            }
            eye.Render();
        }
        public void Dispose()
        {
            if(eye)eye.targetTexture=null;
            foreach(Object item in new Object[]{stage,atlas,body,wheel,leg,paint})if(item)Object.Destroy(item);
        }
    }
}
