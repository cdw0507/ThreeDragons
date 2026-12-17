using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using Random = System.Random;

namespace ThreeDragons.UI
{
    // One static mesh for the quarter. Units are metres, south faces -Z.
    internal sealed partial class LuoyangGeometry
    {
        readonly List<V> vertices = new List<V>();
        readonly List<Color32> colors = new List<Color32>();
        readonly List<int> indices = new List<int>();
        readonly Random random = new Random(184);
        const int Wood=0x853729, Dark=0x472d28, Red=0xc54727, Gold=0xf3b54f,
            Teal=0x246470, Slate=0x465264, Stone=0xc1b8a3, Ivory=0xffe2ae;
        float R(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());
        static V P(float x,float y,float z) => new V(x,y,z);
        static Color32 Tint(int c,float k) => new Color32(
            (byte)Mathf.Min(255,(c>>16)*k),(byte)Mathf.Min(255,((c>>8)&255)*k),
            (byte)Mathf.Min(255,(c&255)*k),255);

        void Face(V a,V b,V c,V d,int color,float f=1)
        {
            var tint=Tint(color,f);
            int i=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
            for(int j=0;j<4;j++) colors.Add(tint);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i); indices.Add(i+2); indices.Add(i+3);
        }
        void Box(float x,float y,float z,float w,float h,float d,int c,float f=1)
        {
            V a=P(x-w/2,y,z-d/2), b=a+V.right*w, e=a+V.forward*d, g=b+V.forward*d, t=V.up*h;
            Face(a+t,e+t,g+t,b+t,c,f);
            Face(a,a+t,b+t,b,c,.92f*f); Face(g,g+t,e+t,e,c,.88f*f);
            Face(e,e+t,a+t,a,c,.74f*f); Face(b,b+t,g+t,g,c,.8f*f);
            if(y>0) Face(a,b,g,e,c,.55f*f);
        }
        // Rounded crowns, stones, lanterns and cloth bundles.
        void Orb(float x,float y,float z,float w,float h,int c)
        {
            V p=P(x,y,z);
            float start=R(0,3);
            V At(int i,float v,float r) {
                float a=start+i*Mathf.PI/3;
                return p+P(Mathf.Cos(a)*w*r,v*h,Mathf.Sin(a)*w*r);
            }
            for(int i=0;i<6;i++) {
                V a=At(i,-.4f,.86f),b=At(i+1,-.4f,.86f),e=At(i,.38f,1),g=At(i+1,.38f,1);
                Face(a,b,g,e,c,R(.77f,.92f));
                Face(e,g,p+V.up*h,e,c,R(.96f,1.12f));
                Face(b,a,p-V.up*h,b,c,.62f);
            }
        }
        void Tree(float x,float z,float h,int c=0x649147)
        {
            Box(x,0,z,.26f,h*.8f,.26f,Dark);
            for(int i=0;i<6;i++) {
                float a=1.257f*i, r=i==5?0:h*.19f;
                Orb(x+Mathf.Cos(a)*r,h*(i==5?.96f:R(.58f,.82f)),z+Mathf.Sin(a)*r,
                    h*R(.19f,.29f),h*.24f,c);
            }
        }

        // Four curved hip surfaces, tile channels and raised corner seams.
        void Roof(float x,float y,float z,float w,float d,float h,int color,bool imperial)
        {
            float ridge=Mathf.Max(.18f,(w-d)*.44f);
            for(int side=0;side<4;side++) {
                bool end=side>=2;
                float sign=side%2==0?1:-1;
                V Point(float u,float v) {
                    float lift=.22f*Mathf.Pow(Mathf.Abs(u),4)*(1-v);
                    float height=y+h*(v*(.54f+.46f*v)+lift);
                    return P(x+(end?sign:u)*Mathf.Lerp(w/2,ridge,v),height,
                        z+(end?u:sign)*d*.5f*(1-v));
                }
                int n=Mathf.CeilToInt((end?d:w)*4);
                for(int i=0;i<n;i++) {
                    float a=2f*i/n-1,b=2f*(i+1)/n-1;
                    float f=R(.92f,1.08f);
                    for(int j=0;j<4;j++) {
                        float v=j*.25f,t=v+.25f;
                        Face(Point(a,v),Point(b,v),Point(b,t),Point(a,t),color,f);
                        V offset=V.up*.023f;
                        Face(Point(a,v)+offset,Point(Mathf.Lerp(a,b,.22f),v)+offset,
                            Point(Mathf.Lerp(a,b,.22f),t)+offset,Point(a,t)+offset,
                            i==0 && imperial?Gold:color,1.35f);
                    }
                    V p=Point(a,0),q=Point(b,0);
                    Face(p,q,q-V.up*.17f,p-V.up*.17f,Dark);
                    Face(p,q,q-V.up*.045f,p-V.up*.045f,imperial?Gold:Stone);
                    if(imperial && i%2==0) Orb(p.x,p.y-.11f,p.z,.061f,.061f,Gold);
                }
                if(!end) foreach(int s in new[]{-1,1}) {
                    for(int j=0;j<6;j++) {
                        V a=Point(s,j/6f),b=Point(s,(j+1)/6f);
                        Face(a,b,b+V.up*.14f,a+V.up*.14f,imperial?Gold:Stone);
                    }
                }
            }
            Box(x,y+h,z,2*ridge+.48f,.19f,.24f,imperial?Gold:Stone);
            foreach(int s in new[]{-1,1})
                Box(x+s*(ridge+.16f),y+h,z,.18f,.46f,.26f,imperial?Gold:Slate);
        }
        void Hall(float x,float z,float w,float d,int roof,bool grand=false,float floor=0)
        {
            float baseY=floor+(grand?.85f:.34f), h=grand?3.1f:2.25f;
            Box(x,floor,z,w+1,baseY-floor,d+1,Stone);
            Box(x,baseY-.15f,z,w+1.25f,.15f,d+1.25f,0xeee0c3);
            Box(x,baseY,z,w-.35f,h,d-.65f,Ivory);
            int bays=grand?5:3;
            float front=z-d/2;
            for(int i=0;i<=bays;i++) {
                float X=x-w/2+w*i/bays;
                foreach(int s in new[]{-1,1}){
                    Box(X,baseY,z+s*d/2,.23f,h,.23f,grand?Red:Wood);
                    Box(X,baseY+h-.37f,z+s*d/2,.53f,.22f,.48f,grand?Gold:Dark);
                    Box(X,baseY,z+s*d/2,.32f,.21f,.32f,Slate);
                }
                if(i==bays) continue;
                float m=X+w/bays/2;
                bool door=i==bays/2;
                Box(m,baseY+(door?0:.53f),front+.29f,w/bays*.74f,h-(door?.35f:1),.1f,door?Dark:0x653c2c);
                for(int a=-2;a<=2;a++) Box(m+a*w/bays*.128f,baseY+.61f,front+.22f,
                    .045f,h-1.18f,.06f,door?Wood:0xf0b367);
                if(i==1 || i==bays-2) {
                    Box(X,baseY+h-1,front-.41f,.04f,1,.04f,Gold);
                    Orb(X,baseY+h-.85f,front-.41f,.23f,.35f,0xf0411d);
                }
            }
            for(int i=0;i<5;i++) Box(x,floor,front-.55f-i*.27f,w*.38f,
                (baseY-floor)*(5-i)/5,.3f,Stone,1.06f);
            Box(x,baseY+h-.26f,z,w+.8f,.28f,d+.72f,Wood);
            Box(x,baseY+h-.33f,z,w+.77f,.08f,d+.65f,grand?Gold:Dark);
            Box(x,baseY+h-.6f,front-.51f,w*.22f,.54f,.14f,0x19373c);
            for(int i=-1;i<=1;i++) Box(x+i*.32f,baseY+h-.49f,front-.6f,.16f,.26f,.06f,Gold);
            Roof(x,baseY+h,z,w+1.9f,d+1.95f,grand?2.25f:1.56f,roof,grand);
            if(grand) {
                Box(x,baseY+h+1.45f,z,w*.78f,1.12f,d*.76f,Wood);
                for(int i=-4;i<=4;i++) Box(x+i*w*.084f,baseY+h+1.5f,z-d*.39f,.15f,1,.2f,Gold);
                Roof(x,baseY+h+2.5f,z,w+.1f,d+.4f,2.45f,roof,true);
            }
        }

        void Stall(float x,float z,int cloth)
        {
            foreach(int i in new[]{-1,1})
                Box(x+1.48f*i,0,z,.11f,2.52f,.12f,Wood);
            Box(x,0,z-.85f,3,.85f,1,Wood);
            for(int i=0;i<7;i++) {
                float a=x-1.75f+i*.5f;
                V p=P(a,2.7f,z+.4f), q=P(a,2.08f,z-1.78f);
                int c=i%3==0?Ivory:cloth;
                Face(p,p+V.right*.5f,q+V.right*.5f,q,c);
                Face(q,q+V.right*.5f,q+P(.5f,-.22f,0),q-P(0,.22f,0),c);
                Orb(a+.23f,.93f,z-.97f,.21f,.21f,i%3==0?Gold:0x90ad45);
            }
        }
        void Wall(float x,float z,float w,float d)
        {
            Box(x,0,z,w,1.3f,d,0xf2d9ae);
            Box(x,1.3f,z,w+.25f,.23f,d+.25f,Slate);
            Box(x,0,z,w+.12f,.32f,d+.12f,Stone);
        }

        public Mesh City(bool capital=true, int cultivation=70, int commerce=75, int training=60, int development=70)
        {
            Box(0,-1,0,148,1,148,0xb4ad69);
            Box(0,-.16f,0,66,.18f,49,0xe0be8c);
            // Broad avenues, edging stones and a paved palace forecourt.
            for(int i=-24;i<=24;i++) foreach(int k in new[]{-1,1}) {
                Box(k*3.1f,.02f,i,.36f,.07f,.97f,Stone,R(.84f,1.12f));
                Box(i,.02f,k*2.3f,.96f,.06f,.32f,Stone,R(.8f,1.1f));
            }
            for(int i=-8;i<=8;i++) for(int j=0;j<10;j++)
                Box(i*1.06f,.025f,3+j*.72f,1.045f,.08f,.708f,0xdbcbb0,R(.94f,1.05f));
            for(int s=-1;s<=1;s+=2) {
                Wall(11*s,11,.38f,14);
                Wall(7*s,4,8,.38f);
                for(int i=0;i<5;i++) Tree(s*9.4f,6+i*2.75f,R(2.7f,4.2f));
                for(int i=0;i<7;i++){
                    float z=-18+i*6;
                    if(i==3 || s<0 && i<=2)continue;
                    Hall(s*27,z,6.2f,3.7f,i%2==0?Slate:0x965037);
                    if(i!=3) Tree(s*31,z+1,R(3,5),i%3==0?0xd07d32:0x658338);
                }
                for(int j=0;j<15;j++){
                    Box(s*(j*1.4f+.7f),.018f,-10,1.38f,.035f,2.7f,0xc9ae81,R(.95f,1.04f));
                    Box(s*21,.018f,j*2-20,2.5f,.035f,1.97f,0xc9ae81,R(.95f,1.04f));
                }
            }
            Hall(0,13.4f,capital?12.6f:10,6.6f,capital?Teal:Slate,capital);
            Hall(0,4.95f,5.1f,2.1f,Teal);

            // West fields with irrigation ditches, grain stores and harvest rows.
            for(int i=0;i<3;i++) {
                float x=-40.6f+i*2.57f;
                Box(x,0,8,2.52f,.11f,10,0x578b8a);
                for(int j=0;j<5;j++) {
                    Box(x,0,4+j*2,2.32f,.15f,1.87f,0x91633a);
                    for(int k=0;k<5;k++)
                        Box(x-.91f+.45f*k,.15f,4+j*2,.34f,.08f+cultivation*.004f,1.64f,
                            j%2==0?0xbac549:0x80a240,R(.88f,1.09f));
                }
            }
            Hall(-38.4f,16,6,3.6f,0x956538);
            // East drill yard, command hall, drum stand and standards.
            Hall(16,13,6,4,Slate);
            Box(16,0,6.5f,7,.12f,7,0xbd8f5f);
            for(int j=0;j<2+Mathf.Clamp(training/25,0,4);j++) {
                float z=4+j;
                Box(18.8f,0,z,.16f,3,.16f,Wood);
                Box(18.35f,2,z,.83f,.92f,.1f,Red);
                Box(18.35f,2.32f,z-.06f,.27f,.26f,.04f,Gold);
            }
            foreach(int i in new[]{-1,1}) {
                Box(16+i*2,.1f,4,.33f,1.3f,.3f,Wood);
                Box(16+i*2,1,4,1.3f,.2f,.2f,Dark);
                Orb(16+i*2,1.55f,4,.28f,.32f,0xc3995a);
            }
            Hall(-11,-5.3f,7,3.6f,0x894433);
            for(int i=0;i<2+Mathf.Clamp(commerce/35,0,2);i++)
                Stall(5.6f+4*i,-4.4f,i%2==0?Red:Teal);
            Hall(11,-15.2f,6.8f,3.8f,Slate);
            Hall(-11,-15,7,3.6f,Teal);
            Wall(-16,-15,.35f,7); Wall(-6,-15,.35f,7);

            // The academy has a clear forecourt. Keep the west gate on the farm road.
            Box(-25,.01f,-15,8,.06f,8,0xdeb987);
            Hall(-26,-15,6,3,Teal);
            Tree(-28,-11.7f,3.4f,0xba552a);
            Tree(-28,-18.3f,3.4f,0xba552a);
            Box(-31,0,0,23,.06f,3.4f,0xc9ae81);
            foreach(int side in new[]{-1,1}){
                Wall(side*32,11.5f,.85f,19);
                Wall(side*32,-12.5f,.85f,21);
                Wall(side*17.8f,-23,28.4f,.85f);
                for(int i=0;i<1+Mathf.Clamp(development/40,0,2);i++)Hall(side*(7+i*6),-26,4.3f,3.4f,Slate);
            }
            foreach(int side in new[]{-1,1})Box(-32,0,side*2.55f,2,3,1.1f,Stone);
            Hall(-32,0,3,6,Slate,false,3);
            for(int i=0;i<6;i++) {
                Box(6+i*1.18f,0,-8,1,.66f,.68f,0xb37842);
                Box(6+i*1.18f,.65f,-8,1.06f,.06f,.74f,0x80512e);
            }
            foreach(V p in new[]{P(-5,0,-6),P(5,0,-14),P(17,0,-15),P(-17,0,-6),P(16,0,-8),P(-18,0,-17)})
                Tree(p.x,p.z,4.2f,p.x<0?0xba552a:0x629544);
            // South gate. Leave the passage through the middle open.
            for(int s=-1;s<=1;s+=2) Box(3*s,0,-23,2.2f,3.6f,2.6f,Stone);
            Hall(0,-23,7,2.7f,Slate,false,3.6f);
            for(int i=-5;i<=5;i++) {
                Box(i*6,0,21,6,4,2.4f,0x958779);
                for(int j=0;j<5;j++) Box(i*6+j*1.2f-2.4f,4,20.1f,.78f,.64f,.61f,Stone);
                if(i%3==0) Hall(i*6,21,4,3,Slate,false,4);
            }
            for(int i=0;i<64;i++) Tree(R(-52,52),R(24,42),R(4,9));
            for(int i=0;i<8;i++) {
                float x=(i%2==0?-1:1)*(4.1f+i/2*2.41f);
                Box(x,0,3,.19f,2.67f,.19f,Red);
                Box(x,2.68f,3,.3f,.22f,.3f,Gold);
                Box(x,1.29f,3,.76f,1.32f,.09f,i%4<2?Red:Teal);
                Box(x,1.75f,2.93f,.3f,.54f,.05f,Gold);
            }
            return Finish();
        }

        public Mesh Prison()
        {
            // Cutaway of the prison yard and the barred corridor behind it.
            for(int x=-7;x<=7;x++)for(int z=-4;z<=4;z++)
                Box(x,0,z,.986f,.1f,.986f,0x9a8c79,R(.82f,1.07f));
            for(int row=0;row<8;row++){
                for(int x=-5;x<=5;x++)
                    Box(x*1.4f+row%2*.35f,row*.47f,4.6f,1.375f,.46f,.5f,0x706863,R(.74f,1.1f));
                for(int side=-1;side<=1;side+=2)
                    for(int z=-4;z<=4;z++)
                        Box(side*7.6f,row*.47f,z,.4f,.46f,.98f,Slate,R(.8f,1.1f));
            }
            for(int x=-7;x<=7;x++){
                Box(x,0,3.5f,.13f,3.4f,.14f,Dark);
                Box(x+.5f,0,3.5f,.12f,3.4f,.14f,Dark);
            }
            for(int h=0;h<=3;h+=3)Box(0,h,3.5f,15,.28f,.32f,Wood);
            for(int side=-1;side<=1;side+=2){
                for(int j=0;j<2;j++){
                    float x=side*(3.2f+j*3);
                    Box(x,.1f,2,2.5f,.16f,1.62f,Wood);
                    Box(x,.26f,2,2.36f,.09f,1.49f,0xbd995b);
                    Box(x+.8f,.35f,2,.5f,.22f,1,0xd9cbb5);
                }
                for(int z=-4;z<=4;z+=4){
                    Box(side*7.3f,0,z,.35f,4,.35f,Wood);
                    Box(side*7,2,z,.54f,.78f,.54f,0xff9737);
                    Box(side*7,2.8f,z,.64f,.12f,.64f,Dark);
                }
                Box(side*7.3f,3.8f,0,.48f,.3f,9,Dark);
            }
            for(int i=-14;i<=14;i++)Box(i*.5f,0,-4.6f,.13f,.85f,.14f,Dark);
            Box(0,.85f,-4.6f,15,.18f,.23f,Wood);
            return Finish();
        }

        public Mesh Person(int kind)
        {
            int cloth=new[]{0xab3023,0x284f82,0x25816e,0xd88a34,0x754677}[kind];
            // Tapered robe and contrasting folded collar.
            for(int i=0;i<4;i++){
                float a=i*Mathf.PI*.5f;
                V pa=P(Mathf.Cos(a)*.31f,.39f,Mathf.Sin(a)*.31f);
                V pb=P(-Mathf.Sin(a)*.31f,.39f,Mathf.Cos(a)*.31f);
                Face(pa,pb,pb*.72f+V.up*.64f,pa*.72f+V.up*.64f,cloth);
            }
            Box(0,.91f,0,.49f,.46f,.34f,cloth);
            Box(0,.91f,0,.52f,.1f,.37f,Dark);
            foreach(int s in new[]{-1,1}) {
                Box(.14f*s,0,0,.16f,.42f,.24f,Dark);
                Box(.28f*s,.78f,0,.15f,.53f,.28f,cloth);
                Box(.28f*s,.7f,0,.13f,.12f,.19f,0xe7a368);
            }
            Face(P(-.19f,1.37f,.18f),P(-.1f,1.37f,.18f),P(.14f,.99f,.18f),P(.06f,.99f,.18f),Ivory);
            Face(P(.19f,1.37f,.18f),P(.1f,1.37f,.18f),P(-.02f,1.2f,.18f),P(.02f,1.14f,.18f),Ivory);
            Orb(0,1.54f,0,.244f,.3f,0xe7a368);
            Orb(0,1.74f,0,kind==3?.39f:.27f,.192f,kind==3?Gold:Dark);
            if(kind!=3) Orb(0,1.95f,0,.122f,.13f,kind==0?Red:Dark);
            if(kind==1 || kind==4) {
                Box(0,1.83f,0,.5f,.16f,.47f,Dark);
                Box(0,1.87f,.24f,.14f,.08f,.025f,Gold);
            }
            if(kind==3) Box(0,.89f,-.29f,.55f,.43f,.3f,Wood);
            if(kind==0) Box(0,.57f,-.23f,.56f,.81f,.09f,Red);
            return Finish();
        }

        Mesh Finish()
        {
            var m=new Mesh { name="Luoyang",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32 };
            m.SetVertices(vertices); m.SetColors(colors); m.SetTriangles(indices,0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }
    }
}
