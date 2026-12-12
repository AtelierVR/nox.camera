Shader "Nox/Camera Panorama" {
	Properties {
		_MainTex ("Cubemap", Cube) = "" {}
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

			samplerCUBE _MainTex;

			v2f vert(appdata input) {
				v2f output;
				output.vertex = UnityObjectToClipPos(input.vertex);
				output.uv = input.uv;
				return output;
			}

			fixed4 frag(v2f input) : SV_Target {
				float longitude = (input.uv.x * 2.0 - 1.0) * UNITY_PI;
				float latitude = (input.uv.y * 2.0 - 1.0) * UNITY_HALF_PI;
				float ring = cos(latitude);

				float3 direction = float3(
					ring * sin(longitude),
					sin(latitude),
					ring * cos(longitude)
				);

				return texCUBE(_MainTex, direction);
			}
			ENDCG
		}
	}

	Fallback Off
}
