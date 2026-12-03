Shader "Custom/TextGizmo" {
	Properties {
		_MainTex ("SDF Texture", 2D) = "white" {}
		_Color ("Color", Color) = (1,1,1,1)
	}

	SubShader {
		Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay" "RenderType"="Transparent" }
		Pass {
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			ZTest Always
			Cull Off

			HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
			#include "TextShader.hlsl"
			ENDHLSL
		}
	}
}
