//Personajes y objetos de pie: píxeles opacos o transparentes (sin semitransparencia), escriben profundidad.
//_Destello pinta el sprite de blanco al recibir un golpe.
Shader "Carrera/Sprite" {
	Properties {
		[PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
		_Color ("Tinte", Color) = (1,1,1,1)
		_Destello ("Destello", Range(0,1)) = 0
		_ColorDestello ("Color del destello", Color) = (1,1,1,1)
	}
	SubShader {
		Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
		Cull Off
		Lighting Off
		ZWrite On
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _MainTex;
			fixed4 _Color;
			float _Destello;
			fixed4 _ColorDestello;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color; return o; }
			fixed4 frag (v2f i) : SV_Target {
				fixed4 c = tex2D(_MainTex, i.uv) * i.color;
				clip(c.a - 0.5);
				c.rgb = lerp(c.rgb, _ColorDestello.rgb, _Destello);
				return fixed4(c.rgb, 1);
			}
			ENDCG
		}
	}
}
