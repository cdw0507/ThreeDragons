Shader "ThreeDragons/LuoyangGround"
{
    SubShader {
        Tags { "Queue"="Transparent" "DisableBatching"="True" }
        Pass {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Output { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            Output vert(float4 v:POSITION) {
                Output o; o.pos=UnityObjectToClipPos(v); o.uv=v.xz; return o;
            }
            float4 frag(Output i):SV_Target {
                float2 p=i.uv;
                float2 q=float2(dot(p,float2(.8,.6)),dot(p,float2(-.6,.8)));
                q*=float2(1,2.86);
                return float4(.1,.08,.13,.45*saturate((1-dot(q,q))*2));
            }
            ENDCG
        }
    }
}
