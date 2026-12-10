//Marcas en el suelo, sombras, auras y fantasmas: mezcla alfa normal sin escribir profundidad.
//_SiempreEncima = 8 (Always) dibuja encima de todo (números de daño, globos de texto).
Shader "Carrera/Transparente" {
	Properties {
		[PerRendererData] _MainTex ("Textura", 2D) = "white" {}
		_Color ("Tinte", Color) = (1,1,1,1)
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
	}
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
		Cull Off
		Lighting Off
		ZWrite Off
		ZTest [_ZTest]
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
			v2f vert (appdata v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; o.color = v.color * _Color; return o; }
			fixed4 frag (v2f i) : SV_Target { return tex2D(_MainTex, i.uv) * i.color; }
			ENDCG
		}
	}
}
