Shader "ThreeDragons/Luoyang"
{
    Properties { _Heights ("Sun", 2D) = "black" {}
        _ShadowExtent ("Shadow extent", Float) = 96 }
    SubShader {
        Tags { "DisableBatching"="True" }
        Pass {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local __ CITY_WALK
            #include "UnityCG.cginc"
            sampler2D _Heights;
            float _ShadowExtent;
            struct v2f { float4 pos:SV_POSITION; float3 p:TEXCOORD0; float3 c:COLOR; float3 n:TEXCOORD1; };
            v2f vert(appdata_full v) {
                v2f o;
                #ifdef CITY_WALK
                float stride=sin(_Time.y*5.5+unity_ObjectToWorld._m03+unity_ObjectToWorld._m23);
                float foot=saturate((.42-v.vertex.y)*2.4);
                float arm=saturate((abs(v.vertex.x)-.245)*20)*saturate((1.34-v.vertex.y)*2);
                v.vertex.z+=sign(v.vertex.x)*stride*(foot*.23-arm*.16);
                v.vertex.y+=.07*foot*max(0,sign(v.vertex.x)*stride)+.034*abs(stride);
                #endif
                o.pos=UnityObjectToClipPos(v.vertex);
                o.p=mul(unity_ObjectToWorld,v.vertex).xyz+float3(0,300,0);
                o.n=UnityObjectToWorldNormal(v.normal); o.c=v.color.rgb;
                return o;
            }
            float noise(float2 p) {
                float3 a=frac(p.xyx*.1031);
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            float lightAt(float2 uv,float h) {
                float blocker=tex2D(_Heights,uv).r*20;
                return smoothstep(blocker-.10,blocker+.10,h+.19);
            }
            float4 frag(v2f i):SV_Target {
                float3 p=i.p;
                float3 normal=normalize(i.n);
                normal*=dot(normal,UNITY_MATRIX_V[2].xyz)<0?-1:1;
                float2 uv=(p.xz+p.y*float2(.62,.47))/_ShadowExtent+.5;
                float2 e=float2(.00056,0);
                float sun=(lightAt(uv+e.xy,p.y)+lightAt(uv-e.xy,p.y)
                    +lightAt(uv+e.yx,p.y)+lightAt(uv-e.yx,p.y))*.25;
                float direct=saturate(dot(normal,normalize(float3(-.62,1,-.47))));
                float3 c=i.c*(float3(.61,.66,.77)+sun*(.145+.38*direct)*float3(1,.93,.75));
                float grain=noise(floor((p.xz+p.y)*21))-.5;
                c*=1+grain*.065*saturate(1-length(fwidth(p))*12);
                if(p.y<.03){
                    c*=.97+.055*noise(floor(p.xz*2));
                    float2 tile=p.xz*float2(.95,1.74);
                    tile.x+=floor(tile.y)*.5;
                    if(abs(p.x)<3 || abs(p.z)<2.2)
                        c*=.96+.07*noise(floor(tile))-.07*step(.96,max(frac(tile.x),frac(tile.y)));
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                return float4(c,1);
            }
            ENDCG
        }
    }
}
