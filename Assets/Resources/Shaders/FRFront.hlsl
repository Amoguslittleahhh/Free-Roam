// the mesh of a wall with windows (see Front.shader and CityFront.cs)
#ifndef FR_FRONT
#define FR_FRONT
#include "Assets/Resources/Shaders/FRBuild.hlsl"
CBUFFER_START(UnityPerMaterial)
float4 _BaseColor;
CBUFFER_END
// what is in the opening: a home's sliding window, glass louvres, office, curtain wall, hotel room, balcony door, long classroom window, dark opening, front door, lobby, workshop window
#define HOME 0
#define LOUVRE 1
#define OFFICE 2
#define CURTAIN 3
#define HOTEL 4
#define BALCONY 5
#define SCHOOL 6
#define HOLE 7
#define DOOR 8
#define LOBBY 9
#define WORKSHOP 10
static const half3 TINT[6] = { half3(0.95, 1.00, 1.00), half3(0.62, 0.80, 1.00), half3(0.66, 0.95, 0.86), half3(1.00, 0.80, 0.60), half3(1.00, 1.05, 1.12), half3(0.55, 0.60, 0.66) };
float4 _FRDoor;   // a front door that somebody is opening: its lower left corner; the painted one is left out there (w: how near a door must be)
struct In { float4 p : POSITION; float4 n : NORMAL; float2 uv : TEXCOORD0; float4 cell : TEXCOORD1; float4 win : TEXCOORD2; half4 wall : COLOR; half4 frame : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct V2
{
    float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; float fog : TEXCOORD3;
    nointerpolation float4 cell : TEXCOORD4; nointerpolation float4 win : TEXCOORD5; nointerpolation half4 wall : TEXCOORD6; nointerpolation half4 frame : TEXCOORD7;
};
V2 Vert(In v)
{
    V2 o = (V2)0; UNITY_SETUP_INSTANCE_ID(v); o.ws = TransformObjectToWorld(v.p.xyz); o.positionCS = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.n.xyz); o.uv = v.uv; o.cell = v.cell; o.win = v.win; o.fog = ComputeFogFactor(o.positionCS.z);
    o.wall = half4(pow(max(v.wall.rgb, 0.0001), 2.2), v.wall.a); o.frame = half4(pow(max(v.frame.rgb, 0.0001), 2.2), v.frame.a);
    float g = fmod(v.cell.z, 16.0); if (_FRDoor.w > 0.0 && g > 7.5 && g < 8.5) { float3 T = normalize(cross(o.n, float3(0, 1, 0))), a = o.ws - T * v.uv.x - float3(0, v.uv.y, 0) - _FRDoor.xyz; if (dot(a, a) < _FRDoor.w * _FRDoor.w) o.positionCS = float4(0, 0, -1, 1); }
    return o;
}
#endif
