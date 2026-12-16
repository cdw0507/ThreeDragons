Shader "ThreeDragons/LuoyangSun"
{
    SubShader {
        Pass {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Output { float4 pos:SV_POSITION; float height:TEXCOORD0; };
            Output vert(float4 v:POSITION) {
                Output o;
                float4 world=mul(unity_ObjectToWorld,v);
                float h=world.y+300;
                world.xz+=h*float2(.62,.47);
                o.pos=mul(UNITY_MATRIX_VP,world);
                o.height=saturate(h/20);
                return o;
            }
            float4 frag(Output i):SV_Target { return i.height; }
            ENDCG
        }
    }
}
