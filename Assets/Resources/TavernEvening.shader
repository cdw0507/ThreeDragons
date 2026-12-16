Shader "ThreeDragons/TavernEvening"
{
    SubShader {
        Pass {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Out {float4 pos:SV_POSITION; float3 n:TEXCOORD0; float3 v:TEXCOORD1; float3 c:COLOR;};
            Out vert(appdata_full v){
                Out o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.n=UnityObjectToWorldNormal(v.normal);
                o.v=WorldSpaceViewDir(v.vertex);
                o.c=v.color.rgb;
                return o;
            }
            fixed4 frag(Out i):SV_Target{
                float3 n=normalize(i.n),v=normalize(i.v);
                if(dot(v,n)<0)n=-n;
                float3 key=normalize(float3(-.65,.68,-.62));
                float3 rim=normalize(float3(.45,.6,.65));
                float3 light=float3(.51,.43,.5)+float3(.72,.62,.43)*saturate(dot(n,key));
                float3 col=i.c*light;
                col+=float3(1,.58,.25)*pow(saturate(dot(n,rim)),3)*.7;
                col+=float3(1,.78,.5)*pow(saturate(dot(n,normalize(key+v))),30)*.21;
                if(i.c.r>.98 && i.c.g<.4)col+=float3(.65,.19,.025);
                if(i.c.r>.99 && i.c.g>.82)col+=float3(.35,.28,.18);
                col*=1-.20*saturate(dot(v.xy,v.xy)*3);
                #ifndef UNITY_COLORSPACE_GAMMA
                    col=GammaToLinearSpace(col);
                #endif
                return fixed4(col,1);
            }
            ENDCG
        }
    }
}