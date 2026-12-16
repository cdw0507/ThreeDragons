Shader "ThreeDragons/TavernFestival"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Festival;
            struct V { float4 vertex:POSITION; float4 color:COLOR; float2 uv:TEXCOORD0; };
            struct F { float4 pos:SV_POSITION; float3 mode:COLOR; float2 uv:TEXCOORD0; };
            F vert(V v){
                F o;
                float phase=v.color.r;
                if(v.color.g>.5){
                    float t=frac(_Festival.x*.82+phase*7.73);
                    v.vertex.y+=t*(_Festival.z*228+54);
                    v.vertex.x+=sin(phase*43+t*4)*21;
                }
                o.pos=UnityObjectToClipPos(v.vertex);
                o.mode=v.color.rgb;
                o.uv=v.uv*2-1;
                return o;
            }
            fixed4 frag(F i):SV_Target{
                float time=_Festival.x, win=_Festival.y, jackpot=_Festival.z, spin=_Festival.w;
                float r=length(i.uv);
                float glow=pow(saturate(1-r),3);
                float3 rgb;
                if(i.mode.g>.5){
                    float t=frac(time*.82+i.mode.r*7.73);
                    float crossLight=pow(saturate(1-abs(i.uv.x*i.uv.y)*32),3)*saturate(1-r);
                    rgb=float3(1,.75,.25)*(glow+crossLight)*sin(t*3.14159)*(win*.48+jackpot*2.5);
                }else if(i.mode.b>.5){
                    rgb=float3(1,.14,.025)*glow*(.35+.16*sin(time*3)+win);
                }else{
                    float wave=.5+.5*cos(i.mode.r*25.13274-time*(2+spin*8+win*5));
                    float3 hue=lerp(float3(1,.39,.06),float3(.08,.82,.64),step(.5,frac(i.mode.r*12)));
                    hue=lerp(hue,float3(1,.68,.16),jackpot);
                    rgb=hue*(glow+smoothstep(.76,.91,1-r))*(.24+wave*.8+spin*.43+win+jackpot*1.5);
                }
                return fixed4(rgb,1);
            }
            ENDCG
        }
    }
}
