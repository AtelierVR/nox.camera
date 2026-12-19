Shader "Nox/Camera Screen" {
	Properties {
		_MainTex ("Texture", 2D) = "black" {}
		_Tint ("Tint", Color) = (1, 1, 1, 1)
	}

	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
		Blend SrcAlpha OneMinusSrcAlpha
		Cull Off
		ZWrite Off

		Pass {
			Name "Screen"
			Tags { "LightMode" = "UniversalForward" }

			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_instancing

			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			struct Attributes {
				float4 positionOS : POSITION;
				float2 uv : TEXCOORD0;
				UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings {
				float2 uv : TEXCOORD0;
				float4 positionCS : SV_POSITION;
				UNITY_VERTEX_INPUT_INSTANCE_ID
				UNITY_VERTEX_OUTPUT_STEREO
			};

			TEXTURE2D(_MainTex);
			SAMPLER(sampler_MainTex);
			float4 _MainTex_TexelSize;

			CBUFFER_START(UnityPerMaterial)
				half4 _Tint;
			CBUFFER_END

			Varyings vert(Attributes input) {
				Varyings output = (Varyings)0;

				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_TRANSFER_INSTANCE_ID(input, output);
				UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

				output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
				output.uv = input.uv;
				return output;
			}

			half4 frag(Varyings input) : SV_Target {
				UNITY_SETUP_INSTANCE_ID(input);
				UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

				float2 offset = input.uv * 2.0 - 1.0;
				float radius = length(offset);
				float edge = max(fwidth(radius), 1e-5);
				float mask = saturate((1.0 - radius) / edge);

				float aspect = _MainTex_TexelSize.z / max(_MainTex_TexelSize.w, 1.0);
				float2 scale = aspect > 1.0
					? float2(1.0 / aspect, 1.0)
					: float2(1.0, aspect);
				float2 uv = 0.5 + offset * 0.5 * scale;

				half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv) * _Tint;

				return half4(color.rgb, mask);
			}
			ENDHLSL
		}
	}
}
