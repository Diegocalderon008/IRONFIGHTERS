using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace TurnoDeNoche
{
	public static class GraphicsProfiles
	{
		public const int Bajo = 0;

		public const int Medio = 1;

		public const int Alto = 2;

		public const int Ultra = 3;

		public static readonly string[] Names = new string[4] { "Bajo", "Medio", "Alto", "Ultra" };

		public const int CapaLuzAmbiente = 28;

		public static readonly float[] ResolutionPercent = new float[4] { 70f, 85f, 90f, 100f };

		public const float MinPercent = 30f;

		private static float resolutionPercent = 85f;

		private static bool scalerSet;

		private static bool hooked;

		private static readonly HashSet<int> configured = new HashSet<int>();

		private static double lastRefresh = -1.0;

		private static int nextRefreshCheck;

		public static int Current { get; private set; } = 1;

		public static float RenderPercent => resolutionPercent;

		public static event Action<int> ProfileChanged;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics()
		{
			if (hooked)
			{
				RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
			}
			hooked = false;
			scalerSet = false;
			configured.Clear();
			lastRefresh = -1.0;
			nextRefreshCheck = 0;
			ProfileChanged = null;
		}

		public static void Apply(int level)
		{
			Current = Mathf.Clamp(level, 0, Names.Length - 1);
			if (QualitySettings.names.Length > Current && QualitySettings.GetQualityLevel() != Current)
			{
				QualitySettings.SetQualityLevel(Current, applyExpensiveChanges: true);
			}
			ApplyRenderScale();
			if (Application.isPlaying && !hooked)
			{
				RenderPipelineManager.beginCameraRendering += OnBeginCamera;
				hooked = true;
			}
			configured.Clear();
			Camera[] array = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
			for (int i = 0; i < array.Length; i++)
			{
				ApplyToCamera(array[i]);
			}
			ProfileChanged?.Invoke(Current);
			ApplyFrameRate();
		}

		public static void ApplyRenderScale()
		{
			float num = Mathf.Clamp((SettingsStore.Data != null) ? SettingsStore.Data.escalaRender : 1f, 0.5f, 1f);
			resolutionPercent = Mathf.Clamp(ResolutionPercent[Current] * num, 30f, 100f);
			if (!scalerSet)
			{
				DynamicResolutionHandler.SetDynamicResScaler(() => resolutionPercent, DynamicResScalePolicyType.ReturnsPercentage);
				scalerSet = true;
			}
		}

		public static void ApplyToCamera(Camera cam)
		{
			if (cam == null)
			{
				return;
			}
			configured.Add(cam.GetInstanceID());
			HDAdditionalCameraData component = cam.GetComponent<HDAdditionalCameraData>();
			if (!(component == null))
			{
				int current = Current;
				bool flag = current >= 2;
				bool flag2 = current >= 3;
				component.allowDynamicResolution = true;
				int num = component.volumeLayerMask;
				if ((num & 0x10000000) != 0)
				{
					component.volumeLayerMask = num & -268435457;
				}
				component.antialiasing = ((!flag) ? HDAdditionalCameraData.AntialiasingMode.FastApproximateAntialiasing : HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing);
				component.SMAAQuality = HDAdditionalCameraData.SMAAQualityLevel.Medium;
				if (flag)
				{
					component.TAAQuality = ((!flag2) ? HDAdditionalCameraData.TAAQualityLevel.Medium : HDAdditionalCameraData.TAAQualityLevel.High);
				}
				component.customRenderingSettings = true;
				Set(component, FrameSettingsField.SSR, flag);
				Set(component, FrameSettingsField.SSAO, flag);
				Set(component, FrameSettingsField.Volumetrics, flag);
				Set(component, FrameSettingsField.ReprojectionForVolumetrics, flag);
				Set(component, FrameSettingsField.ContactShadows, flag2);
				Set(component, FrameSettingsField.ScreenSpaceShadows, on: false);
				Set(component, FrameSettingsField.MotionBlur, on: false);
				Set(component, FrameSettingsField.SubsurfaceScattering, on: false);
				Set(component, FrameSettingsField.Transmission, on: false);
				Set(component, FrameSettingsField.Refraction, on: false);
				Set(component, FrameSettingsField.Distortion, on: false);
				Set(component, FrameSettingsField.ChromaticAberration, on: false);
				Set(component, FrameSettingsField.FilmGrain, current >= 1);
				Set(component, FrameSettingsField.DepthOfField, flag);
				Set(component, FrameSettingsField.Bloom, on: true);
				Set(component, FrameSettingsField.LowResTransparent, on: false);
				Set(component, FrameSettingsField.MotionVectors, flag);
				Set(component, FrameSettingsField.ObjectMotionVectors, flag);
				Set(component, FrameSettingsField.TransparentsWriteMotionVector, flag);
				Set(component, FrameSettingsField.LensFlareDataDriven, on: false);
				Set(component, FrameSettingsField.LensFlareScreenSpace, on: false);
				Set(component, FrameSettingsField.ShadowMaps, on: true);
				Set(component, FrameSettingsField.ReflectionProbe, on: true);
				Set(component, FrameSettingsField.SkyReflection, on: true);
				Set(component, FrameSettingsField.AtmosphericScattering, on: true);
			}
		}

		public static void ApplyFrameRate()
		{
			SettingsData data = SettingsStore.Data;
			double num = (lastRefresh = Screen.currentResolution.refreshRateRatio.value);
			int num2 = ((data.limiteFps > 0) ? data.limiteFps : 0);
			int vSyncCount = 0;
			int targetFrameRate = -1;
			if (data.vsync)
			{
				if (num <= 1.0 || num2 <= 0 || (double)num2 >= num - 1.0)
				{
					vSyncCount = 1;
				}
				else
				{
					int num3 = (int)Math.Round(num / (double)num2);
					if (num3 >= 1 && num3 <= 4 && Math.Abs(num - (double)num2 * (double)num3) <= 1.0 * (double)num3)
					{
						vSyncCount = num3;
					}
					else
					{
						targetFrameRate = num2;
					}
				}
			}
			else if (num2 > 0)
			{
				targetFrameRate = num2;
			}
			QualitySettings.vSyncCount = vSyncCount;
			Application.targetFrameRate = targetFrameRate;
		}

		private static void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
		{
			if (!Application.isPlaying || cam == null || cam.cameraType != CameraType.Game)
			{
				return;
			}
			if (!configured.Contains(cam.GetInstanceID()))
			{
				ApplyToCamera(cam);
			}
			int frameCount = Time.frameCount;
			if (frameCount >= nextRefreshCheck)
			{
				nextRefreshCheck = frameCount + 90;
				if (Math.Abs(Screen.currentResolution.refreshRateRatio.value - lastRefresh) > 0.5)
				{
					ApplyFrameRate();
				}
			}
		}

		private static void Set(HDAdditionalCameraData hd, FrameSettingsField field, bool on)
		{
			hd.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field] = true;
			hd.renderingPathCustomFrameSettings.SetEnabled(field, on);
		}
	}
}
