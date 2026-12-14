Shader "TurnoDeNoche/ParticulaAlfa" {
	Properties {
		_MainTex ("Textura", 2D) = "white" {}
		_Luz ("Luz ambiente (HDR)", Vector) = (1,1,1,1)
		_Intensidad ("Intensidad", Float) = 1
	}
	// Versión Built-in (render integrado) generada por la auditoría QA: sustituye al shader vacío de AssetRipper.
	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		Cull Off
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _MainTex;
			float4 _MainTex_ST;
			float _Intensidad;
			float4 _Luz;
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

			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
			v2f vert(appdata v)
			{
				v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.color = v.color; return o;
			}
			fixed4 frag(v2f i) : SV_Target
			{
				float4 c = tex2D(_MainTex, i.uv) * i.color;
				c.rgb *= _Luz.rgb * _Intensidad * TDN_Exp();
				c.rgb = TDN_Tone(c.rgb);
				return c;
			}
			ENDCG
		}
	}
	FallBack "Particles/Standard Unlit"
}
