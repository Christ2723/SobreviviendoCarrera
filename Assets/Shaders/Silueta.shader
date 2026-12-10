//Silueta del jugador cuando queda detrás de una pared o un mueble
Shader "Carrera/Silueta" {
	Properties {
		[PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
		_Color ("Color", Color) = (1,1,1,0.5)
	}
	SubShader {
		Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
		Cull Off
		Lighting Off
		ZWrite Off
		ZTest Greater
		Blend SrcAlpha OneMinusSrcAlpha
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _MainTex;
			fixed4 _Color;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color; return o; }
			fixed4 frag (v2f i) : SV_Target {
				fixed4 t = tex2D(_MainTex, i.uv);
				clip(t.a - 0.5);
				return fixed4(_Color.rgb, _Color.a * i.color.a);
			}
			ENDCG
		}
	}
}
