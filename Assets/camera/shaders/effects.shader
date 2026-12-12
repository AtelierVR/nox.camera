Shader "Nox/Camera Effects" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_Flip ("Flip", Vector) = (1, 1, 0, 0)
		_Invert ("Invert", Range(0, 1)) = 0
		_Grayscale ("Grayscale", Range(0, 1)) = 0
		_Sepia ("Sepia", Range(0, 1)) = 0
		_Contrast ("Contrast", Float) = 1
		_Saturation ("Saturation", Float) = 1
		_Vignette ("Vignette", Range(0, 1)) = 0
		_VignetteShape ("Vignette Shape", Range(0, 1)) = 0
		_Pixelate ("Pixelate", Float) = 1
		_Tint ("Tint", Color) = (1, 1, 1, 1)
	}

	SubShader {
		Tags { "RenderType" = "Opaque" }
		Cull Off
		ZWrite Off
		ZTest Always

		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			struct appdata {
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct v2f {
				float2 uv : TEXCOORD0;
				float4 vertex : SV_POSITION;
			};

			sampler2D _MainTex;
			float4 _MainTex_TexelSize;
			float4 _Flip;
			float _Invert;
			float _Grayscale;
			float _Sepia;
			float _Contrast;
			float _Saturation;
			float _Vignette;
			float _VignetteShape;
			float _Pixelate;
			float4 _Tint;

			v2f vert(appdata input) {
				v2f output;
				output.vertex = UnityObjectToClipPos(input.vertex);
				output.uv = input.uv;
				return output;
			}

			float Luminance(float3 color) {
				return dot(color, float3(0.299, 0.587, 0.114));
			}

			fixed4 frag(v2f input) : SV_Target {
				float2 uv = input.uv;

				if (_Flip.x < 0.0)
					uv.x = 1.0 - uv.x;

				if (_Flip.y < 0.0)
					uv.y = 1.0 - uv.y;

				if (_Pixelate > 1.0) {
					float2 size = _MainTex_TexelSize.zw;
					float2 blocks = float2(max(1.0, round(_Pixelate * size.x / size.y)), _Pixelate);
					uv = (floor(uv * blocks) + 0.5) / blocks;
				}

				fixed4 color = tex2D(_MainTex, uv);

				color.rgb = lerp(color.rgb, 1.0 - color.rgb, _Invert);

				float3 sepia = float3(
					dot(color.rgb, float3(0.393, 0.769, 0.189)),
					dot(color.rgb, float3(0.349, 0.686, 0.168)),
					dot(color.rgb, float3(0.272, 0.534, 0.131))
				);

				color.rgb = lerp(color.rgb, Luminance(color.rgb).xxx, _Grayscale);
				color.rgb = lerp(color.rgb, saturate(sepia), _Sepia);

				color.rgb = saturate((color.rgb - 0.5) * _Contrast + 0.5);
				color.rgb = lerp(Luminance(color.rgb).xxx, color.rgb, _Saturation);

				color.rgb *= _Tint.rgb;

				if (_Vignette > 0.0) {
					float2 center = (uv - 0.5) * 2.0;
					float shade = _VignetteShape > 0.5
						? smoothstep(1.0, 0.35, max(abs(center.x), abs(center.y)))
						: saturate(1.0 - dot(center, center) * 0.6);

					color.rgb *= lerp(1.0, shade, _Vignette);
				}

				return fixed4(saturate(color.rgb), color.a);
			}
			ENDCG
		}
	}
}
