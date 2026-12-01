Shader "Cirks/IslandSky" {
 Properties { _MainTex ("Night", 2D) = "black" {} }
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct v2f { float4 pos:SV_POSITION; float3 dir:TEXCOORD0; };
 v2f vert(float4 vertex:POSITION){v2f o; o.pos=UnityObjectToClipPos(vertex);o.dir=vertex.xyz;return o;}
 fixed4 frag(v2f i):SV_Target {float3 n=normalize(i.dir);return tex2D(_MainTex,float2(frac(atan2(n.x,n.z)*0.477465+.5),saturate(.62+n.y*.55)));}
 ENDCG
 }
 }
}
