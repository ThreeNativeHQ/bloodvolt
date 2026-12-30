Shader "Tests/StoreImage" {
 SubShader { Pass {
 Cull Off ZTest Always ZWrite Off
 HLSLPROGRAM
 #pragma target 5.0
 #pragma vertex corner
 #pragma fragment paint
 RWTexture2D<float4> image : register(u1);
 float4 corner(uint id : SV_VertexID) : SV_Position {
     return float4((id & 1) * 4.0 - 1, (id >> 1) * 4.0 - 1, .5, 1);
 }
 float4 paint(float4 p : SV_Position) : SV_Target {
     image[uint2(p.xy)]=float4(0,0,1,1);
     return float4(0,1,0,1);
 }
 ENDHLSL
 } }
}
