using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    // Geocentric coordinates, with north along +Y. The camera looks northward
    // from a point south of the selected centre, over the curved horizon.
    public sealed class CampaignProjection : MonoBehaviour
    {
        const float Radius=100;
        const int Layer=27;
        readonly Vector3 origin=new Vector3(0,-1200,0);
        Camera eye;
        Mesh sphere;
        Material surface;
        Texture territory;
        bool territoryVisible;
        RenderTexture output;
        GameObject planet;
        Vector2 size;
        public Vector2 Focus { get; private set; }
        public float Zoom { get; private set; }

        public static Vector3 Surface(float lon,float lat)
        {
            float a=(lon-112)*Mathf.Deg2Rad, b=lat*Mathf.Deg2Rad;
            return Radius*new Vector3(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Sin(b),-Mathf.Cos(a)*Mathf.Cos(b));
        }

        public void Build(Vector2 mapSize,Vector2 center,Texture terrain)
        {
            size=mapSize;
            planet=new GameObject("Campaign globe",typeof(MeshFilter),typeof(MeshRenderer));
            planet.layer=Layer;
            planet.transform.position=origin;
            const int cols=240,rows=180;
            var verts=new Vector3[(cols+1)*(rows+1)];
            var uv=new Vector2[verts.Length];
            var indices=new int[cols*rows*6];
            int t=0;
            for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
                int n=j*(cols+1)+i;
                var geo=new Vector2(50+i*.5f,-20+j*.5f);
                uv[n]=geo;
                verts[n]=Surface(geo.x,geo.y);
                if(i==0 || j==0)continue;
                indices[t++]=n-cols-2;indices[t++]=n-1;indices[t++]=n;
                indices[t++]=n-cols-2;indices[t++]=n;indices[t++]=n-cols-1;
            }
            sphere=new Mesh{name="Campaign sphere",vertices=verts,uv=uv,triangles=indices};
            sphere.RecalculateBounds();
            planet.GetComponent<MeshFilter>().sharedMesh=sphere;
            surface=new Material(Resources.Load<Shader>("CampaignGlobe"));
            surface.SetTexture("_Terrain",terrain);
            surface.SetTexture("_Distant",Resources.Load<Texture2D>("HorizonRelief"));
            planet.GetComponent<MeshRenderer>().sharedMaterial=surface;
            eye=new GameObject("Globe perspective",typeof(Camera)).GetComponent<Camera>();
            eye.enabled=false;
            eye.cullingMask=1<<Layer;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color(.035f,.083f,.135f);
            eye.nearClipPlane=1;eye.farClipPlane=240;
            eye.allowHDR=false;
            eye.fieldOfView=57;
            eye.aspect=size.x/size.y;
            output=new RenderTexture(2048,Mathf.RoundToInt(2048/eye.aspect),24);
            eye.targetTexture=output;
            GetComponent<RawImage>().texture=output;
            Look(center);
        }

        public void Look(Vector2 center,float zoom=1)
        {
            Focus=center;
            Zoom=zoom;
            float overview=Mathf.Clamp01((1-zoom)/.32f);
            eye.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(Mathf.Tan(28.5f*Mathf.Deg2Rad)/Mathf.Max(1,zoom));
            Vector3 target=origin+Surface(center.x,center.y);
            float tilt=Mathf.Lerp(6.8f,0,overview);
            Vector3 location=origin+Surface(center.x,center.y-tilt)*Mathf.Lerp(1.16f,1.43f,overview);
            eye.transform.SetPositionAndRotation(location,Quaternion.LookRotation(target-location,Vector3.up));
            eye.Render();
        }

        RenderTexture mapLocator,cityLocator;
        public RenderTexture Locator(Texture district,bool main)
        {
            // Reuse the campaign mesh while its main viewport is hidden.
            var locator=main?mapLocator:cityLocator;
            if(!locator){
                locator=new RenderTexture(512,512,24){useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear};
                if(main)mapLocator=locator;else cityLocator=locator;
            }
            var position=eye.transform.position;
            var rotation=eye.transform.rotation;
            float aspect=eye.aspect,fov=eye.fieldOfView;
            try {
                eye.targetTexture=locator;
                eye.aspect=1;
                eye.fieldOfView=70;
                var at=origin+Surface(111,25f)*1.435f;
                eye.transform.SetPositionAndRotation(at,Quaternion.LookRotation(origin+Surface(111,31.5f)-at,Vector3.up));
                surface.SetTexture("_Borders",district);
                surface.SetFloat("_Visible",1);
                eye.Render();
                return locator;
            }
            finally {
                eye.targetTexture=output;
                eye.aspect=aspect;
                eye.fieldOfView=fov;
                eye.transform.SetPositionAndRotation(position,rotation);
                // Restore the campaign state even when shader uniforms cannot be read back.
                ApplyTerritory();
            }
        }

        public void Territory(Texture texture,bool visible)
        {
            territory=texture;
            territoryVisible=visible;
            ApplyTerritory();
            eye.Render();
        }

        void ApplyTerritory()
        {
            surface.SetTexture("_Borders",territory);
            surface.SetFloat("_Visible",territoryVisible?1:0);
        }

        public Vector2 Position(float lon,float lat)
        {
            var p=Surface(lon,lat);
            if(Vector3.Dot(eye.transform.position-origin-p,p)<=0)return size*5;
            var v=eye.WorldToViewportPoint(origin+p);
            return new Vector2((v.x-.5f)*size.x,(v.y-.5f)*size.y);
        }

        void OnEnable(){if(eye)eye.Render();}
        void OnDestroy()
        {
            if(eye){eye.targetTexture=null;Destroy(eye.gameObject);}
            if(planet)Destroy(planet);
            if(output)Destroy(output);
            if(mapLocator)Destroy(mapLocator);
            if(cityLocator)Destroy(cityLocator);
            if(surface)Destroy(surface);
            if(sphere)Destroy(sphere);
        }
    }
}
