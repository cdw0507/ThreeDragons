using UnityEngine;

namespace ThreeDragons.UI
{
    internal sealed partial class LuoyangGeometry
    {
        const int Oak=0x8a4331, Brass=0xebac51, Ink=0x2a1b23, Jade=0x12605b;

        void Jar(float x,float y,float z,float r)
        {
            Round(x,y,z,r*.64f,r,r*.95f,Ink);
            Round(x,y+r*.95f,z,r,r*.55f,r*.52f,Dark);
            Round(x,y+r*1.47f,z,r*.63f,r*.49f,r*.2f,Red);
            Round(x,y+r*1.51f,z,r*.65f,r*.65f,r*.055f,Gold);
            Box(x,y+r*.52f,z-r,.7f*r,.72f*r,.025f,Wine);
        }

        public Mesh InnShell(float w,int tier,int venue=1)
        {
            const float back=4.1f;
            Box(0,-.22f,0,60,.17f,35,Ink);
            for(int j=-10;j<9;j++){
                float z=j*.48f;
                Box(0,-.05f,z,2*w,.05f,.469f,0x98553b,R(.77f,1));
                for(int k=-1;k<=1;k++)Box(k*5+j%2*1.9f,0,z,.012f,.003f,.47f,Dark);
            }
            Box(0,0,back,2*w,4.4f,.22f,Dark);
            int bays=5+tier;
            float span=2*w/bays;
            for(int i=0;i<bays;i++){
                float x=-w+span*(i+.5f);
                Box(x,.98f,3.94f,span-.24f,2.45f,.08f,i%2==0?0xffcb77:0xc76531);
                for(int n=-4;n<=4;n++)
                    Box(x+n*span*.092f,1,3.85f,.045f,2.45f,.08f,Wood);
                for(int n=0;n<5;n++)
                    Box(x,1+n*.6f,3.84f,span,.055f,.08f,Wood);
                Box(x,3.53f,3.75f,span,.55f,.12f,tier>0?Jade:Wine);
                for(int n=-1;n<=1;n++)
                    Box(x+n*.42f,3.7f,3.67f,.18f,.18f,.06f,Brass);
                if(i==bays-1)continue;
                float u=x+span/2;
                Round(u,0,3.69f,.14f,.13f,4.4f,Wine);
                foreach(float h in new[]{.15f,3.5f,4.1f})Round(u,h,3.69f,.17f,.17f,.09f,Brass);
                Box(u,3.34f,3.31f,.04f,1,.04f,Dark);
                Pearl(u,3.04f,3.31f,.32f,.43f,0xff4523);
                for(int n=-2;n<=2;n++){
                    float r=.33f*Mathf.Sqrt(1-n*n*.16f);
                    Round(u,3.04f+n*.17f,3.31f,r,r,.022f,Gold);
                }
                Round(u,2.35f,3.31f,.06f,.025f,.36f,Red);
            }
            foreach(float h in new[]{.17f,.89f,3.48f,4.12f})
                Box(0,h,3.78f,2*w,.09f,.24f,Brass);
            foreach(int side in new[]{-1,1}){
                float x=side*w;
                Box(x,0,-.42f,.26f,1.04f,9.25f,Dark);
                Box(x,1,-.42f,.34f,.08f,9.25f,Gold);
                for(int i=0;i<4;i++){
                    float z=3.86f-2.86f*i;
                    Round(x,0,z,.19f,.16f,3.9f,Wine);
                    Round(x,0,z,.25f,.22f,.4f,Slate);
                    Round(x,.39f,z,.23f,.22f,.06f,Gold);
                    Round(x,3.45f,z,.23f,.22f,.09f,Gold);
                }
            }
            // Central runner and a lacquered wine counter.
            Box(0,.002f,-.4f,2*w-.45f,.01f,1.14f,Wine);
            foreach(float z in new[]{-.88f,.08f})Box(0,.013f,z,2*w-.5f,.008f,.035f,Gold);
            if(venue==2)return Finish();
            if(venue!=1){
                Furnish(venue);
                return Finish();
            }
            float bar=w-2.42f;
            Box(bar,0,-3.25f,4.12f,.94f,1.1f,Jade);
            for(int i=-2;i<=2;i++){
                Box(bar+i*.78f,.09f,-3.82f,.7f,.72f,.055f,Dark);
                Box(bar+i*.78f,.16f,-3.86f,.58f,.59f,.04f,Oak);
                Box(bar+i*.78f,.36f,-3.9f,.18f,.18f,.03f,Brass);
            }
            Box(bar,.91f,-3.25f,4.28f,.06f,1.23f,Brass);
            Box(bar,.97f,-3.25f,4.35f,.09f,1.28f,Oak);
            for(int i=0;i<4;i++)Jar(bar+.6f+i*.36f,1.06f,-3.3f,.172f);
            Box(bar-.96f,1.06f,-3.34f,.9f,.05f,.62f,Ivory);
            for(int i=0;i<6;i++)Box(bar-.96f,1.11f,-3.55f+.08f*i,.68f,.009f,.018f,Dark);
            for(int i=0;i<4+tier;i++)Jar(-w+.6f+i*.68f,0,3.31f,.32f);
            return Finish();
        }

        void Furnish(int venue)
        {
            bool home=venue==3,books=venue==2;
            foreach(int side in new[]{-1,1}){
                float x=side*5.35f;
                Box(x,0,2.84f,3.6f,2.9f,.86f,Dark);
                for(int row=0;row<3;row++){
                    float y=.15f+row*.91f;
                    Box(x,y,2.28f,3.69f,.09f,.75f,Oak);
                    for(int i=-2;i<=2;i++){
                        float u=x+.63f*i;
                        if(books || home && side<0){
                            for(int k=0;k<3;k++){
                                Box(u,y+.09f+k*.18f,2.26f,.56f,.16f,.63f,
                                    (i+row+k)%2==0?Jade:Wine);
                                Box(u,y+.12f+k*.18f,1.94f,.49f,.083f,.02f,Ivory);
                            }
                        }else Jar(u,y+.09f,2.26f,.27f);
                    }
                }
                for(int j=0;j<2;j++){
                    float z=-1.95f-j*1.82f;
                    Box(x,0,z,3.3f,.61f,1.2f,Dark);
                    Box(x,.61f,z,3.4f,.1f,1.29f,Oak);
                    if(books || home){
                        Box(x,.71f,z,1.45f,.035f,.78f,Ivory);
                        for(int k=-1;k<=1;k++)
                            Box(x+k*.37f,.75f,z,.075f,.01f,.54f,Ink);
                        Round(x+1.08f,.71f,z,.19f,.22f,.41f,Jade);
                    }else for(int k=-3;k<=3;k++){
                        Pearl(x+k*.43f,.89f,z,.24f,.24f,j==1?0xe29524:0x829539);
                    }
                }
            }
            Box(0,0,1,4.65f,.94f,1.22f,Dark);
            Box(0,.94f,1,4.92f,.13f,1.37f,Oak);
            Box(0,.09f,.36f,4.3f,.75f,.1f,home?Wine:Jade);
            for(int i=-1;i<=1;i++)Box(i*1.4f,.33f,.29f,.28f,.28f,.06f,Brass);
            if(home){
                Box(0,.04f,-2.86f,5,.08f,2.85f,Brass);
                Box(0,.12f,-2.86f,4.84f,.06f,2.69f,Wine);
                for(int i=-1;i<=1;i++)Box(i*1.45f,.18f,-2.86f,1.14f,.23f,1.12f,Oak);
            }
        }

        public Mesh InnTable()
        {
            Box(0,.007f,0,1.98f,.01f,1.56f,Dark);
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})
                Box(.72f*i,0,.45f*j,.14f,.68f,.14f,Dark);
            Box(0,.52f,0,1.7f,.15f,1.08f,Wine);
            Box(0,.67f,0,1.88f,.045f,1.27f,Brass);
            Box(0,.715f,0,1.91f,.092f,1.29f,Oak);
            Box(0,.81f,0,1.66f,.01f,1.08f,0x63271f);
            Box(0,0,1,.68f,.38f,.56f,Dark);
            Box(0,.38f,1,.74f,.09f,.61f,Red);
            return Finish();
        }

        public Mesh InnFood()
        {
            Jar(-.63f,0,.25f,.18f);
            for(int i=0;i<3;i++){
                float x=(i-1)*.46f,z=i==1?.19f:-.18f;
                Round(x,0,z,.14f,.23f,.07f,0xfceac4);
                Round(x,.07f,z,.23f,0,.01f,Teal);
                for(int n=0;n<6;n++)
                    Orb(x+Mathf.Sin(n)*.103f,.105f,z+Mathf.Cos(n)*.103f,.074f,.065f,
                        i==0?0xe9963b:i==1?Ivory:0x83ac41);
            }
            for(int i=0;i<2;i++)Box(.02f,0,-.41f+i*.05f,.7f,.023f,.022f,Gold);
            return Finish();
        }

        public Mesh InnRoulette()
        {
            Round(0,0,0,.74f,.51f,.88f,Oak);
            Round(0,.84f,0,.86f,1.08f,.31f,Jade);
            Round(0,1.15f,0,1.09f,1.09f,.1f,Brass);
            Round(0,1.25f,0,1,1,.06f,Ink);
            for(int i=0;i<12;i++){
                float a=i*Mathf.PI/6;
                Round(.75f*Mathf.Cos(a),1.31f,.75f*Mathf.Sin(a),.185f,.17f,.055f,i%2==0?Red:Teal);
            }
            Round(0,1.31f,0,.53f,.13f,.34f,Brass);
            Pearl(0,1.74f,0,.16f,.16f,Gold);
            Pearl(.32f,1.46f,-.66f,.11f,.11f,Ivory);
            return Finish();
        }

        public Mesh InnSlot()
        {
            Box(0,0,0,1.83f,1.2f,1.1f,Dark);
            Box(0,.22f,-.56f,1.54f,.72f,.09f,Wine);
            Box(0,1.18f,.12f,1.8f,1.51f,.83f,Jade);
            Box(0,1.12f,-.16f,1.97f,.09f,1.23f,Brass);
            Box(0,1.21f,-.53f,1.86f,.12f,.47f,Oak);
            Box(0,1.43f,-.32f,1.64f,.86f,.08f,Brass);
            for(int i=-1;i<=1;i++){
                Box(i*.5f,1.5f,-.39f,.454f,.71f,.1f,Ivory);
                Pearl(i*.5f,1.87f,-.45f,.143f,.158f,i==0?Wine:Teal,.26f);
                Round(i*.46f,1.33f,-.56f,.096f,.096f,.08f,Red);
            }
            Box(0,2.61f,.1f,2,.15f,1.04f,Wine);
            for(int i=-3;i<=3;i++)Orb(i*.24f,2.47f,-.35f,.073f,.073f,0xffdf5c);
            Box(.98f,1.1f,-.04f,.061f,.86f,.061f,Gold);
            Pearl(.98f,1.97f,-.04f,.13f,.13f,Red);
            return Finish();
        }

        public Mesh InnOfficer(int robe,int rank)
        {
            Round(0,-.15f,0,.318f,.22f,.33f,robe,.79f);
            Round(0,.14f,0,.22f,.31f,.56f,robe,.72f);
            Round(0,.13f,0,.255f,.252f,.085f,Dark,.75f);
            Box(0,.15f,-.2f,.12f,.068f,.03f,Brass);
            for(int i=-1;i<=1;i+=2){
                Face(P(.2f*i,.69f,-.16f),P(.135f*i,.71f,-.21f),
                    P(-.079f*i,.32f,-.2f),P(-.01f*i,.29f,-.186f),Ivory);
                Pearl(.13f*i,1,-.245f,.036f,.018f,Ink,.45f);
            }
            Pearl(0,.97f,0,.266f,.32f,Skin);
            Pearl(0,1.14f,.025f,.29f,.235f,Hair);
            Round(0,1.21f,0,.29f,.25f,.12f,rank%2==0?Dark:robe);
            Round(0,1.31f,0,.263f,.26f,.037f,Brass);
            Pearl(0,1.43f,0,.14f,.145f,Ink);
            if(rank%3!=0)Pearl(0,.721f,-.16f,.15f,.145f,Hair);
            return Finish();
        }

        public Mesh InnLimb(int robe,bool foot)
        {
            Round(0,0,0,.125f,.104f,.89f,robe);
            Round(0,.83f,0,.114f,.108f,.065f,foot?Ink:Gold);
            Pearl(0,.96f,0,.089f,.16f,foot?Ink:Skin);
            return Finish();
        }

        public Mesh Writing()
        {
            Box(-.44f,0,0,.74f,.025f,.8f,Ivory);
            for(int i=0;i<5;i++)for(int j=0;j<6;j++)
                if(i+j!=8)Box(-.7f+i*.12f,.026f,-.31f+j*.115f,.048f,.012f,.071f,Ink);
            Round(.59f,0,.2f,.19f,.15f,.08f,Ink);
            Box(.41f,0,-.23f,.76f,.05f,.042f,Brass);
            Box(.8f,0,-.23f,.09f,.045f,.055f,Ink);
            return Finish();
        }

        public Mesh Bookcase()
        {
            Box(0,0,.26f,5,3.82f,.12f,Dark);
            for(int n=0;n<=4;n++){
                Box(0,n*.91f,-.12f,5.12f,.12f,.88f,Oak);
                Box(0,n*.91f,-.57f,5.14f,.025f,.025f,Brass);
            }
            foreach(int sign in new[]{-1,1})Box(2.43f*sign,0,-.12f,.14f,3.78f,.84f,Dark);
            return Finish();
        }

        public Mesh Volume(int group,bool open=false)
        {
            if(open){
                foreach(int side in new[]{-1,1}){
                    Box(side*.19f,0,0,.38f,.035f,.52f,Jade);
                    Box(side*.19f,.035f,0,.35f,.06f,.49f,Ivory);
                    for(int i=0;i<4;i++)Box(side*(.07f+i*.073f),.096f,0,.023f,.008f,.37f,Ink);
                }
            }else{
                int color=new[]{Jade,Wine,0x385884,0xb47d28,0x57426a,0x487740,0x975030,0x294450}[group%8];
                Box(0,0,0,.4f,.74f,.62f,color);
                Box(0,.71f,0,.34f,.025f,.54f,Ivory);
                Box(0,.091f,-.316f,.215f,.6f,.02f,Ivory);
                Box(0,.07f,-.315f,.4f,.038f,.02f,Gold);
            }
            return Finish();
        }
    }
}
