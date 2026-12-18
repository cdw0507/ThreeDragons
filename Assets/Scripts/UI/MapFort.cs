using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    // Orthographic projection in the map canvas. Faces are submitted from back to front.
    public sealed class MapFort : Image
    {
        public int importance;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect=rectTransform.rect;
            float scale=Mathf.Min(rect.width,rect.height)/36;
            Vector2 P(float x,float y,float z)=>rect.center+scale*new Vector2(x+.47f*z,y+.39f*z-12);
            Color shade=new Color32(26,21,26,255),stone=new Color32(233,213,166,255);
            Color dye=color;
            Color Dim(Color c,float f)=>new Color(c.r*f,c.g*f,c.b*f,1);
            void Face(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ink){
                int n=mesh.currentVertCount;
                mesh.AddVert(a,ink,Vector2.zero);mesh.AddVert(b,ink,Vector2.zero);
                mesh.AddVert(c,ink,Vector2.zero);mesh.AddVert(d,ink,Vector2.zero);
                mesh.AddTriangle(n,n+1,n+2);mesh.AddTriangle(n,n+2,n+3);
            }
            void Block(float x,float y,float z,float w,float h,float depth,Color ink){
                float l=x-w/2,r=x+w/2,t=y+h,b=z+depth;
                Face(P(l,y,z),P(l,t,z),P(r,t,z),P(r,y,z),ink);
                Face(P(r,y,z),P(r,t,z),P(r,t,b),P(r,y,b),Dim(ink,.57f));
                Face(P(l,t,z),P(l,t,b),P(r,t,b),P(r,t,z),Color.Lerp(ink,Color.white,.24f));
            }
            void Roof(float x,float y,float z,float w,float h){
                float l=x-w/2,r=x+w/2,d=w*.28f;
                Block(x,y,z,w,1,d*2,shade);
                var peak=P(x+w*.27f,y+h,z+d);
                Face(P(l,y+1,z),P(x-w*.27f,y+h,z+d),peak,P(r,y+1,z),dye);
                Face(P(r,y+1,z),peak,P(r,y+1,z+2*d),P(r,y+1,z+2*d),Dim(dye,.62f));
                Block(x,y+h,z+d,w*.6f,.9f,.3f,stone);
            }
            bool city=importance>=4;
            Block(-1,0,-7,27,2,14,shade);
            Block(-1,2,-6,25,6,12,stone);
            Block(-1,7,-6,26,2,12,dye);
            Block(-1,9,-3,15,6,8,shade);
            for(int i=-1;i<=1;i++)Block(-1+i*5,10,-3.2f,3,4,.2f,stone);
            Roof(-1,14,-5,21,5);
            if(city){
                Block(-1,19,-1,10,3,5,stone);
                Roof(-1,22,-3,16,4);
                foreach(int side in new[]{-1,1}){
                    Block(-1+side*10,3,-7,6,7,6,Dim(stone,.88f));
                    Roof(-1+side*10,10,-8,9,3);
                }
            }
            Block(-1,1,-7,7,7,1,shade);
            Block(-1,7,-8,10,2,2,dye);
            Block(9,13,3,1,14,1,shade);
            Block(13,21,3,7,6,.4f,dye);
            Block(13,27,3,7,.8f,.4f,stone);
        }
    }
}
