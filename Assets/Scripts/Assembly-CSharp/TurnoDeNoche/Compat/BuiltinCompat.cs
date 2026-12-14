using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace TurnoDeNoche
{
	/// <summary>
	/// Compatibilidad con el render integrado (Built-in). El export de AssetRipper trae los shaders de HDRP vacíos,
	/// así que el proyecto se ejecuta sin HDRP con shaders propios que imitan su iluminación física.
	/// Este componente traduce lo que HDRP hacía solo: exposición y cielo de los Volume, niebla, fondo de las
	/// cámaras y unidades de las luces (candelas/lúmenes/lux a intensidad del render integrado).
	/// No hace nada si hay un render pipeline activo (por ejemplo, si se reinstala HDRP).
	/// </summary>
	public sealed class BuiltinCompat : MonoBehaviour
	{
		private struct Tracked
		{
			public Color written;
			public Color baseColor;
		}

		private static BuiltinCompat instance;

		private static readonly int ExposureId = Shader.PropertyToID("_TDN_Exposure");
		private static readonly int SkyId = Shader.PropertyToID("_TDN_AmbSky");
		private static readonly int EquatorId = Shader.PropertyToID("_TDN_AmbEquator");
		private static readonly int GroundId = Shader.PropertyToID("_TDN_AmbGround");

		private static PropertyInfo lightUnitProp;

		private readonly Dictionary<Light, Tracked> lights = new Dictionary<Light, Tracked>();
		private readonly List<Light> dead = new List<Light>();
		private Material skyMaterial;
		private float exposure = 0.0368f;
		private Color skyMid = new Color(2.6f, 3f, 3.4f);
		private float nextScan;

		public static float Exposure => (instance != null) ? instance.exposure : 0.0368f;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Boot()
		{
			if (GraphicsSettings.currentRenderPipeline != null || instance != null)
			{
				return;
			}
			GameObject go = new GameObject("BuiltinCompat");
			DontDestroyOnLoad(go);
			instance = go.AddComponent<BuiltinCompat>();
		}

		private void Awake()
		{
			lightUnitProp = typeof(Light).GetProperty("lightUnit", BindingFlags.Instance | BindingFlags.Public);
			SceneManager.sceneLoaded += OnSceneLoaded;
			Material src = Resources.Load<Material>("Compat/Mat_CieloGradiente");
			if (src != null)
			{
				skyMaterial = new Material(src);
			}
		}

		private void OnDestroy()
		{
			SceneManager.sceneLoaded -= OnSceneLoaded;
			if (instance == this)
			{
				instance = null;
			}
		}

		private void Start()
		{
			ApplyAll();
		}

		private void OnSceneLoaded(Scene s, LoadSceneMode m)
		{
			lights.Clear();
			ApplyAll();
		}

		private void ApplyAll()
		{
			QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 8);
			QualitySettings.shadowDistance = Mathf.Max(QualitySettings.shadowDistance, 35f);
			ReadVolumes();
			ScanLights();
			ScanCameras();
			nextScan = Time.unscaledTime + 1f;
		}

		private void LateUpdate()
		{
			if (Time.unscaledTime >= nextScan)
			{
				nextScan = Time.unscaledTime + 1f;
				ReadVolumes();
				ScanLights();
				ScanCameras();
			}
			dead.Clear();
			foreach (Light l in lights.Keys)
			{
				dead.Add(l);
			}
			foreach (Light l2 in dead)
			{
				if (l2 == null)
				{
					lights.Remove(l2);
					continue;
				}
				Tracked t = lights[l2];
				if (l2.color != t.written)
				{
					// el juego cambió el color de la luz: es el nuevo color base
					t.baseColor = l2.color;
				}
				Color target = t.baseColor * Factor(l2);
				target.a = t.baseColor.a;
				if (l2.color != target)
				{
					l2.color = target;
				}
				t.written = l2.color;
				lights[l2] = t;
			}
		}

		private void ScanLights()
		{
			Light[] all = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			foreach (Light l in all)
			{
				if (l != null && !lights.ContainsKey(l))
				{
					Track(l);
				}
			}
		}

		private void Track(Light l)
		{
			Color baseColor = l.color;
			Color target = baseColor * Factor(l);
			target.a = baseColor.a;
			l.color = target;
			lights[l] = new Tracked { written = l.color, baseColor = baseColor };
		}

		private static int Unit(Light l)
		{
			if (lightUnitProp != null)
			{
				try
				{
					return System.Convert.ToInt32(lightUnitProp.GetValue(l));
				}
				catch (Exception)
				{
				}
			}
			return (l.type == LightType.Directional) ? 2 : 1;
		}

		/// <summary>
		/// Factor que convierte la intensidad física de HDRP (que el juego sigue leyendo y escribiendo en Light.intensity)
		/// en la del render integrado. Se aplica sobre el color de la luz para no alterar la intensidad que usa el juego.
		/// Los shaders aplican después exposición/π.
		/// </summary>
		private static float Factor(Light l)
		{
			int unit = Unit(l);
			if (l.type == LightType.Directional)
			{
				return 1f;
			}
			float toCd;
			switch (unit)
			{
			case 0:
				toCd = 1f / (4f * Mathf.PI);
				break;
			default:
				toCd = 1f;
				break;
			}
			// atenuación integrada ~1/(1+25(d/r)²) frente a cd/d² de HDRP: se igualan lejos de la luz
			float r = Mathf.Max(0.5f, l.range);
			return toCd * 25f / (r * r);
		}

		private void ReadVolumes()
		{
			float ev = 4.5f;
			Color top = new Color(3f, 4f, 5f), mid = new Color(2.6f, 3f, 3.4f), bot = new Color(1.2f, 1.2f, 1.3f);
			float mul = 1f;
			bool fogOn = false;
			float mfp = 400f;
			Color fogAlbedo = Color.white;
			Volume[] vols = FindObjectsByType<Volume>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
			Array.Sort(vols, (Volume a, Volume b) => a.priority.CompareTo(b.priority));
			foreach (Volume v in vols)
			{
				if (v == null || !v.enabled || !v.isGlobal || v.weight <= 0f)
				{
					continue;
				}
				VolumeProfile p = v.sharedProfile;
				if (p == null)
				{
					continue;
				}
				if (p.TryGet<UnityEngine.Rendering.HighDefinition.Exposure>(out var ex) && ex.active && ex.mode.overrideState && ex.mode.value == ExposureMode.Fixed && ex.fixedExposure.overrideState)
				{
					ev = ex.fixedExposure.value;
				}
				if (p.TryGet<GradientSky>(out var gs) && gs.active)
				{
					top = gs.top.value;
					mid = gs.middle.value;
					bot = gs.bottom.value;
					mul = gs.multiplier.value * Mathf.Pow(2f, gs.exposure.value);
				}
				if (p.TryGet<Fog>(out var f) && f.active && f.enabled.overrideState)
				{
					fogOn = f.enabled.value;
					mfp = Mathf.Max(1f, f.meanFreePath.value);
					fogAlbedo = f.albedo.value;
				}
			}
			exposure = 1f / (1.2f * Mathf.Pow(2f, ev));
			skyMid = mid * mul;
			Shader.SetGlobalFloat(ExposureId, exposure);
			Shader.SetGlobalVector(SkyId, (Vector4)(top * mul));
			Shader.SetGlobalVector(EquatorId, (Vector4)skyMid);
			Shader.SetGlobalVector(GroundId, (Vector4)(bot * mul));
			RenderSettings.fog = fogOn;
			if (fogOn)
			{
				RenderSettings.fogMode = FogMode.Exponential;
				RenderSettings.fogDensity = 1f / mfp;
				Color fc = fogAlbedo * skyMid * exposure;
				RenderSettings.fogColor = new Color(Tone(fc.r), Tone(fc.g), Tone(fc.b), 1f);
			}
			if (skyMaterial != null)
			{
				RenderSettings.skybox = skyMaterial;
			}
			RenderSettings.ambientMode = AmbientMode.Flat;
			RenderSettings.ambientLight = Color.black;
		}

		private void ScanCameras()
		{
			Camera[] cams = FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
			foreach (Camera c in cams)
			{
				HDAdditionalCameraData hd = c.GetComponent<HDAdditionalCameraData>();
				if (hd == null)
				{
					continue;
				}
				switch (hd.clearColorMode)
				{
				case HDAdditionalCameraData.ClearColorMode.Sky:
					c.clearFlags = (skyMaterial != null) ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
					if (skyMaterial == null)
					{
						Color s = skyMid * exposure;
						c.backgroundColor = new Color(Tone(s.r), Tone(s.g), Tone(s.b), 1f);
					}
					break;
				case HDAdditionalCameraData.ClearColorMode.Color:
				{
					c.clearFlags = CameraClearFlags.SolidColor;
					Color b = hd.backgroundColorHDR * exposure;
					c.backgroundColor = new Color(Tone(b.r), Tone(b.g), Tone(b.b), 1f);
					break;
				}
				}
				c.allowHDR = true;
			}
		}

		private static float Tone(float x)
		{
			x *= 0.6f;
			return Mathf.Clamp01(x * (2.51f * x + 0.03f) / (x * (2.43f * x + 0.59f) + 0.14f));
		}
	}
}
