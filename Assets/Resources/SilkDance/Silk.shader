Shader "ThreeDragons/SilkDance"
{
    Properties { _MainTex("Silk",2D)="white" {} }
    SubShader {
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 light:TEXCOORD1; half3 sheen:TEXCOORD2; };
            Out vert(appdata_base i){
                Out o;
                o.pos=UnityObjectToClipPos(i.vertex);
                o.uv=i.texcoord;
                half3 n=normalize(UnityObjectToWorldNormal(i.normal));
                half3 v=normalize(WorldSpaceViewDir(i.vertex));
                half3 key=normalize(half3(-.48,.64,-.69));
                half rim=saturate(dot(n,normalize(half3(.72,.38,.6))));
                o.light=half3(.59,.51,.52)+half3(.60,.55,.47)*saturate(dot(n,key)*.84+.16);
                o.sheen=half3(.46,.24,.11)*rim*rim+half3(.12,.09,.07)*pow(saturate(dot(n,normalize(key+v))),34);
                return o;
            }
            fixed4 frag(Out i):SV_Target {
                half3 c=tex2D(_MainTex,i.uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=LinearToGammaSpace(c);
                #endif
                c=c*i.light+i.sheen;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=GammaToLinearSpace(c);
                #endif
                return fixed4(c,1);
            }
            ENDCG
        }
    }
}
