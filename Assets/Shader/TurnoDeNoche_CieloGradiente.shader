Shader "TurnoDeNoche/CieloGradiente" {
	// Cielo degradado para el render integrado (compatibilidad QA). Colores y exposición vienen de BuiltinCompat.cs.
	Properties { }
	SubShader {
		Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
		Cull Off ZWrite Off
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			float _TDN_Exposure;
			float4 _TDN_AmbSky, _TDN_AmbEquator, _TDN_AmbGround;
			float _TDN_Tonemap;

			float TDN_Exp()
			{
				return _TDN_Exposure > 0 ? _TDN_Exposure : 0.0368;
			}

			float3 TDN_Amb(float3 n)
			{
				float3 sky = _TDN_AmbSky.rgb, eq = _TDN_AmbEquator.rgb, gr = _TDN_AmbGround.rgb;
				if (dot(sky + eq + gr, float3(1, 1, 1)) <= 0)
				{
					sky = float3(3.0, 4.0, 5.0); eq = float3(2.6, 3.0, 3.4); gr = float3(1.2, 1.2, 1.3);
				}
				float y = n.y;
				return y > 0 ? lerp(eq, sky, y) : lerp(eq, gr, -y);
			}

			float3 TDN_Tone(float3 x)
			{
				if (_TDN_Tonemap < 0) return x;
				x *= 0.6;
				return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
			}

			struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
			v2f vert(appdata_base v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.dir = v.vertex.xyz; return o; }
			fixed4 frag(v2f i) : SV_Target
			{
				float3 n = normalize(i.dir);
				return float4(TDN_Tone(TDN_Amb(n) * TDN_Exp()), 1);
			}
			ENDCG
		}
	}
	FallBack Off
}
