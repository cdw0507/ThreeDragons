using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    // A pinned hoist, gold piping and a free, rippling swallowtail.
    public sealed class VictoryBanner : MaskableGraphic
    {
        float phase;
        void Update()
        {
            phase=Time.unscaledTime*6f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            const int steps=22;
            Color gold=new Color(1,.8f,.36f);
            for(int i=0;i<=steps;i++){
                float t=i/(float)steps;
                float wave=phase-7*t;
                float y=t*(5*Mathf.Sin(wave)+2*Mathf.Sin(2*wave));
                float x=t*(84+3*Mathf.Cos(wave));
                float light=.85f+.15f*Mathf.Cos(wave);
                var cloth=new Color(color.r*light,color.g*light,color.b*light,1);
                void Vertex(float u,float v,Color tint)=>vh.AddVert(new Vector3(u,y+v),tint,Vector2.zero);
                Vertex(x,24,gold);
                Vertex(x,21,cloth);
                Vertex(x-13*t*t*t,0,cloth);
                Vertex(x,-21,cloth);
                Vertex(x,-24,gold);
                if(i==0)continue;
                for(int row=0;row<4;row++){
                    int a=(i-1)*5+row;
                    vh.AddTriangle(a,a+5,a+1);
                    vh.AddTriangle(a+1,a+5,a+6);
                }
            }
        }
    }
}
