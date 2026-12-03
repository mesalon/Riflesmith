#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

struct Attributes {
	float4 positionOS : POSITION;
	float2 uv : TEXCOORD0;
	UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings {
	float4 positionCS : SV_POSITION;
	float2 uv : TEXCOORD0;
	UNITY_VERTEX_OUTPUT_STEREO
};

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);

CBUFFER_START(UnityPerMaterial)
	float4 _MainTex_ST;
	float4 _Color;
CBUFFER_END

Varyings vert (Attributes IN) {
	Varyings OUT;
	UNITY_SETUP_INSTANCE_ID(IN);
	UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(OUT);

	OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
	OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
	return OUT;
};

half4 frag (Varyings IN) : SV_Target {
	float sdf = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).a - 0.5;
	float w = max(fwidth(sdf), 1e-5);
	float outline = 0.2;
	float alpha = saturate((sdf + outline) / w + 0.5);
	float fill = saturate(sdf / w + 1);
	float3 color = lerp(float3(0,0,0), _Color.rgb, fill);
	return half4(color, alpha * _Color.a);
}
