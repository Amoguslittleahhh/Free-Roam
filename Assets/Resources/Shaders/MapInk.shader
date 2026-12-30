// The inks of the city map (UI/MapArt.cs): flat colours from the corners of the mesh, drawn in the order of its triangles. Lines (railway, bus routes, roads) carry a sideways direction and are made as wide as _Half metres each side.
Shader "FreeRoam/MapInk"
{
    Properties { _Half ("Half width of lines, m", Float) = 1 _Tint ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            float4x4 _MapVP; float _Half; float4 _Tint;
            struct A { float3 p : POSITION; float4 c : COLOR; float2 n : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float4 c : COLOR; };
            V vert(A i) { V o; o.p = mul(_MapVP, float4(i.p.xy + i.n * _Half, 0, 1)); float3 s = i.c.rgb; o.c = float4(s * (s * (s * 0.305306011 + 0.682171111) + 0.012522878), i.c.a) * _Tint; return o; }
            float4 frag(V i) : SV_Target { return i.c; }
            ENDHLSL
        }
    }
}
