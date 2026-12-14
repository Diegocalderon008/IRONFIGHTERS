"""Sustituye los shaders «dummy» de AssetRipper por shaders funcionales del render integrado (Built-in).
Mantiene nombre, GUID y bloque Properties: los materiales y el código siguen funcionando sin cambios.
Iluminación con unidades físicas de HDRP: exposición, luces en candelas (convertidas por BuiltinCompat.cs),
cielo en nits y tonemapping ACES."""
import re
import os

SH = '/home/claude/proj/wiwiwiw/ExportedProject/Assets/Shader/'

COMMON = r'''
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
'''

LIGHTING = r'''
			inline half4 LightingTDN(SurfaceOutputStandard s, float3 viewDir, UnityGI gi)
			{
				gi.light.color *= TDN_Exp() * 0.31831;
				return LightingStandard(s, viewDir, gi);
			}

			inline void LightingTDN_GI(SurfaceOutputStandard s, UnityGIInput data, inout UnityGI gi)
			{
				LightingStandard_GI(s, data, gi);
				float e = TDN_Exp();
				gi.indirect.diffuse = TDN_Amb(s.Normal) * e * s.Occlusion;
				float3 r = reflect(-data.worldViewDir, s.Normal);
				gi.indirect.specular = TDN_Amb(r) * e * s.Occlusion;
			}

			void TDN_Final(Input IN, SurfaceOutputStandard o, inout fixed4 color)
			{
				color.rgb = TDN_Tone(color.rgb);
				// HDRP: transparente «Alpha»/«Additive» multiplican por alfa en el shader; «Premultiply» no
				if (_SurfaceType > 0.5 && abs(_BlendMode - 4) > 0.5)
					color.rgb *= color.a;
			}
'''

HEAD = r'''	SubShader {
		Tags { "RenderType"="Opaque" "PerformanceChecks"="False" }
		LOD 300
		Blend [_SrcBlend] [_DstBlend]
		ZWrite [_ZWrite]
		Cull [_CullMode]

		CGPROGRAM
		#pragma surface surf TDN fullforwardshadows keepalpha addshadow finalcolor:TDN_Final
		#pragma target 3.5
		#include "UnityPBSLighting.cginc"
		#include "UnityStandardUtils.cginc"
'''

LIT = r'''
			UNITY_DECLARE_TEX2D(_BaseColorMap);
			UNITY_DECLARE_TEX2D_NOSAMPLER(_MaskMap);
			UNITY_DECLARE_TEX2D_NOSAMPLER(_NormalMap);
			UNITY_DECLARE_TEX2D_NOSAMPLER(_EmissiveColorMap);
			float4 _BaseColorMap_ST, _MaskMap_TexelSize, _EmissiveColorMap_ST;
			float4 _BaseColor, _EmissiveColor;
			float _Metallic, _Smoothness, _MetallicRemapMin, _MetallicRemapMax, _SmoothnessRemapMin, _SmoothnessRemapMax;
			float _AORemapMin, _AORemapMax, _NormalScale, _AlphaCutoffEnable, _AlphaCutoff, _SurfaceType, _BlendMode;

			struct Input
			{
				float2 uv_BaseColorMap;
			};
''' + COMMON + LIGHTING + r'''
			void surf(Input IN, inout SurfaceOutputStandard o)
			{
				float2 uv = IN.uv_BaseColorMap;
				float4 c = UNITY_SAMPLE_TEX2D(_BaseColorMap, uv) * _BaseColor;
				if (_AlphaCutoffEnable > 0.5) clip(c.a - _AlphaCutoff);
				o.Albedo = c.rgb;
				o.Alpha = c.a;
				if (_MaskMap_TexelSize.z > 8)
				{
					float4 m = UNITY_SAMPLE_TEX2D_SAMPLER(_MaskMap, _BaseColorMap, uv);
					o.Metallic = lerp(_MetallicRemapMin, _MetallicRemapMax, m.r);
					o.Occlusion = lerp(_AORemapMin, _AORemapMax, m.g);
					o.Smoothness = lerp(_SmoothnessRemapMin, _SmoothnessRemapMax, m.a);
				}
				else
				{
					o.Metallic = _Metallic;
					o.Occlusion = 1;
					o.Smoothness = _Smoothness;
				}
				o.Normal = UnpackScaleNormal(UNITY_SAMPLE_TEX2D_SAMPLER(_NormalMap, _BaseColorMap, uv), _NormalScale);
				float3 em = _EmissiveColor.rgb * UNITY_SAMPLE_TEX2D_SAMPLER(_EmissiveColorMap, _BaseColorMap, uv).rgb;
				o.Emission = em * TDN_Exp();
			}
		ENDCG
	}
'''

LAYERS = ''.join(r'''
			UNITY_DECLARE_TEX2D_NOSAMPLER(_BaseColorMap{i});
			UNITY_DECLARE_TEX2D_NOSAMPLER(_MaskMap{i});
			UNITY_DECLARE_TEX2D_NOSAMPLER(_NormalMap{i});
			float4 _BaseColorMap{i}_ST, _MaskMap{i}_TexelSize, _BaseColor{i};
			float _Metallic{i}, _Smoothness{i}, _MetallicRemapMin{i}, _MetallicRemapMax{i}, _SmoothnessRemapMin{i}, _SmoothnessRemapMax{i};
			float _AORemapMin{i}, _AORemapMax{i}, _NormalScale{i};
'''.replace('{i}', str(i)) for i in range(4))

LAYERED = r'''
			UNITY_DECLARE_TEX2D(_LayerMaskMap);
			UNITY_DECLARE_TEX2D_NOSAMPLER(_EmissiveColorMap);
			float4 _LayerMaskMap_ST;
			float4 _EmissiveColor;
			float _LayerCount, _VertexColorMode, _AlphaCutoffEnable, _AlphaCutoff, _SurfaceType, _BlendMode;
''' + LAYERS + r'''
			struct Input
			{
				float2 uv_LayerMaskMap;
				float4 color : COLOR;
			};

			struct Layer { float3 albedo; float alpha; float metallic; float ao; float smooth; float3 normal; };
''' + COMMON + LIGHTING + ''.join(r'''
			Layer Sample{i}(float2 uv0)
			{
				Layer l;
				float2 uv = uv0 * _BaseColorMap{i}_ST.xy + _BaseColorMap{i}_ST.zw;
				float4 c = UNITY_SAMPLE_TEX2D_SAMPLER(_BaseColorMap{i}, _LayerMaskMap, uv) * _BaseColor{i};
				l.albedo = c.rgb; l.alpha = c.a;
				if (_MaskMap{i}_TexelSize.z > 8)
				{
					float4 m = UNITY_SAMPLE_TEX2D_SAMPLER(_MaskMap{i}, _LayerMaskMap, uv);
					l.metallic = lerp(_MetallicRemapMin{i}, _MetallicRemapMax{i}, m.r);
					l.ao = lerp(_AORemapMin{i}, _AORemapMax{i}, m.g);
					l.smooth = lerp(_SmoothnessRemapMin{i}, _SmoothnessRemapMax{i}, m.a);
				}
				else
				{
					l.metallic = _Metallic{i}; l.ao = 1; l.smooth = _Smoothness{i};
				}
				l.normal = UnpackScaleNormal(UNITY_SAMPLE_TEX2D_SAMPLER(_NormalMap{i}, _LayerMaskMap, uv), _NormalScale{i});
				return l;
			}
'''.replace('{i}', str(i)) for i in range(4)) + r'''
			void Mix(inout Layer a, Layer b, float w)
			{
				a.albedo = lerp(a.albedo, b.albedo, w); a.alpha = lerp(a.alpha, b.alpha, w);
				a.metallic = lerp(a.metallic, b.metallic, w); a.ao = lerp(a.ao, b.ao, w);
				a.smooth = lerp(a.smooth, b.smooth, w); a.normal = normalize(lerp(a.normal, b.normal, w));
			}

			void surf(Input IN, inout SurfaceOutputStandard o)
			{
				float2 uv0 = IN.uv_LayerMaskMap;
				float4 mask = UNITY_SAMPLE_TEX2D(_LayerMaskMap, uv0);
				if (_VertexColorMode > 1.5) mask = saturate(mask + IN.color * 2 - 1);
				else if (_VertexColorMode > 0.5) mask *= IN.color;
				// pesos como HDRP (ComputeMaskWeights): de la capa superior a la base
				int n = (int)round(clamp(_LayerCount, 2, 4));
				float w3 = n >= 4 ? mask.b : 0;
				float w2 = n >= 3 ? mask.g : 0;
				float w1 = mask.r;
				Layer l = Sample0(uv0);
				Mix(l, Sample1(uv0), w1);
				Mix(l, Sample2(uv0), w2);
				Mix(l, Sample3(uv0), w3);
				if (_AlphaCutoffEnable > 0.5) clip(l.alpha - _AlphaCutoff);
				o.Albedo = l.albedo; o.Alpha = l.alpha; o.Metallic = l.metallic;
				o.Occlusion = l.ao; o.Smoothness = l.smooth; o.Normal = l.normal;
				float3 em = _EmissiveColor.rgb * UNITY_SAMPLE_TEX2D_SAMPLER(_EmissiveColorMap, _LayerMaskMap, uv0).rgb;
				o.Emission = em * TDN_Exp();
			}
		ENDCG
	}
'''

UNLIT = r'''	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 100
		Blend [_SrcBlend] [_DstBlend]
		ZWrite [_ZWrite]
		Cull [_CullMode]
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_fog
			#include "UnityCG.cginc"
			sampler2D _UnlitColorMap, _EmissiveColorMap;
			float4 _UnlitColorMap_ST, _UnlitColor, _EmissiveColor;
			float _AlphaCutoffEnable, _AlphaCutoff, _SurfaceType, _BlendMode;
''' + COMMON + r'''
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_FOG_COORDS(1) };
			v2f vert(appdata_base v)
			{
				v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.texcoord, _UnlitColorMap);
				UNITY_TRANSFER_FOG(o, o.pos); return o;
			}
			fixed4 frag(v2f i) : SV_Target
			{
				float4 c = tex2D(_UnlitColorMap, i.uv) * _UnlitColor;
				if (_AlphaCutoffEnable > 0.5) clip(c.a - _AlphaCutoff);
				c.rgb += _EmissiveColor.rgb * tex2D(_EmissiveColorMap, i.uv).rgb;
				c.rgb = TDN_Tone(c.rgb * TDN_Exp());
				if (_SurfaceType > 0.5 && abs(_BlendMode - 4) > 0.5) c.rgb *= c.a;
				UNITY_APPLY_FOG(i.fogCoord, c);
				return c;
			}
			ENDCG
		}
	}
'''


def particle(additive):
    blend = 'Blend One One' if additive else 'Blend SrcAlpha OneMinusSrcAlpha'
    col = ('float4 c = tex2D(_MainTex, i.uv) * _Color * i.color;\n'
           '\t\t\t\tc.rgb *= c.a * _Intensidad * TDN_Exp();\n'
           '\t\t\t\tc.rgb = TDN_Tone(c.rgb) ;\n\t\t\t\treturn float4(c.rgb, 1);') if additive else (
           'float4 c = tex2D(_MainTex, i.uv) * i.color;\n'
           '\t\t\t\tc.rgb *= _Luz.rgb * _Intensidad * TDN_Exp();\n'
           '\t\t\t\tc.rgb = TDN_Tone(c.rgb);\n\t\t\t\treturn c;')
    props = 'float4 _Color;' if additive else 'float4 _Luz;'
    return r'''	SubShader {
		Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "PreviewType"="Plane" }
		''' + blend + r'''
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
			''' + props + COMMON + r'''
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
			v2f vert(appdata v)
			{
				v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv, _MainTex); o.color = v.color; return o;
			}
			fixed4 frag(v2f i) : SV_Target
			{
				''' + col + r'''
			}
			ENDCG
		}
	}
'''


def rewrite(fname, body, fallback):
    p = SH + fname
    t = open('/home/claude/qa/shaders_dummy/' + fname, encoding='utf-8').read()
    head = t[:t.index('//DummyShaderTextExporter')]
    # colores de albedo como Color (conversión sRGB -> lineal como en HDRP); las HDR se dejan como Vector
    head = re.sub(r'^(\s*)(_BaseColor[0-3]?|_UnlitColor) \(("[^"]*"), Vector\)', r'\1\2 (\3, Color)', head, flags=re.M)
    out = head.rstrip() + '\n\t// Versión Built-in (render integrado) generada por la auditoría QA: sustituye al shader vacío de AssetRipper.\n' + body + f'\tFallBack "{fallback}"\n}}\n'
    open(p, 'w', encoding='utf-8', newline='\n').write(out)
    print(fname, len(out))


if __name__ == '__main__':
    rewrite('HDRP_Lit.shader', HEAD + LIT, 'Standard')
    rewrite('HDRP_LayeredLit.shader', HEAD + LAYERED, 'Standard')
    rewrite('HDRP_Unlit.shader', UNLIT, 'Unlit/Color')
    rewrite('TurnoDeNoche_ParticulaAditiva.shader', particle(True), 'Particles/Standard Unlit')
    rewrite('TurnoDeNoche_ParticulaAlfa.shader', particle(False), 'Particles/Standard Unlit')
