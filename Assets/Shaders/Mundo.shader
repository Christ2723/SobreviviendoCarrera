//Suelos, paredes y muebles: textura del atlas por color de vértice (sombreado de cada cara), sin iluminación
Shader "Carrera/Mundo" {
	Properties {
		_MainTex ("Atlas", 2D) = "white" {}
		_Tinte ("Tinte", Color) = (1,1,1,1)
	}
	SubShader {
		Tags { "RenderType"="Opaque" "Queue"="Geometry" }
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _MainTex;
			fixed4 _Tinte;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
			fixed4 frag (v2f i) : SV_Target {
				fixed4 c = tex2D(_MainTex, i.uv);
				clip(c.a - 0.5);
				return fixed4(c.rgb * i.color.rgb * _Tinte.rgb, 1);
			}
			ENDCG
		}
	}
}
