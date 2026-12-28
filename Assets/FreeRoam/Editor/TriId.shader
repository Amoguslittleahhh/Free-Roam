// writes the number of every triangle (used by CarNear to find out what of a car can be seen at all)
Shader "Hidden/FreeRoam/TriId"
{
    SubShader
    {
        Cull Off ZWrite On ZTest LEqual
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 5.0
            #include "UnityCG.cginc"
            float _First;
            float4 vert(float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
            float frag(float4 p : SV_POSITION, uint id : SV_PrimitiveID) : SV_Target { return _First + id + 1.0; }
            ENDHLSL
        }
    }
}
