Shader "HDRP/Lit" {
	Properties {
		_BaseColor ("BaseColor", Color) = (1,1,1,1)
		_BaseColorMap ("BaseColorMap", 2D) = "white" {}
		_Metallic ("_Metallic", Range(0, 1)) = 0
		_Smoothness ("Smoothness", Range(0, 1)) = 0.5
		_MaskMap ("MaskMap", 2D) = "white" {}
		_MetallicRemapMin ("MetallicRemapMin", Float) = 0
		_MetallicRemapMax ("MetallicRemapMax", Float) = 1
		_SmoothnessRemapMin ("SmoothnessRemapMin", Float) = 0
		_SmoothnessRemapMax ("SmoothnessRemapMax", Float) = 1
		_AlphaRemapMin ("AlphaRemapMin", Float) = 0
		_AlphaRemapMax ("AlphaRemapMax", Float) = 1
		_AORemapMin ("AORemapMin", Float) = 0
		_AORemapMax ("AORemapMax", Float) = 1
		_NormalMap ("NormalMap", 2D) = "bump" {}
		_NormalMapOS ("NormalMapOS", 2D) = "white" {}
		_NormalScale ("_NormalScale", Range(0, 8)) = 1
		_BentNormalMap ("_BentNormalMap", 2D) = "bump" {}
		_BentNormalMapOS ("_BentNormalMapOS", 2D) = "white" {}
		_HeightMap ("HeightMap", 2D) = "black" {}
		[HideInInspector] _HeightAmplitude ("Height Amplitude", Float) = 0.02
		[HideInInspector] _HeightCenter ("Height Center", Range(0, 1)) = 0.5
		[Enum(MinMax, 0, Amplitude, 1)] _HeightMapParametrization ("Heightmap Parametrization", Float) = 0
		_HeightOffset ("Height Offset", Float) = 0
		_HeightMin ("Heightmap Min", Float) = -1
		_HeightMax ("Heightmap Max", Float) = 1
		_HeightTessAmplitude ("Amplitude", Float) = 2
		_HeightTessCenter ("Height Center", Range(0, 1)) = 0.5
		_HeightPoMAmplitude ("Height Amplitude", Float) = 2
		_DetailMap ("DetailMap", 2D) = "linearGrey" {}
		_DetailAlbedoScale ("_DetailAlbedoScale", Range(0, 2)) = 1
		_DetailNormalScale ("_DetailNormalScale", Range(0, 2)) = 1
		_DetailSmoothnessScale ("_DetailSmoothnessScale", Range(0, 2)) = 1
		_TangentMap ("TangentMap", 2D) = "bump" {}
		_TangentMapOS ("TangentMapOS", 2D) = "white" {}
		_Anisotropy ("Anisotropy", Range(-1, 1)) = 0
		_AnisotropyMap ("AnisotropyMap", 2D) = "white" {}
		_SubsurfaceMask ("Subsurface Radius", Range(0, 1)) = 1
		_SubsurfaceMaskMap ("Subsurface Radius Map", 2D) = "white" {}
		_TransmissionMask ("Transmission Mask", Range(0, 1)) = 1
		_TransmissionMaskMap ("Transmission Mask Map", 2D) = "white" {}
		_Thickness ("Thickness", Float) = 1
		_ThicknessMap ("Thickness Map", 2D) = "white" {}
		_ThicknessRemap ("Thickness Remap", Vector) = (0,1,0,0)
		_IridescenceThickness ("Iridescence Thickness", Range(0, 1)) = 1
		_IridescenceThicknessMap ("Iridescence Thickness Map", 2D) = "white" {}
		_IridescenceThicknessRemap ("Iridescence Thickness Remap", Vector) = (0,1,0,0)
		_IridescenceMask ("Iridescence Mask", Range(0, 1)) = 1
		_IridescenceMaskMap ("Iridescence Mask Map", 2D) = "white" {}
		_CoatMask ("Coat Mask", Range(0, 1)) = 0
		_CoatMaskMap ("CoatMaskMap", 2D) = "white" {}
		[ToggleUI] _EnergyConservingSpecularColor ("_EnergyConservingSpecularColor", Float) = 1
		_SpecularColor ("SpecularColor", Vector) = (1,1,1,1)
		_SpecularColorMap ("SpecularColorMap", 2D) = "white" {}
		[Enum(Off, 0, From Ambient Occlusion, 1, From AO and Bent Normals, 2)] _SpecularOcclusionMode ("Specular Occlusion Mode", Float) = 1
		[HDR] _EmissiveColor ("EmissiveColor", Vector) = (0,0,0,1)
		[HideInInspector] _EmissiveColorLDR ("EmissiveColor LDR", Vector) = (0,0,0,1)
		_EmissiveColorMap ("EmissiveColorMap", 2D) = "white" {}
		[ToggleUI] _AlbedoAffectEmissive ("Albedo Affect Emissive", Float) = 0
		_EmissiveIntensityUnit ("Emissive Mode", Float) = 0
		[ToggleUI] _UseEmissiveIntensity ("Use Emissive Intensity", Float) = 0
		_EmissiveIntensity ("Emissive Intensity", Float) = 1
		_EmissiveExposureWeight ("Emissive Pre Exposure", Range(0, 1)) = 1
		[ToggleUI] _UseShadowThreshold ("_UseShadowThreshold", Float) = 0
		[ToggleUI] _AlphaCutoffEnable ("Alpha Cutoff Enable", Float) = 0
		_AlphaCutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
		_AlphaCutoffShadow ("_AlphaCutoffShadow", Range(0, 1)) = 0.5
		_AlphaCutoffPrepass ("_AlphaCutoffPrepass", Range(0, 1)) = 0.5
		_AlphaCutoffPostpass ("_AlphaCutoffPostpass", Range(0, 1)) = 0.5
		[ToggleUI] _TransparentDepthPrepassEnable ("_TransparentDepthPrepassEnable", Float) = 0
		[ToggleUI] _TransparentBackfaceEnable ("_TransparentBackfaceEnable", Float) = 0
		[ToggleUI] _TransparentDepthPostpassEnable ("_TransparentDepthPostpassEnable", Float) = 0
		_TransparentSortPriority ("_TransparentSortPriority", Float) = 0
		[Enum(None, 0, Planar, 1, Sphere, 2, Thin, 3)] _RefractionModel ("Refraction Model", Float) = 0
		_Ior ("Index Of Refraction", Range(1, 2.5)) = 1.5
		_TransmittanceColor ("Transmittance Color", Vector) = (1,1,1,1)
		_TransmittanceColorMap ("TransmittanceColorMap", 2D) = "white" {}
		_ATDistance ("Transmittance Absorption Distance", Float) = 1
		[ToggleUI] _TransparentWritingMotionVec ("_TransparentWritingMotionVec", Float) = 0
		[ToggleUI] _PerPixelSorting ("_PerPixelSorting", Float) = 0
		[HideInInspector] _StencilRef ("_StencilRef", Float) = 0
		[HideInInspector] _StencilWriteMask ("_StencilWriteMask", Float) = 3
		[HideInInspector] _StencilRefGBuffer ("_StencilRefGBuffer", Float) = 2
		[HideInInspector] _StencilWriteMaskGBuffer ("_StencilWriteMaskGBuffer", Float) = 3
		[HideInInspector] _StencilRefDepth ("_StencilRefDepth", Float) = 0
		[HideInInspector] _StencilWriteMaskDepth ("_StencilWriteMaskDepth", Float) = 8
		[HideInInspector] _StencilRefMV ("_StencilRefMV", Float) = 32
		[HideInInspector] _StencilWriteMaskMV ("_StencilWriteMaskMV", Float) = 32
		_SurfaceType ("__surfacetype", Float) = 0
		_BlendMode ("__blendmode", Float) = 0
		[HideInInspector] _SrcBlend ("__src", Float) = 1
		[HideInInspector] _DstBlend ("__dst", Float) = 0
		[HideInInspector] _DstBlend2 ("__dst2", Float) = 0
		[HideInInspector] _AlphaSrcBlend ("__alphaSrc", Float) = 1
		[HideInInspector] _AlphaDstBlend ("__alphaDst", Float) = 0
		[ToggleUI] [HideInInspector] _ZWrite ("__zw", Float) = 1
		[ToggleUI] [HideInInspector] _TransparentZWrite ("_TransparentZWrite", Float) = 0
		[HideInInspector] _CullMode ("__cullmode", Float) = 2
		[HideInInspector] _CullModeForward ("__cullmodeForward", Float) = 2
		[Enum(UnityEngine.Rendering.HighDefinition.TransparentCullMode)] _TransparentCullMode ("_TransparentCullMode", Float) = 2
		[Enum(UnityEngine.Rendering.HighDefinition.OpaqueCullMode)] _OpaqueCullMode ("_OpaqueCullMode", Float) = 2
		[HideInInspector] _ZTestDepthEqualForOpaque ("_ZTestDepthEqualForOpaque", Float) = 4
		[HideInInspector] _ZTestGBuffer ("_ZTestGBuffer", Float) = 4
		[Enum(UnityEngine.Rendering.CompareFunction)] _ZTestTransparent ("Transparent ZTest", Float) = 4
		[ToggleUI] _EnableFogOnTransparent ("Enable Fog", Float) = 1
		[ToggleUI] _EnableBlendModePreserveSpecularLighting ("Enable Blend Mode Preserve Specular Lighting", Float) = 1
		[ToggleUI] _DoubleSidedEnable ("Double sided enable", Float) = 0
		[Enum(Flip, 0, Mirror, 1, None, 2)] _DoubleSidedNormalMode ("Double sided normal mode", Float) = 1
		[HideInInspector] _DoubleSidedConstants ("_DoubleSidedConstants", Vector) = (1,1,-1,0)
		[Enum(Auto, 0, On, 1, Off, 2)] _DoubleSidedGIMode ("Double sided GI mode", Float) = 0
		[Enum(UV0, 0, UV1, 1, UV2, 2, UV3, 3, Planar, 4, Triplanar, 5)] _UVBase ("UV Set for base", Float) = 0
		[Enum(WorldSpace, 0, ObjectSpace, 1)] _ObjectSpaceUVMapping ("Mapping space", Float) = 0
		_TexWorldScale ("Scale to apply on world coordinate", Float) = 1
		[HideInInspector] _InvTilingScale ("Inverse tiling scale = 2 / (abs(_BaseColorMap_ST.x) + abs(_BaseColorMap_ST.y))", Float) = 1
		[HideInInspector] _UVMappingMask ("_UVMappingMask", Vector) = (1,0,0,0)
		[Enum(TangentSpace, 0, ObjectSpace, 1)] _NormalMapSpace ("NormalMap space", Float) = 0
		[Enum(Subsurface Scattering, 0, Standard, 1, Anisotropy, 2, Iridescence, 3, Specular Color, 4, Translucent, 5)] _MaterialID ("MaterialId", Float) = 1
		[ToggleUI] _TransmissionEnable ("_TransmissionEnable", Float) = 1
		_DisplacementMode ("DisplacementMode", Float) = 0
		[ToggleUI] _DisplacementLockObjectScale ("displacement lock object scale", Float) = 1
		[ToggleUI] _DisplacementLockTilingScale ("displacement lock tiling scale", Float) = 1
		[ToggleUI] _DepthOffsetEnable ("Depth Offset View space", Float) = 0
		[ToggleUI] _EnableGeometricSpecularAA ("EnableGeometricSpecularAA", Float) = 0
		_SpecularAAScreenSpaceVariance ("SpecularAAScreenSpaceVariance", Range(0, 1)) = 0.1
		_SpecularAAThreshold ("SpecularAAThreshold", Range(0, 1)) = 0.2
		_PPDMinSamples ("Min sample for POM", Range(1, 64)) = 5
		_PPDMaxSamples ("Max sample for POM", Range(1, 64)) = 15
		_PPDLodThreshold ("Start lod to fade out the POM effect", Range(0, 16)) = 5
		_PPDPrimitiveLength ("Primitive length for POM", Float) = 1
		_PPDPrimitiveWidth ("Primitive width for POM", Float) = 1
		[HideInInspector] _InvPrimScale ("Inverse primitive scale for non-planar POM", Vector) = (1,1,0,0)
		[Enum(UV0, 0, UV1, 1, UV2, 2, UV3, 3)] _UVDetail ("UV Set for detail", Float) = 0
		[HideInInspector] _UVDetailsMappingMask ("_UVDetailsMappingMask", Vector) = (1,0,0,0)
		[ToggleUI] _LinkDetailsWithBase ("LinkDetailsWithBase", Float) = 1
		[Enum(Use Emissive Color, 0, Use Emissive Mask, 1)] _EmissiveColorMode ("Emissive color mode", Float) = 1
		[Enum(UV0, 0, UV1, 1, UV2, 2, UV3, 3, Planar, 4, Triplanar, 5, Same as Base, 6)] _UVEmissive ("UV Set for emissive", Float) = 0
		[Enum(WorldSpace, 0, ObjectSpace, 1)] _ObjectSpaceUVMappingEmissive ("Mapping space", Float) = 0
		_TexWorldScaleEmissive ("Scale to apply on world coordinate", Float) = 1
		[HideInInspector] _UVMappingMaskEmissive ("_UVMappingMaskEmissive", Vector) = (1,0,0,0)
		_EmissionColor ("Color", Vector) = (1,1,1,1)
		[HideInInspector] _MainTex ("Albedo", 2D) = "white" {}
		[HideInInspector] _Color ("Color", Vector) = (1,1,1,1)
		[HideInInspector] _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
		[ToggleUI] _SupportDecals ("Support Decals", Float) = 1
		[ToggleUI] _ReceivesSSR ("Receives SSR", Float) = 1
		[ToggleUI] _ReceivesSSRTransparent ("Receives SSR Transparent", Float) = 0
		[ToggleUI] _AddPrecomputedVelocity ("AddPrecomputedVelocity", Float) = 0
		[ToggleUI] _RayTracing ("Ray Tracing (Preview)", Float) = 0
		[HideInInspector] _DiffusionProfile ("Obsolete, kept for migration purpose", Float) = 0
		[HideInInspector] _DiffusionProfileAsset ("Diffusion Profile Asset", Vector) = (0,0,0,0)
		[HideInInspector] _DiffusionProfileHash ("Diffusion Profile Hash", Float) = 0
		[HideInInspector] [NoScaleOffset] unity_Lightmaps ("unity_Lightmaps", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_LightmapsInd ("unity_LightmapsInd", 2DArray) = "" {}
		[HideInInspector] [NoScaleOffset] unity_ShadowMasks ("unity_ShadowMasks", 2DArray) = "" {}
	}
	// Versión Built-in (render integrado) generada por la auditoría QA: sustituye al shader vacío de AssetRipper.
	SubShader {
		Tags { "RenderType"="Opaque" }
		LOD 300

		Pass {
			Tags { "LightMode"="ForwardBase" }
			Blend [_SrcBlend] [_DstBlend]
			ZWrite [_ZWrite]
			Cull [_CullMode]
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.5
			#pragma multi_compile_fwdbase
			#pragma multi_compile_fog
			#include "UnityCG.cginc"
			#include "Lighting.cginc"
			#include "AutoLight.cginc"

			#define UVST _BaseColorMap_ST
			UNITY_DECLARE_TEX2D(_BaseColorMap);
			UNITY_DECLARE_TEX2D_NOSAMPLER(_MaskMap);
			UNITY_DECLARE_TEX2D_NOSAMPLER(_NormalMap);
			UNITY_DECLARE_TEX2D_NOSAMPLER(_EmissiveColorMap);
			float4 _BaseColorMap_ST, _MaskMap_TexelSize;
			float4 _BaseColor, _EmissiveColor;
			float _Metallic, _Smoothness, _MetallicRemapMin, _MetallicRemapMax, _SmoothnessRemapMin, _SmoothnessRemapMax;
			float _AORemapMin, _AORemapMax, _NormalScale, _AlphaCutoffEnable, _AlphaCutoff, _SurfaceType, _BlendMode;

			struct Surf { float3 albedo; float alpha; float metallic; float ao; float smooth; float3 normalTS; float3 emission; };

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

			float3 TDN_Light(float3 albedo, float metallic, float smooth, float3 N, float3 V, float3 L, float3 radiance)
			{
				float NdotL = saturate(dot(N, L));
				float3 H = normalize(L + V);
				float NdotH = saturate(dot(N, H));
				float rough = max(0.05, 1.0 - smooth);
				float a2 = rough * rough * rough * rough;
				float d = NdotH * NdotH * (a2 - 1.0) + 1.0;
				float D = min(a2 / (UNITY_PI * d * d + 1e-5), 200.0);
				float3 F0 = lerp(float3(0.04, 0.04, 0.04), albedo, metallic);
				float3 diff = albedo * (1.0 - metallic) / UNITY_PI;
				float3 spec = F0 * D * 0.25;
				return (diff + spec) * radiance * NdotL;
			}

			float3 TDN_Ambient(float3 albedo, float metallic, float smooth, float ao, float3 N, float3 V)
			{
				float3 F0 = lerp(float3(0.04, 0.04, 0.04), albedo, metallic);
				float NdotV = saturate(dot(N, V));
				float3 R = reflect(-V, N);
				float3 F = F0 + (1.0 - F0) * pow(1.0 - NdotV, 5.0) * smooth;
				float3 diff = albedo * (1.0 - metallic) * TDN_Amb(N);
				float3 spec = F * TDN_Amb(R) * (0.25 + 0.75 * smooth * smooth);
				return (diff + spec) * ao;
			}

			struct v2f
			{
				float4 pos : SV_POSITION;
				float2 uv : TEXCOORD0;
				float3 wpos : TEXCOORD1;
				float3 wn : TEXCOORD2;
				float4 wt : TEXCOORD3;
				float4 col : COLOR;
				UNITY_FOG_COORDS(4)
				UNITY_LIGHTING_COORDS(5, 6)
			};

			v2f vert(appdata_full v)
			{
				v2f o;
				UNITY_INITIALIZE_OUTPUT(v2f, o);
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = v.texcoord.xy * UVST.xy + UVST.zw;
				o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
				o.wn = UnityObjectToWorldNormal(v.normal);
				o.wt = float4(UnityObjectToWorldDir(v.tangent.xyz), v.tangent.w * unity_WorldTransformParams.w);
				o.col = v.color;
				UNITY_TRANSFER_FOG(o, o.pos);
				UNITY_TRANSFER_LIGHTING(o, v.texcoord1.xy);
				return o;
			}

			float3 TDN_WorldNormal(v2f i, float3 nTS)
			{
				float3 n = normalize(i.wn);
				float3 t = normalize(i.wt.xyz);
				float3 b = cross(n, t) * (i.wt.w < 0 ? -1.0 : 1.0);
				return normalize(t * nTS.x + b * nTS.y + n * nTS.z);
			}

			Surf TDN_Sample(v2f i)
			{
				Surf S;
				float2 uv = i.uv;
				float4 c = UNITY_SAMPLE_TEX2D(_BaseColorMap, uv) * _BaseColor;
				if (_AlphaCutoffEnable > 0.5) clip(c.a - _AlphaCutoff);
				S.albedo = c.rgb;
				S.alpha = c.a;
				float4 m = UNITY_SAMPLE_TEX2D_SAMPLER(_MaskMap, _BaseColorMap, uv);
				float hasMask = _MaskMap_TexelSize.z > 8 ? 1.0 : 0.0;
				S.metallic = lerp(_Metallic, lerp(_MetallicRemapMin, _MetallicRemapMax, m.r), hasMask);
				S.ao = lerp(1.0, lerp(_AORemapMin, _AORemapMax, m.g), hasMask);
				S.smooth = lerp(_Smoothness, lerp(_SmoothnessRemapMin, _SmoothnessRemapMax, m.a), hasMask);
				S.normalTS = UnpackNormalWithScale(UNITY_SAMPLE_TEX2D_SAMPLER(_NormalMap, _BaseColorMap, uv), _NormalScale);
				S.emission = _EmissiveColor.rgb * UNITY_SAMPLE_TEX2D_SAMPLER(_EmissiveColorMap, _BaseColorMap, uv).rgb;
				return S;
			}

			float4 frag(v2f i) : SV_Target
			{
				Surf S = TDN_Sample(i);
				float3 N = TDN_WorldNormal(i, S.normalTS);
				float e = TDN_Exp();
				float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
				float3 L = normalize(_WorldSpaceLightPos0.xyz - i.wpos * _WorldSpaceLightPos0.w);
				UNITY_LIGHT_ATTENUATION(atten, i, i.wpos);
				float3 c = TDN_Light(S.albedo, S.metallic, S.smooth, N, V, L, _LightColor0.rgb * atten);
				c += TDN_Ambient(S.albedo, S.metallic, S.smooth, S.ao, N, V);
				c = c * e + S.emission * e;
				c = TDN_Tone(c);
				if (_SurfaceType > 0.5 && abs(_BlendMode - 4) > 0.5) c *= S.alpha;
				float4 res = float4(c, S.alpha);
				UNITY_APPLY_FOG(i.fogCoord, res);
				return res;
			}
			ENDCG
		}

		Pass {
			Tags { "LightMode"="ForwardAdd" }
			Blend One One
			ZWrite Off
			Cull [_CullMode]
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma target 3.5
			#pragma multi_compile_fwdadd_fullshadows
			#pragma multi_compile_fog
			#include "UnityCG.cginc"
			#include "Lighting.cginc"
			#include "AutoLight.cginc"

			#define UVST _BaseColorMap_ST
			UNITY_DECLARE_TEX2D(_BaseColorMap);
			UNITY_DECLARE_TEX2D_NOSAMPLER(_MaskMap);
			UNITY_DECLARE_TEX2D_NOSAMPLER(_NormalMap);
			UNITY_DECLARE_TEX2D_NOSAMPLER(_EmissiveColorMap);
			float4 _BaseColorMap_ST, _MaskMap_TexelSize;
			float4 _BaseColor, _EmissiveColor;
			float _Metallic, _Smoothness, _MetallicRemapMin, _MetallicRemapMax, _SmoothnessRemapMin, _SmoothnessRemapMax;
			float _AORemapMin, _AORemapMax, _NormalScale, _AlphaCutoffEnable, _AlphaCutoff, _SurfaceType, _BlendMode;

			struct Surf { float3 albedo; float alpha; float metallic; float ao; float smooth; float3 normalTS; float3 emission; };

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

			float3 TDN_Light(float3 albedo, float metallic, float smooth, float3 N, float3 V, float3 L, float3 radiance)
			{
				float NdotL = saturate(dot(N, L));
				float3 H = normalize(L + V);
				float NdotH = saturate(dot(N, H));
				float rough = max(0.05, 1.0 - smooth);
				float a2 = rough * rough * rough * rough;
				float d = NdotH * NdotH * (a2 - 1.0) + 1.0;
				float D = min(a2 / (UNITY_PI * d * d + 1e-5), 200.0);
				float3 F0 = lerp(float3(0.04, 0.04, 0.04), albedo, metallic);
				float3 diff = albedo * (1.0 - metallic) / UNITY_PI;
				float3 spec = F0 * D * 0.25;
				return (diff + spec) * radiance * NdotL;
			}

			float3 TDN_Ambient(float3 albedo, float metallic, float smooth, float ao, float3 N, float3 V)
			{
				float3 F0 = lerp(float3(0.04, 0.04, 0.04), albedo, metallic);
				float NdotV = saturate(dot(N, V));
				float3 R = reflect(-V, N);
				float3 F = F0 + (1.0 - F0) * pow(1.0 - NdotV, 5.0) * smooth;
				float3 diff = albedo * (1.0 - metallic) * TDN_Amb(N);
				float3 spec = F * TDN_Amb(R) * (0.25 + 0.75 * smooth * smooth);
				return (diff + spec) * ao;
			}

			struct v2f
			{
				float4 pos : SV_POSITION;
				float2 uv : TEXCOORD0;
				float3 wpos : TEXCOORD1;
				float3 wn : TEXCOORD2;
				float4 wt : TEXCOORD3;
				float4 col : COLOR;
				UNITY_FOG_COORDS(4)
				UNITY_LIGHTING_COORDS(5, 6)
			};

			v2f vert(appdata_full v)
			{
				v2f o;
				UNITY_INITIALIZE_OUTPUT(v2f, o);
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = v.texcoord.xy * UVST.xy + UVST.zw;
				o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
				o.wn = UnityObjectToWorldNormal(v.normal);
				o.wt = float4(UnityObjectToWorldDir(v.tangent.xyz), v.tangent.w * unity_WorldTransformParams.w);
				o.col = v.color;
				UNITY_TRANSFER_FOG(o, o.pos);
				UNITY_TRANSFER_LIGHTING(o, v.texcoord1.xy);
				return o;
			}

			float3 TDN_WorldNormal(v2f i, float3 nTS)
			{
				float3 n = normalize(i.wn);
				float3 t = normalize(i.wt.xyz);
				float3 b = cross(n, t) * (i.wt.w < 0 ? -1.0 : 1.0);
				return normalize(t * nTS.x + b * nTS.y + n * nTS.z);
			}

			Surf TDN_Sample(v2f i)
			{
				Surf S;
				float2 uv = i.uv;
				float4 c = UNITY_SAMPLE_TEX2D(_BaseColorMap, uv) * _BaseColor;
				if (_AlphaCutoffEnable > 0.5) clip(c.a - _AlphaCutoff);
				S.albedo = c.rgb;
				S.alpha = c.a;
				float4 m = UNITY_SAMPLE_TEX2D_SAMPLER(_MaskMap, _BaseColorMap, uv);
				float hasMask = _MaskMap_TexelSize.z > 8 ? 1.0 : 0.0;
				S.metallic = lerp(_Metallic, lerp(_MetallicRemapMin, _MetallicRemapMax, m.r), hasMask);
				S.ao = lerp(1.0, lerp(_AORemapMin, _AORemapMax, m.g), hasMask);
				S.smooth = lerp(_Smoothness, lerp(_SmoothnessRemapMin, _SmoothnessRemapMax, m.a), hasMask);
				S.normalTS = UnpackNormalWithScale(UNITY_SAMPLE_TEX2D_SAMPLER(_NormalMap, _BaseColorMap, uv), _NormalScale);
				S.emission = _EmissiveColor.rgb * UNITY_SAMPLE_TEX2D_SAMPLER(_EmissiveColorMap, _BaseColorMap, uv).rgb;
				return S;
			}

			float4 frag(v2f i) : SV_Target
			{
				Surf S = TDN_Sample(i);
				float3 N = TDN_WorldNormal(i, S.normalTS);
				float3 V = normalize(_WorldSpaceCameraPos - i.wpos);
				float3 L = normalize(_WorldSpaceLightPos0.xyz - i.wpos * _WorldSpaceLightPos0.w);
				UNITY_LIGHT_ATTENUATION(atten, i, i.wpos);
				float3 c = TDN_Light(S.albedo, S.metallic, S.smooth, N, V, L, _LightColor0.rgb * atten) * TDN_Exp();
				c = c / (1.0 + c);
				if (_SurfaceType > 0.5) c *= S.alpha;
				float4 res = float4(c, 0);
				UNITY_APPLY_FOG_COLOR(i.fogCoord, res, float4(0, 0, 0, 0));
				return res;
			}
			ENDCG
		}

		Pass {
			Tags { "LightMode"="ShadowCaster" }
			ZWrite On
			Cull [_CullMode]
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#pragma multi_compile_shadowcaster
			#include "UnityCG.cginc"
			struct v2f { V2F_SHADOW_CASTER; };
			v2f vert(appdata_base v)
			{
				v2f o;
				TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
				return o;
			}
			float4 frag(v2f i) : SV_Target
			{
				SHADOW_CASTER_FRAGMENT(i)
			}
			ENDCG
		}
	}
	FallBack "Legacy Shaders/VertexLit"
}
