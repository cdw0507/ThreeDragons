Shader "ThreeDragons/CampaignGlobe"
{
    SubShader {
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Terrain, _Distant, _Borders;
            float _Visible;
            struct Varying {float4 pos:SV_POSITION; float2 geo:TEXCOORD0; float3 radial:TEXCOORD1;};
            Varying vert(appdata_base v){
                Varying o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.radial=v.vertex.xyz;
                o.geo=v.texcoord.xy;
                return o;
            }
            float4 frag(Varying i):SV_Target{
                float2 uv=(i.geo-float2(85,15))/float2(52,29);
                float2 margin=min(uv,1-uv);
                float inside=smoothstep(0,.032,min(margin.x,margin.y));
                float3 farLand=tex2D(_Distant,(i.geo-float2(50,-20))/float2(120,90)).rgb;
                float3 ground=lerp(farLand,tex2D(_Terrain,saturate(uv)).rgb,inside);
                float4 territory=tex2D(_Borders,saturate(uv));
                ground=lerp(ground,territory.rgb,territory.a*inside*_Visible);
                float3 n=normalize(i.radial);
                float3 toward=normalize(_WorldSpaceCameraPos-unity_ObjectToWorld._m03_m13_m23-i.radial);
                float facing=saturate(dot(n,toward));
                float haze=pow(1-facing,2.6);
                float3 sky=float3(.53,.73,.84);
                #ifndef UNITY_COLORSPACE_GAMMA
                sky=GammaToLinearSpace(sky);
                #endif
                // Let distant terrain recede into atmospheric haze outside the campaign.
                float2 outside=max(abs(i.geo-float2(111,29.5))-float2(17,13),0);
                float distanceFade=smoothstep(0,9,length(outside));
                ground=lerp(ground,sky,.78*distanceFade);
                ground*=.78+.22*saturate(facing*1.6);
                return float4(lerp(ground,sky,haze*.9),1);
            }
            ENDCG
        }
    }
}
