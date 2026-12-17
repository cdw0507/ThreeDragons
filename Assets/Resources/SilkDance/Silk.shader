Shader "ThreeDragons/SilkDance"
{
    Properties { _MainTex("Silk",2D)="white" {}
        _Jade("Jade silk", Range(0,1)) = 0
        _Sash("Officer sash",Color)=(0,0,0,0) }
    SubShader {
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half _Jade;
            half4 _Sash;
            half4 _RobeDye;
            float _Collar;
            struct Out { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half3 light:TEXCOORD1; half3 sheen:TEXCOORD2; half cloth:TEXCOORD3; };
            Out vert(appdata_base i){
                Out o;
                o.pos=UnityObjectToClipPos(i.vertex);
                o.uv=i.texcoord;
                o.cloth=saturate((_Collar-mul(unity_ObjectToWorld,i.vertex).y)*40);
                half3 n=normalize(UnityObjectToWorldNormal(i.normal));
                half3 key=normalize(half3(-.48,.64,-.69));
                half rim=saturate(dot(n,normalize(half3(.72,.38,.6))));
                o.light=half3(.66,.59,.58)+half3(.50,.46,.41)*saturate(dot(n,key)*.84+.16);
                o.sheen=half3(.24,.14,.08)*rim*rim;
                return o;
            }
            fixed4 frag(Out i):SV_Target {
                half3 c=tex2D(_MainTex,i.uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                c=LinearToGammaSpace(c);
                #endif
                // Retain the gold trim, hair and skin while recolouring crimson cloth.
                half dye=_Jade*i.cloth*smoothstep(.12,.35,c.r-c.g)*smoothstep(-.15,-.025,c.b-c.g);
                c=lerp(c,half3(c.g*.64,c.r*.77,c.r*.71),dye);
                half fabric=_Sash.a*smoothstep(.055,.19,c.r-c.g)*smoothstep(-.04,.02,c.b-c.g);
                c=lerp(c,_Sash.rgb*c.r+min(c.b,c.g)*.24,fabric);
                // Town atlas bottom strip, cloth swatches 3, 4, 6, 8 and 14.
                // Leave the face, armour, bamboo slips and gold edging untouched.
                if(_RobeDye.a>0 && i.uv.y<.1875){
                    half swatch=floor(i.uv.x*16);
                    if(swatch==3 || swatch==4 || swatch==6 || swatch==8 || swatch==14)
                        c=lerp(c,_RobeDye.rgb*max(c.r,max(c.g,c.b))*1.57,.78);
                }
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
