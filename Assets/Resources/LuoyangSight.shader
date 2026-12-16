Shader "ThreeDragons/LuoyangSight"
{
    SubShader
    {
        Tags { "Queue"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            Color (1,0.15,0.035,0.38)
        }
    }
}
