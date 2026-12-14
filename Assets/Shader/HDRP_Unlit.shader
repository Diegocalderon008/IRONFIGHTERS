Shader "HDRP/Unlit" {
	Properties {
		_UnlitColor ("Color", Color) = (1,1,1,1)
		_UnlitColorMap ("ColorMap", 2D) = "white" {}
		[HideInInspector] _AlphaRemapMin ("AlphaRemapMin", Float) = 0
		[HideInInspector] _AlphaRemapMax ("AlphaRemapMax", Float) = 1
		[HDR] _EmissiveColor ("EmissiveColor", Vector) = (0,0,0,1)
		_EmissiveColorMap ("EmissiveColorMap", 2D) = "white" {}
		[HideInInspector] _EmissiveColorLDR ("EmissiveColor LDR", Vector) = (0,0,0,1)
		[ToggleUI] _AlbedoAffectEmissive ("Albedo Affect Emissive", Float) = 0
		[HideInInspector] _EmissiveIntensityUnit ("Emissive Mode", Float) = 0
		[ToggleUI] _UseEmissiveIntensity ("Use Emissive Intensity", Float) = 0
		_EmissiveIntensity ("Emissive Intensity", Float) = 1
		_EmissiveExposureWeight ("Emissive Pre Exposure", Range(0, 1)) = 1
		_DistortionVectorMap ("DistortionVectorMap", 2D) = "black" {}
		[ToggleUI] _DistortionEnable ("Enable Distortion", Float) = 0
		[ToggleUI] _DistortionOnly ("Distortion Only", Float) = 0
		[ToggleUI] _DistortionDepthTest ("Distortion Depth Test Enable", Float) = 1
		[Enum(Add, 0, Multiply, 1, Replace, 2)] _DistortionBlendMode ("Distortion Blend Mode", Float) = 0
		[HideInInspector] _DistortionSrcBlend ("Distortion Blend Src", Float) = 0
		[HideInInspector] _DistortionDstBlend ("Distortion Blend Dst", Float) = 0
		[HideInInspector] _DistortionBlurSrcBlend ("Distortion Blur Blend Src", Float) = 0
		[HideInInspector] _DistortionBlurDstBlend ("Distortion Blur Blend Dst", Float) = 0
		[HideInInspector] _DistortionBlurBlendMode ("Distortion Blur Blend Mode", Float) = 0
		_DistortionScale ("Distortion Scale", Float) = 1
		_DistortionVectorScale ("Distortion Vector Scale", Float) = 2
		_DistortionVectorBias ("Distortion Vector Bias", Float) = -1
		_DistortionBlurScale ("Distortion Blur Scale", Float) = 1
		_DistortionBlurRemapMin ("DistortionBlurRemapMin", Float) = 0
		_DistortionBlurRemapMax ("DistortionBlurRemapMax", Float) = 1
		[ToggleUI] _AlphaCutoffEnable ("Alpha Cutoff Enable", Float) = 0
		_AlphaCutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
		_TransparentSortPriority ("_TransparentSortPriority", Float) = 0
		_SurfaceType ("__surfacetype", Float) = 0
		_BlendMode ("__blendmode", Float) = 0
		[HideInInspector] _SrcBlend ("__src", Float) = 1
		[HideInInspector] _DstBlend ("__dst", Float) = 0
		[HideInInspector] _AlphaSrcBlend ("__alphaSrc", Float) = 1
		[HideInInspector] _AlphaDstBlend ("__alphaDst", Float) = 0
		[ToggleUI] [HideInInspector] _ZWrite ("__zw", Float) = 1
		[ToggleUI] [HideInInspector] _TransparentZWrite ("_TransparentZWrite", Float) = 0
		[HideInInspector] _CullMode ("__cullmode", Float) = 2
		[Enum(UnityEngine.Rendering.HighDefinition.TransparentCullMode)] _TransparentCullMode ("_TransparentCullMode", Float) = 2
		[Enum(UnityEngine.Rendering.HighDefinition.OpaqueCullMode)] _OpaqueCullMode ("_OpaqueCullMode", Float) = 2
		[HideInInspector] _ZTestModeDistortion ("_ZTestModeDistortion", Float) = 8
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTestTransparent ("Transparent ZTest", Float) = 4
		[HideInInspector] _ZTestDepthEqualForOpaque ("_ZTestDepthEqualForOpaque", Float) = 4
		[ToggleUI] _EnableFogOnTransparent ("Enable Fog", Float) = 0
		[ToggleUI] _DoubleSidedEnable ("Double sided enable", Float) = 0
		[Enum(Auto, 0, On, 1, Off, 2)] _DoubleSidedGIMode ("Double sided GI mode", Float) = 0
		[HideInInspector] _StencilRef ("_StencilRef", Float) = 0
		[HideInInspector] _StencilWriteMask ("_StencilWriteMask", Float) = 3
		[HideInInspector] _StencilRefDepth ("_StencilRefDepth", Float) = 0
		[HideInInspector] _StencilWriteMaskDepth ("_StencilWriteMaskDepth", Float) = 8
		[HideInInspector] _StencilRefMV ("_StencilRefMV", Float) = 32
		[HideInInspector] _StencilWriteMaskMV ("_StencilWriteMaskMV", Float) = 32
		[ToggleUI] _AddPrecomputedVelocity ("AddPrecomputedVelocity", Float) = 0
		[HideInInspector] _StencilRefDistortionVec ("_StencilRefDistortionVec", Float) = 2
		[HideInInspector] _StencilWriteMaskDistortionVec ("_StencilWriteMaskDistortionVec", Float) = 2
		_EmissionColor ("Color", Vector) = (1,1,1,1)
		[HideInInspector] _IncludeIndirectLighting ("_IncludeIndirectLighting", Float) = 1
		[HideInInspector] _MainTex ("Albedo", 2D) = "white" {}
		[HideInInspector] _Color ("Color", Vector) = (1,1,1,1)
		[HideInInspector] _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
	}
	// Versión Built-in (render integrado) generada por la auditoría QA: sustituye al shader vacío de AssetRipper.
	SubShader {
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
	FallBack "Unlit/Color"
}
