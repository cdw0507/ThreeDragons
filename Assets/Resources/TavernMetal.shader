Shader "ThreeDragons/TavernMetal"
{
    Properties
    {
        _MainTex ("Surface", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Color, _Festival;
            struct Input { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct Output { float4 pos:SV_POSITION; float3 n:TEXCOORD0; float4 color:COLOR; float2 uv:TEXCOORD1; float3 world:TEXCOORD2; };
            Output vert(Input i)
            {
                Output o;
                o.pos = UnityObjectToClipPos(i.vertex);
                o.n = UnityObjectToWorldNormal(i.normal);
                o.world = mul(unity_ObjectToWorld,i.vertex).xyz - _WorldSpaceCameraPos;
                o.color = i.color;
                o.uv = i.uv;
                return o;
            }
            fixed4 frag(Output i):SV_Target
            {
                float4 tex = tex2D(_MainTex,i.uv);
                clip(tex.a - 0.33);
                float3 n = normalize(i.n);
                float3 key = normalize(float3(-330,490,390)-i.world);
                float3 fill = normalize(float3(450,130,740)-i.world);
                float3 v = float3(0,0,-1);
                float3 pigment = tex.rgb*i.color.rgb*_Color.rgb;
                float metal = i.color.a;
                float3 light = .32 + saturate(dot(n,key))*float3(.89,.78,.63)
                    + saturate(dot(n,fill))*float3(.27,.36,.54);
                float spec = pow(saturate(dot(n,normalize(key+v))),36)
                    + .8*pow(saturate(dot(n,normalize(fill+v))),65);
                float edge = pow(1-saturate(dot(n,v)),3);
                float3 rgb = pigment*light + metal*(spec*float3(1,.92,.72) + edge*float3(.32,.39,.48));
                float sweep=sin(_Festival.x*2.5)*340;
                float3 delta=float3(sweep,-100,686)-i.world;
                float attenuation=1/(1+dot(delta,delta)*.000018);
                float glint=pow(saturate(dot(n,normalize(normalize(delta)+v))),24);
                rgb+=float3(1,.53,.11)*attenuation*(pigment+glint*metal*2)*
                    (.12*_Festival.w+.52*_Festival.y+.76*_Festival.z)*(.22+.78*metal);
                #ifndef UNITY_COLORSPACE_GAMMA
                    rgb = GammaToLinearSpace(rgb);
                #endif
                return fixed4(rgb,1);
            }
            ENDCG
        }
    }
}
