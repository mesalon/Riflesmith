Shader "Custom/VRGizmo" {
	Properties {
		_Color ("Color", Color) = (1, 1, 1, 1)
	}
	SubShader {
		Tags {
			"RenderPipeline" = "UniversalPipeline"
				"Queue" = "Overlay"
				"RenderType" = "Transparent"
		}

		ZTest Always
			ZWrite Off

			Pass {
				HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing

#include "VRGizmo.hlsl"
				ENDHLSL
			}
	}
}
