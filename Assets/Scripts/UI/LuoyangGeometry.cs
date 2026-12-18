using System.Collections.Generic;
using UnityEngine;
using ThreeDragons.Core;
using V = UnityEngine.Vector3;
using Random = System.Random;

namespace ThreeDragons.UI
{
    // Geometry, collision and navigation all measure from the same front wall.
    internal readonly struct CityHall
    {
        public readonly V center,inward;
        public readonly float width,depth;
        public CityHall(float x,float z,float w,float d){
            center=new V(x,0,z);width=w;depth=d;
            inward=V.forward; // All public doors open south, toward the main gate.
        }
        public V Front=>center-inward*(depth*.5f);
        public V Approach=>Front-inward*1.25f+V.up*.13f;
        public bool InDoor(V p,float margin){
            V delta=Front-p;
            float ahead=V.Dot(delta,inward);
            return ahead>=-margin && ahead<=1.65f+margin &&
                Mathf.Abs(delta.x*inward.z-delta.z*inward.x)<=1.22f+margin;
        }
        public bool Contains(V p){
            V delta=center-p;
            return Mathf.Abs(V.Dot(delta,inward))<depth*.5f+.48f &&
                Mathf.Abs(delta.x*inward.z-delta.z*inward.x)<width*.5f+.48f;
        }
    }

    internal sealed class CityPlan
    {
        public const float West=-32, South=-23, ShadowRadius=64;
        public static readonly CityHall[] Halls={
            new CityHall(-44,13.4f,12.6f,6.6f), new CityHall(10,-5.6f,7,3.6f),
            new CityHall(0,4.95f,5.1f,2.1f), new CityHall(19,13.4f,12.6f,6.6f),
            new CityHall(-11,-5.3f,7,3.6f), new CityHall(-11,-15,7,3.6f),
            new CityHall(-38.5f,-3.5f,6.8f,3.4f), new CityHall(-19,12.6f,9.4f,5.6f)
        };
        public readonly int tier;
        public readonly float east,north;
        public readonly List<V> houses=new List<V>(),shops=new List<V>();
        public CityPlan(int development){
            tier=development>=80?3:development>=65?2:development>=45?1:0;
            east=34+6*tier;north=21+5*tier;
            foreach(int side in new[]{-1,1}){
                for(int i=0;i<2+tier;i++)houses.Add(new V(side*(7+6*i),0,-27));
                for(int i=0;i<=tier;i++)houses.Add(new V(side*(8+6*i),0,-33));
            }
            for(int i=0;i<3;i++)houses.Add(new V(-27,0,6+5*i));
            houses.Add(new V(-27,0,-15));
            houses.Add(new V(11,0,-15));
            houses.Add(new V(-49,0,-3.5f));
            for(int col=0;col<=tier;col++){
                float x=29+6*col;
                for(int row=-3;row<=3;row++){
                    if(row==0)continue;
                    if(row==-1 || row==1)shops.Add(new V(x,0,row*6));
                    else houses.Add(new V(x,0,row*5.55f));
                }
            }
            for(int row=0;row<tier;row++)
                for(int j=0;j<9;j++){
                    float x=-26+6*j;
                    if(j==4)continue;
                    houses.Add(new V(x,0,21+row*5));
                }
            // The northern extension has an open market square and a tree-lined lane.
            for(int i=0;i<tier;i++){
                shops.Add(new V(29+6*i,0,22));
                if(tier>=2)shops.Add(new V(29+6*i,0,27));
            }
            shops.Add(new V(5,0,-5.8f));shops.Add(new V(15,0,-5.8f));
        }

        public V GateCenter(GatePost post){
            switch(post){
                case GatePost.West:return new V(West,0,0);
                case GatePost.East:return new V(east,0,0);
                case GatePost.North:return new V(0,0,north);
                default:return new V(0,0,South);
            }
        }

        public V PatrolPoint(GatePost post,float along){
            V gate=GateCenter(post);
            V inward=-gate.normalized;
            return gate+inward*2.45f+V.Cross(V.up,inward)*along+V.up*.13f;
        }

        public bool Clear(V p){
            if(p.x<West-1){
                if(p.x< -55 || p.z< -10 || p.z>19)return false;
                if(p.z>2 && p.z<10 && Mathf.Abs(p.x+44)>2 && Mathf.Abs(p.x+44)<9)return false;
            }else if(p.x<West+1.2f){
                if(Mathf.Abs(p.z)>1.55f)return false;
            }else if(p.x>east-1){
                if(p.x>east+4 || Mathf.Abs(p.z)>1.4f)return false;
            }else if(p.z>north-1.85f){
                if(p.z>north+4 || Mathf.Abs(p.x)>1.4f)return false;
            }else if(p.z< -36)return false;
            if(Mathf.Abs(p.z-South)<1.45f && Mathf.Abs(p.x)>1.45f)return false;
            if(Mathf.Abs(p.x)<6.9f && Mathf.Abs(p.z-13.4f)<3.85f)return false;
            if(Mathf.Abs(Mathf.Abs(p.x)-11)<.48f && p.z>3.55f && p.z<18.3f)return false;
            if(Mathf.Abs(p.z-4)<.48f && Mathf.Abs(p.x)>2.6f && Mathf.Abs(p.x)<11)return false;
            if(Mathf.Abs(p.z+15)<3.9f && (Mathf.Abs(p.x+16)<.48f || Mathf.Abs(p.x+6)<.48f))return false;
            foreach(var hall in Halls)if(hall.Contains(p))return false;
            foreach(var h in houses)if(Mathf.Abs(p.x-h.x)<2.6f && Mathf.Abs(p.z-h.z)<1.95f)return false;
            foreach(var h in shops)if(Mathf.Abs(p.x-h.x)<1.86f && Mathf.Abs(p.z-h.z+.55f)<1.37f)return false;
            return true;
        }
    }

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

        // The displays sit on the raised porch, outside the central staircase.
        void ShopFront(CityHall hall,bool books)
        {
            float z=-hall.depth*.5f-.24f;
            foreach(int side in new[]{-1,1}){
                float x=side*hall.width*.326f;
                if(books){
                    Box(x,.34f,z,2.14f,1.56f,.34f,Dark);
                    for(int row=0;row<3;row++){
                        float y=.39f+row*.49f;
                        Box(x,y,z-.1f,2.18f,.06f,.48f,Wood);
                        for(int i=0;i<9;i++){
                            float spine=x+(i-4)*.21f;
                            int dye=(i/3+row)%3;
                            Box(spine,y+.06f,z-.21f,.19f,.39f,.22f,dye==0?Teal:dye==1?Red:0x354471);
                            Box(spine,y+.25f,z-.33f,.076f,.16f,.025f,Ivory);
                        }
                    }
                    Box(x,1.9f,z,2.28f,.1f,.72f,Wood);
                }else{
                    Box(x,.34f,z,1.57f,.61f,.68f,Wood);
                    Box(x,.95f,z,1.64f,.08f,.74f,Gold);
                    for(int i=0;i<3;i++)
                        Box(x,1.03f+.16f*i,z,1.26f-i*.14f,.155f,.51f,i==0?Teal:i==1?Ivory:Red);
                    Box(x,2.21f,z-.2f,1.68f,.09f,.94f,Dark);
                    for(int i=-2;i<=2;i++)
                        Box(x+i*.32f,1.9f,z-.64f,.31f,.31f,.06f,i%2==0?Red:Gold);
                }
            }
        }

        void Facility(int id,int roof)
        {
            CityHall hall=CityPlan.Halls[id];
            int start=vertices.Count;
            Hall(0,0,hall.width,hall.depth,roof);
            if(id==(int)CityFacility.Market || id==(int)CityFacility.Academy)
                ShopFront(hall,id==(int)CityFacility.Academy);
            // A pair of bright lamps flanks every usable door.
            float z=-hall.depth*.5f-.56f;
            for(int sign=-1;sign<=1;sign+=2){
                float x=sign*(hall.width*.165f+.16f);
                Box(x,.1f,z,.115f,1.63f,.115f,Dark);
                Orb(x,1.67f,z,.21f,.29f,0xf44723);
                Box(x,1.96f,z,.39f,.08f,.39f,Gold);
            }
            var rotation=Quaternion.LookRotation(hall.inward);
            for(int i=start;i<vertices.Count;i++)vertices[i]=hall.center+rotation*vertices[i];
        }

        public Mesh City(bool capital=true, int cultivation=70, int commerce=75, int training=60, int development=70)
        {
            var plan=new CityPlan(development);
            float east=plan.east,north=plan.north;
            Box(0,-1,0,208,1,208,0xb4ad69);
            Box((east-32)/2,-.16f,(north-23)/2,east+33,.18f,north+24,0xe0be8c);
            Box((east-32)/2,.021f,0,east+32,.015f,3.65f,0xccaa77);
            if(plan.tier>0){
                Box((east+23)*.5f,.021f,19,east-23,.022f,2.45f,0xcda776);
                for(float z=21;z<north-2;z+=3.7f)Tree(east-3,z,4.3f,0x658338);
            }
            Box(0,.021f,-28,3.6f,.015f,15,0xccaa77);
            foreach(var h in plan.houses)Hall(h.x,h.z,4.15f,2.86f,R(0,1)<.32f?0x965037:Slate);
            for(int i=0;i<plan.shops.Count;i++){
                var pos=plan.shops[i];
                Stall(pos.x,pos.z,i%2==0?Teal:Red);
            }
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
                for(int j=0;j<15;j++){
                    Box(s*(j*1.4f+.7f),.018f,-10,1.38f,.035f,2.7f,0xc9ae81,R(.95f,1.04f));
                    Box(s*21,.018f,j*2-20,2.5f,.035f,1.97f,0xc9ae81,R(.95f,1.04f));
                }
            }
            Hall(0,13.4f,12.6f,6.6f,capital?Teal:Slate,capital);
            Facility(2,Teal);

            // Irrigated plots leave a straight path from the western road to the granary.
            Box(-44,.03f,5,3.5f,.04f,12,0xd6b686);
            foreach(int side in new[]{-1,1})for(int i=0;i<3;i++){
                float x=-44+side*(3.14f+i*2.22f);
                Box(x,0,6,2.2f,.11f,8,0x578b8a);
                for(int j=0;j<4;j++){
                    Box(x,0,3+j*2,2,.15f,1.86f,0x91633a);
                    for(int k=0;k<4;k++)
                        Box(x-.74f+.49f*k,.15f,3+j*2,.36f,.08f+cultivation*.004f,1.65f,
                            j%2==0?0xbac549:0x80a240,R(.88f,1.09f));
                }
            }
            Facility(0,0x956538);
            Facility(3,Slate);
            Box(19,0,5.95f,14,.115f,8,0xbd8f5f);
            foreach(int side in new[]{-1,1}){
                float x=19+side*6;
                for(int j=0;j<2+Mathf.Clamp(training/25,0,4);j++){
                    float z=3+j*1.14f;
                    Box(x,0,z,.16f,3,.16f,Wood);
                    Box(x-side*.45f,2,z,.83f,.92f,.1f,Red);
                    Box(x-side*.45f,2.32f,z-.06f,.27f,.26f,.04f,Gold);
                }
                for(int j=0;j<3;j++){
                    x=19+side*3.75f;
                    Box(x,.1f,3+j*2,.33f,1.3f,.3f,Wood);
                    Box(x,1,3+j*2,1.3f,.2f,.2f,Dark);
                    Orb(x,1.55f,3+j*2,.28f,.32f,0xc3995a);
                }
            }
            Facility(4,0x894433);
            Facility(1,Teal);
            Facility(6,Slate);
            Facility(5,Teal);
            Wall(-16,-15,.35f,7); Wall(-6,-15,.35f,7);

            // The academy has a clear forecourt. Keep the west gate on the farm road.
            var books=CityPlan.Halls[(int)CityFacility.Academy];
            Box(books.center.x,.01f,10,11,.06f,10,0xdeb987);
            for(int j=0;j<10;j++)
                Box(books.center.x,.035f,2.98f+j*.67f,3.4f,.045f,.64f,Stone,j%2==0?1.07f:1);
            Facility(7,Teal);
            Tree(-25,8,3.4f,0xba552a);
            Tree(-13,8,3.4f,0xba552a);
            Box(-37,0,0,17,.06f,3.4f,0xc9ae81);
            Wall(-32,(north+2)/2,.85f,north-2);
            Wall(-32,-12.5f,.85f,21);
            Wall(east,(north+2)/2,.85f,north-2);
            Wall(east,-12.5f,.85f,21);
            Box(east,0,0,9,.06f,3.4f,0xc9ae81);
            Box(0,0,north,3.4f,.06f,9,0xc9ae81);
            Wall(-17.8f,-23,28.4f,.85f);
            Wall((east+3.6f)/2,-23,east-3.6f,.85f);
            foreach(var post in new[]{GatePost.South,GatePost.West,GatePost.East,GatePost.North}){
                int start=vertices.Count;
                for(int side=-1;side<=1;side+=2)Box(side*2.7f,0,0,1.8f,3.6f,2.6f,Stone);
                Hall(0,0,7,2.7f,Slate,false,3.6f);
                var center=plan.GateCenter(post);
                var rotation=Quaternion.LookRotation(-center);
                for(int j=start;j<vertices.Count;j++)vertices[j]=center+rotation*vertices[j];
            }
            for(int i=0;i<2+Mathf.Clamp(commerce/25,0,4);i++) {
                Box(6+i*1.18f,0,-3,1,.66f,.68f,0xb37842);
                Box(6+i*1.18f,.65f,-3,1.06f,.06f,.74f,0x80512e);
            }
            foreach(V p in new[]{P(-5,0,-6),P(5,0,-14),P(17,0,-15),P(-17,0,-6),P(16,0,-8),P(-18,0,-17)})
                Tree(p.x,p.z,4.2f,p.x<0?0xba552a:0x629544);
            for(int i=-5;i<=5+plan.tier;i++) {
                if(i==0)continue;
                Box(i*6,0,north,6,4,2.4f,0x958779);
                for(int j=0;j<5;j++) Box(i*6+j*1.2f-2.4f,4,north-.9f,.78f,.64f,.61f,Stone);
                if(i%3==0) Hall(i*6,north,4,3,Slate,false,4);
            }
            for(int i=0;i<64;i++){
                float x=R(-52,58);
                if(Mathf.Abs(x)>3)Tree(x,R(north+4,north+21),R(4,9));
            }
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
