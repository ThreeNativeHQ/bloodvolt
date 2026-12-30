Shader "Tests/Store" {
 SubShader { Pass {
 Cull Off ZTest Always ZWrite Off
 HLSLPROGRAM
 #pragma target 5.0
 #pragma vertex corner
 #pragma fragment paint
 RWStructuredBuffer<uint> words : register(u1);
 float4 corner(uint id : SV_VertexID) : SV_Position {
     return float4((id & 1) * 4.0 - 1, (id >> 1) * 4.0 - 1, .5, 1);
 }
 float4 paint() : SV_Target {
     uint old; InterlockedExchange(words[0], 37u, old);
     return float4(0,1,0,1);
 }
 ENDHLSL
 } }
}
