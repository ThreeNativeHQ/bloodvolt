Shader "Tests/Corners" {
 SubShader { Pass {
 Cull Off
 HLSLPROGRAM
 #pragma target 4.5
 #pragma vertex corner
 #pragma fragment paint
 float4 corner(uint id : SV_VertexID) : SV_Position {
     return float4((id & 1) - .5, (id >> 1) - .5, .5, 1);
 }
 float4 paint() : SV_Target { return float4(0,1,0,1); }
 ENDHLSL
 } }
}
