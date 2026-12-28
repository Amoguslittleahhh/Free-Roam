// Copies one side of the reflection picture upside down (a cube side is stored top row first) and lets nothing impossible through: a single invalid point would spread over
// the blurred sizes, every surface that mirrors would turn black, and as the next picture shows those surfaces, it would stay black for good.
Shader "Hidden/FreeRoam/SaneCopy"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = float2(v.texcoord.x, 1.0 - v.texcoord.y); return o; }
            // (tested by its bits: the compiler is free to drop comparisons that only an invalid number fails)
            float ok(float x) { return (asuint(x) & 0x7f800000) == 0x7f800000 ? 0.0 : clamp(x, 0.0, 200.0); }
            float4 frag(v2f i) : SV_Target { float4 c = tex2D(_MainTex, i.uv); return float4(ok(c.r), ok(c.g), ok(c.b), 1.0); }
            ENDHLSL
        }
    }
}
