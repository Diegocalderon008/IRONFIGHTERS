using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace TurnoDeNoche
{
	public sealed class Fx : MonoBehaviour
	{
		private struct Emitter
		{
			public bool active;

			public int kind;

			public Transform anchor;

			public bool hasAnchor;

			public Fighter owner;

			public Vector3 pos;

			public Vector3 fwd;

			public float time;

			public float dur;

			public float acc;

			public float k;
		}

		private static Fx instance;

		private ParticleSystem sparks;

		private ParticleSystem flash;

		private ParticleSystem dust;

		private ParticleSystem steam;

		private ParticleSystem chips;

		private ParticleSystem smoke;

		private ParticleSystem weld;

		private ParticleSystem star;

		private ParticleSystem ring;

		private ParticleSystem streak;

		private ParticleSystem[] all;

		private Light[] flashLights;

		private float[] flashTimers;

		private float[] flashPeaks;

		private int nextLight;

		private bool built;

		private const int MaxFlashLights = 4;

		private const float LightFade = 0.12f;

		private const int KindVapor = 1;

		private const int KindHumo = 2;

		private const int KindDerrape = 3;

		private readonly Emitter[] emitters = new Emitter[16];

		public static Fx I
		{
			get
			{
				if (instance == null)
				{
					instance = new GameObject("Efectos").AddComponent<Fx>();
					instance.Build();
				}
				return instance;
			}
		}

		private static float Q
		{
			get
			{
				int current = GraphicsProfiles.Current;
				if (current > 0)
				{
					if (current != 1)
					{
						return 1f;
					}
					return 0.85f;
				}
				return 0.6f;
			}
		}

		private static int LightBudget
		{
			get
			{
				int current = GraphicsProfiles.Current;
				if (current > 0)
				{
					if (current != 1)
					{
						return 4;
					}
					return 2;
				}
				return 0;
			}
		}

		public void ClearAll()
		{
			if (all != null)
			{
				for (int i = 0; i < all.Length; i++)
				{
					if (all[i] != null)
					{
						all[i].Clear(withChildren: true);
					}
				}
			}
			if (flashLights != null)
			{
				for (int j = 0; j < flashLights.Length; j++)
				{
					flashTimers[j] = 0f;
					if (!(flashLights[j] == null))
					{
						flashLights[j].intensity = 0f;
						flashLights[j].enabled = false;
					}
				}
			}
			StopCues();
		}

		public void Prewarm()
		{
			if (!built)
			{
				Build();
			}
			if (all == null)
			{
				return;
			}
			Transform transform = ViewTransform();
			Vector3 pos = ((transform != null) ? (transform.position + transform.forward * 3f) : Vector3.up);
			Color c = new Color(0f, 0f, 0f, 0f);
			for (int i = 0; i < all.Length; i++)
			{
				if (all[i] != null)
				{
					all[i].Emit(P(pos, Vector3.zero, 0.01f, 0.05f, c), 1);
				}
			}
			if (flashLights == null)
			{
				return;
			}
			for (int j = 0; j < flashLights.Length; j++)
			{
				if (flashLights[j] != null)
				{
					flashLights[j].intensity = 0f;
					flashLights[j].enabled = false;
				}
			}
		}

		public void PlayCue(SuperCueEvent e)
		{
			if (!built)
			{
				Build();
			}
			string nombre = e.cue.nombre;
			if (!string.IsNullOrEmpty(nombre))
			{
				float num = ((e.cue.intensidad > 0f) ? e.cue.intensidad : 1f);
				Transform transform = e.anchor;
				RobotRig robotRig = ((e.owner != null) ? e.owner.Rig : null);
				if (transform == null && robotRig != null && !string.IsNullOrEmpty(e.cue.hueso))
				{
					transform = robotRig.Bone(e.cue.hueso);
				}
				Vector3 vector = ((transform != null) ? transform.position : e.position);
				Vector3 vector2 = e.forward;
				vector2.y = 0f;
				if (vector2.sqrMagnitude < 0.0001f)
				{
					vector2 = ((e.owner != null) ? e.owner.Forward : Vector3.forward);
				}
				vector2.Normalize();
				switch (nombre)
				{
				case "PolvoPie":
					GroundBurst(vector, vector2, 0.85f * num, 0.9f);
					Chips(Ground(vector) + Vector3.up * 0.05f, Vector3.up, 0.5f * num, new Color(0.45f, 0.43f, 0.4f));
					Ring(Ground(vector) + Vector3.up * 0.15f, 1.3f * num, 0.22f, new Color(0.9f, 0.85f, 0.75f, 0.35f));
					break;
				case "ChispasSeguros":
				{
					Vector3 vector5 = ((robotRig != null && robotRig.antebrazoR != null) ? robotRig.antebrazoR.right : Vector3.up);
					Sparks(vector, vector5, Vector3.up, 0.45f * num, new Color(1f, 0.86f, 0.55f));
					Sparks(vector, -vector5, Vector3.up, 0.3f * num, new Color(1f, 0.86f, 0.55f));
					FlashBillboard(vector, 0.4f, new Color(1f, 0.85f, 0.6f), 0.06f);
					break;
				}
				case "VaporFuga":
				{
					Transform transform3 = ResolveVent(transform, e.owner);
					Vector3 pos = ((transform3 != null) ? transform3.position : vector);
					AddEmitter(1, transform3, e.owner, pos, vector2, Mathf.Max(0.15f, e.cue.duracion), num);
					Steam(pos, VentDirection(transform3, e.owner, vector2), 0.8f * num);
					break;
				}
				case "HumoBrazo":
				{
					Transform transform2 = ResolveVent(transform, e.owner);
					AddEmitter(2, transform2, e.owner, (transform2 != null) ? transform2.position : vector, vector2, Mathf.Max(0.3f, e.cue.duracion), num);
					break;
				}
				case "OndaImpacto":
				{
					Color color = new Color(1f, 0.8f, 0.5f);
					Ring(vector, 2.4f * Mathf.Sqrt(num), 0.24f, color);
					Ring(vector, 1.4f * Mathf.Sqrt(num), 0.16f, new Color(1f, 0.95f, 0.85f));
					Star(vector, 1f, new Color(1f, 0.9f, 0.7f));
					Flash(vector, 1f, color);
					break;
				}
				case "PolvoCaida":
				{
					Vector3 vector4 = Ground(vector);
					GroundBurst(vector4, vector2, 1.2f * num, 1.4f);
					Ring(vector4 + Vector3.up * 0.2f, 2.2f * num, 0.3f, new Color(0.9f, 0.85f, 0.75f, 0.4f));
					Sparks(vector4 + Vector3.up * 0.1f, Vector3.up, vector2, 0.6f * num, CombatFeedback.SparkWarm);
					Chips(vector4 + Vector3.up * 0.1f, Vector3.up + vector2 * 0.4f, 0.8f * num, new Color(0.45f, 0.43f, 0.4f));
					break;
				}
				case "PolvoArranque":
				{
					Vector3 vector3 = Ground(vector);
					GroundBurst(vector3, -vector2, 0.6f * num, 0.7f);
					Dust(vector3 - vector2 * 0.2f, 0.8f * num);
					Chips(vector3 + Vector3.up * 0.05f, -vector2 + Vector3.up * 0.6f, 0.4f * num, new Color(0.45f, 0.43f, 0.4f));
					break;
				}
				case "ChispasArticulacion":
					JointSparks(e.owner, vector, num);
					break;
				case "PolvoDerrape":
					AddEmitter(3, transform, e.owner, vector, vector2, Mathf.Max(0.15f, e.cue.duracion), num);
					GroundBurst(Ground(vector), vector2, 0.5f * num, 0.6f);
					break;
				default:
					ExpansionFx.HandleCue(e, vector, vector2, num);
					break;
				}
			}
		}

		public void StopCues()
		{
			for (int i = 0; i < emitters.Length; i++)
			{
				emitters[i].active = false;
				emitters[i].anchor = null;
				emitters[i].owner = null;
			}
		}

		private void OnDestroy()
		{
			SceneManager.sceneUnloaded -= OnSceneUnloaded;
			if (instance == this)
			{
				instance = null;
			}
		}

		private void OnSceneUnloaded(Scene s)
		{
			ClearAll();
		}

		private static int Count(float n, int min)
		{
			return Mathf.Max(min, Mathf.RoundToInt(n * Q));
		}

		private static Transform ViewTransform()
		{
			FightCamera current = FightCamera.Current;
			if (current != null)
			{
				return current.transform;
			}
			Camera main = Camera.main;
			if (!(main != null))
			{
				return null;
			}
			return main.transform;
		}

		private static Vector3 TowardCamera(Vector3 p)
		{
			Transform transform = ViewTransform();
			if (transform == null)
			{
				return Vector3.zero;
			}
			Vector3 vector = transform.position - p;
			float magnitude = vector.magnitude;
			if (!(magnitude > 0.001f))
			{
				return Vector3.zero;
			}
			return vector / magnitude;
		}

		private static Vector3 Ground(Vector3 p)
		{
			return new Vector3(p.x, 0.02f, p.z);
		}

		private static Color Scale(Color c, float f)
		{
			return new Color(c.r * f, c.g * f, c.b * f, c.a);
		}

		private static Material LoadMat(string name, string shader, Color tint, float intensity, ref Texture2D fallbackTex, int fallbackKind)
		{
			Material material = Resources.Load<Material>("FX/" + name);
			if (material != null)
			{
				return material;
			}
			Shader shader2 = Shader.Find(shader);
			if (shader2 == null)
			{
				return null;
			}
			if (fallbackTex == null)
			{
				fallbackTex = MakeTexture(64, fallbackKind);
			}
			material = new Material(shader2)
			{
				name = name
			};
			material.SetTexture("_MainTex", fallbackTex);
			if (material.HasProperty("_Luz"))
			{
				material.SetColor("_Luz", tint);
			}
			material.SetFloat("_Intensidad", intensity);
			return material;
		}

		private static Texture2D MakeTexture(int size, int kind)
		{
			Texture2D texture2D = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
			{
				wrapMode = TextureWrapMode.Clamp,
				name = "Fx_Tex" + kind
			};
			Color32[] array = new Color32[size * size];
			for (int i = 0; i < size; i++)
			{
				for (int j = 0; j < size; j++)
				{
					float num = ((float)j + 0.5f) / (float)size * 2f - 1f;
					float num2 = ((float)i + 0.5f) / (float)size * 2f - 1f;
					float num3 = Mathf.Sqrt(num * num + num2 * num2);
					float num5;
					switch (kind)
					{
					case 0:
						num5 = Mathf.Pow(Mathf.Clamp01(1f - num3), 2.2f);
						break;
					case 1:
						num5 = Mathf.Pow(Mathf.Clamp01(1f - num3), 1.2f);
						break;
					case 2:
					{
						float num6 = Mathf.Pow(Mathf.Clamp01(1f - num3 * 1.7f), 2f);
						float num7 = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(num2) * 12f), 2f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(num)), 1.6f);
						float num8 = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(num) * 12f), 2f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(num2)), 1.6f);
						float f = (num + num2) * 0.7071f;
						float f2 = (num - num2) * 0.7071f;
						float num9 = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(f2) * 16f), 2f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(f) * 1.5f), 2f);
						float num10 = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(f) * 16f), 2f) * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(f2) * 1.5f), 2f);
						num5 = Mathf.Clamp01(num6 + num7 + num8 + 0.5f * (num9 + num10));
						break;
					}
					default:
					{
						float num4 = Mathf.Clamp01(1f - Mathf.Abs(num3 - 0.78f) / 0.16f);
						num4 = num4 * num4 * (3f - 2f * num4);
						num5 = Mathf.Clamp01(num4 + 0.12f * Mathf.Clamp01(1f - num3));
						break;
					}
					}
					array[i * size + j] = new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, (byte)Mathf.RoundToInt(num5 * 255f));
				}
			}
			texture2D.SetPixels32(array);
			texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			return texture2D;
		}

		private ParticleSystem MakeSystem(string name, Material mat, bool stretched, float gravity, int max, bool collide)
		{
			GameObject gameObject = new GameObject(name);
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			ParticleSystem particleSystem = gameObject.AddComponent<ParticleSystem>();
			particleSystem.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = particleSystem.main;
			main.playOnAwake = false;
			main.loop = true;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = max;
			main.gravityModifier = gravity;
			main.startSpeed = 0f;
			main.startLifetime = 1f;
			main.scalingMode = ParticleSystemScalingMode.Shape;
			main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
			ParticleSystem.EmissionModule emission = particleSystem.emission;
			emission.enabled = false;
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = false;
			ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particleSystem.colorOverLifetime;
			colorOverLifetime.enabled = true;
			Gradient gradient = new Gradient();
			gradient.SetKeys(new GradientColorKey[2]
			{
				new GradientColorKey(Color.white, 0f),
				new GradientColorKey(Color.white, 1f)
			}, new GradientAlphaKey[3]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(0.8f, 0.5f),
				new GradientAlphaKey(0f, 1f)
			});
			colorOverLifetime.color = gradient;
			if (collide)
			{
				ParticleSystem.CollisionModule collision = particleSystem.collision;
				collision.enabled = true;
				collision.type = ParticleSystemCollisionType.Planes;
				Transform transform = new GameObject("Suelo").transform;
				transform.SetParent(gameObject.transform, worldPositionStays: false);
				transform.position = Vector3.zero;
				collision.SetPlane(0, transform);
				collision.dampen = 0.45f;
				collision.bounce = 0.35f;
				collision.lifetimeLoss = 0.25f;
			}
			ParticleSystemRenderer component = particleSystem.GetComponent<ParticleSystemRenderer>();
			component.sharedMaterial = mat;
			component.renderMode = (stretched ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard);
			if (stretched)
			{
				component.velocityScale = 0.035f;
				component.lengthScale = 1.2f;
			}
			component.shadowCastingMode = ShadowCastingMode.Off;
			component.receiveShadows = false;
			component.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
			particleSystem.Play();
			return particleSystem;
		}

		private static void SizeCurve(ParticleSystem ps, AnimationCurve curve)
		{
			ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = ps.sizeOverLifetime;
			sizeOverLifetime.enabled = true;
			sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);
		}

		private void Build()
		{
			if (!built)
			{
				built = true;
				UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
				SceneManager.sceneUnloaded -= OnSceneUnloaded;
				SceneManager.sceneUnloaded += OnSceneUnloaded;
				Texture2D fallbackTex = null;
				Texture2D fallbackTex2 = null;
				Material material = LoadMat("Mat_Chispa", "TurnoDeNoche/ParticulaAditiva", Color.white, 60f, ref fallbackTex, 0);
				Material material2 = LoadMat("Mat_Destello", "TurnoDeNoche/ParticulaAditiva", Color.white, 30f, ref fallbackTex, 0);
				Material mat = LoadMat("Mat_Humo", "TurnoDeNoche/ParticulaAlfa", new Color(6f, 6f, 7f), 1f, ref fallbackTex2, 1);
				Material mat2 = LoadMat("Mat_Polvo", "TurnoDeNoche/ParticulaAlfa", new Color(5f, 5f, 5f), 1f, ref fallbackTex2, 1);
				Material mat3 = LoadMat("Mat_Esquirla", "TurnoDeNoche/ParticulaAlfa", new Color(4f, 4f, 4f), 1f, ref fallbackTex, 0);
				Material material3 = null;
				Material material4 = null;
				Material material5 = null;
				if (material2 != null)
				{
					material3 = new Material(material2)
					{
						name = "Fx_Estrella"
					};
					material3.SetTexture("_MainTex", MakeTexture(64, 2));
					material3.SetFloat("_Intensidad", 38f);
					material4 = new Material(material2)
					{
						name = "Fx_Onda"
					};
					material4.SetTexture("_MainTex", MakeTexture(64, 3));
					material4.SetFloat("_Intensidad", 14f);
				}
				if (material != null)
				{
					material5 = new Material(material)
					{
						name = "Fx_Estela"
					};
					material5.SetFloat("_Intensidad", 9f);
				}
				sparks = MakeSystem("Chispas", material, stretched: true, 1.6f, 1800, collide: true);
				weld = MakeSystem("Soldadura", material, stretched: true, 1.2f, 600, collide: true);
				flash = MakeSystem("Destello", material2, stretched: false, 0f, 96, collide: false);
				star = MakeSystem("Estrella", material3, stretched: false, 0f, 48, collide: false);
				ring = MakeSystem("Onda", material4, stretched: false, 0f, 32, collide: false);
				streak = MakeSystem("Estela", material5, stretched: true, 0f, 400, collide: false);
				dust = MakeSystem("Polvo", mat2, stretched: false, -0.02f, 500, collide: false);
				steam = MakeSystem("Vapor", mat, stretched: false, -0.05f, 500, collide: false);
				smoke = MakeSystem("Humo", mat, stretched: false, -0.08f, 600, collide: false);
				chips = MakeSystem("Esquirlas", mat3, stretched: false, 2.2f, 360, collide: true);
				all = new ParticleSystem[10] { sparks, weld, flash, star, ring, streak, dust, steam, smoke, chips };
				SizeCurve(flash, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.4f));
				SizeCurve(star, new AnimationCurve(new Keyframe(0f, 0.6f, 0f, 6f), new Keyframe(0.25f, 1.1f), new Keyframe(1f, 0.8f)));
				SizeCurve(ring, new AnimationCurve(new Keyframe(0f, 0.12f, 0f, 3.2f), new Keyframe(1f, 1f, 0.2f, 0f)));
				ParticleSystem[] array = new ParticleSystem[3] { flash, star, ring };
				for (int i = 0; i < array.Length; i++)
				{
					array[i].GetComponent<ParticleSystemRenderer>().maxParticleSize = 3f;
				}
				ParticleSystemRenderer component = streak.GetComponent<ParticleSystemRenderer>();
				component.velocityScale = 0.05f;
				component.lengthScale = 1.5f;
				ParticleSystemRenderer component2 = sparks.GetComponent<ParticleSystemRenderer>();
				component2.velocityScale = 0.04f;
				component2.lengthScale = 1.4f;
				array = new ParticleSystem[3] { dust, steam, smoke };
				foreach (ParticleSystem obj in array)
				{
					SizeCurve(obj, AnimationCurve.EaseInOut(0f, 0.4f, 1f, 1.6f));
					ParticleSystem.RotationOverLifetimeModule rotationOverLifetime = obj.rotationOverLifetime;
					rotationOverLifetime.enabled = true;
					rotationOverLifetime.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
				}
				flashLights = new Light[4];
				flashTimers = new float[4];
				flashPeaks = new float[4];
				for (int j = 0; j < flashLights.Length; j++)
				{
					GameObject obj2 = new GameObject("LuzImpacto" + j);
					obj2.transform.SetParent(base.transform, worldPositionStays: false);
					HDAdditionalLightData hDAdditionalLightData = obj2.AddComponent<HDAdditionalLightData>();
					Light component3 = obj2.GetComponent<Light>();
					component3.type = LightType.Point;
					component3.range = 6f;
					component3.color = new Color(1f, 0.72f, 0.42f);
					component3.intensity = 0f;
					component3.shadows = LightShadows.None;
					hDAdditionalLightData.affectsVolumetric = false;
					component3.enabled = false;
					flashLights[j] = component3;
				}
			}
		}

		private void Update()
		{
			if (!built)
			{
				return;
			}
			float unscaledDeltaTime = Time.unscaledDeltaTime;
			for (int i = 0; i < flashLights.Length; i++)
			{
				if (flashTimers[i] <= 0f)
				{
					continue;
				}
				flashTimers[i] -= unscaledDeltaTime;
				Light light = flashLights[i];
				if (!(light == null))
				{
					float num = Mathf.Clamp01(flashTimers[i] / 0.12f);
					light.intensity = flashPeaks[i] * num * num;
					if (flashTimers[i] <= 0f)
					{
						light.enabled = false;
					}
				}
			}
			float deltaTime = Time.deltaTime;
			if (deltaTime <= 0f)
			{
				return;
			}
			for (int j = 0; j < emitters.Length; j++)
			{
				if (emitters[j].active)
				{
					UpdateEmitter(ref emitters[j], deltaTime);
				}
			}
		}

		private static ParticleSystem.EmitParams P(Vector3 pos, Vector3 vel, float size, float life, Color c)
		{
			return new ParticleSystem.EmitParams
			{
				position = pos,
				velocity = vel,
				startSize = size,
				startLifetime = life,
				startColor = c,
				applyShapeToPosition = false
			};
		}

		public void Sparks(Vector3 pos, Vector3 normal, Vector3 dir, float strength, Color tint)
		{
			if (built)
			{
				strength = Mathf.Clamp(strength, 0f, 1.5f);
				Vector3 vector = ((normal.sqrMagnitude > 1E-06f) ? normal.normalized : Vector3.up);
				Vector3 obj = ((dir.sqrMagnitude > 1E-06f) ? dir.normalized : (-vector));
				Vector3 vector2 = Vector3.Reflect(obj, vector);
				if (Vector3.Dot(vector2, vector) < 0.25f)
				{
					vector2 = (vector2 + vector * 0.9f).normalized;
				}
				Vector3 vector3 = obj - Vector3.Dot(obj, vector) * vector;
				Vector3 vector4 = TowardCamera(pos);
				Vector3 vector5 = vector2 * 0.85f + vector3 * 0.45f + Vector3.up * 0.2f + vector4 * 0.3f;
				vector5 = ((vector5.sqrMagnitude > 1E-06f) ? vector5.normalized : vector);
				Vector3 vector6 = pos + vector * 0.03f + vector4 * 0.06f;
				float num = Mathf.Clamp01(strength);
				int num2 = Count(Mathf.Lerp(18f, 80f, num) * Mathf.Max(1f, strength), 10);
				float minInclusive = 0.022f + 0.01f * num;
				float maxInclusive = 0.045f + 0.02f * num;
				float maxInclusive2 = 5f + 7f * num;
				for (int i = 0; i < num2; i++)
				{
					Vector3 vel = (vector5 + UnityEngine.Random.insideUnitSphere * 0.8f).normalized * UnityEngine.Random.Range(3f, maxInclusive2);
					Color c = Color.Lerp(tint, Color.white, UnityEngine.Random.value * 0.55f);
					sparks.Emit(P(vector6 + UnityEngine.Random.insideUnitSphere * 0.04f, vel, UnityEngine.Random.Range(minInclusive, maxInclusive), UnityEngine.Random.Range(0.14f, 0.28f + 0.3f * num), c), 1);
				}
			}
		}

		public void Flash(Vector3 pos, float strength, Color color)
		{
			if (!built)
			{
				return;
			}
			float destellos = SettingsStore.Data.destellos;
			if (!(destellos <= 0.01f))
			{
				strength = Mathf.Clamp01(strength);
				Vector3 vector = TowardCamera(pos);
				bool flag = LightBudget == 0;
				float num = Mathf.Lerp(0.38f, 1.05f, strength) * Mathf.Lerp(0.5f, 1f, destellos) * (flag ? 1.3f : 1f);
				Vector3 pos2 = pos + vector * 0.3f;
				flash.Emit(P(pos2, Vector3.zero, num, 0.07f + 0.06f * strength, Scale(color, Mathf.Lerp(0.4f, 1f, destellos))), 1);
				if (flag)
				{
					Color c = Scale(color, 0.35f * destellos);
					c.a = 0.6f;
					flash.Emit(P(pos2, Vector3.zero, num * 2.6f, 0.1f + 0.06f * strength, c), 1);
				}
				LightPulse(pos + vector * 0.4f, Mathf.Lerp(300f, 2600f, strength) * destellos, color);
			}
		}

		public void Star(Vector3 pos, float strength, Color color)
		{
			if (built && !(star == null))
			{
				float destellos = SettingsStore.Data.destellos;
				if (!(destellos <= 0.01f))
				{
					strength = Mathf.Clamp01(strength);
					ParticleSystem.EmitParams emitParams = P(pos + TowardCamera(pos) * 0.32f, Vector3.zero, Mathf.Lerp(0.5f, 1.15f, strength) * Mathf.Lerp(0.6f, 1f, destellos), 0.06f + 0.05f * strength, Scale(color, Mathf.Lerp(0.5f, 1f, destellos)));
					emitParams.rotation = UnityEngine.Random.Range(0f, 90f);
					star.Emit(emitParams, 1);
				}
			}
		}

		public void Ring(Vector3 pos, float size, float life, Color color)
		{
			if (built && !(ring == null))
			{
				float f = Mathf.Max(0.35f, SettingsStore.Data.destellos);
				ParticleSystem.EmitParams emitParams = P(pos + TowardCamera(pos) * 0.25f, Vector3.zero, size, life, Scale(color, f));
				emitParams.rotation = UnityEngine.Random.Range(0f, 360f);
				ring.Emit(emitParams, 1);
			}
		}

		public void BlockBurst(Vector3 pos, Vector3 normal, float strength)
		{
			if (!built)
			{
				return;
			}
			strength = Mathf.Clamp01(strength);
			Vector3 vector = ((normal.sqrMagnitude > 1E-06f) ? normal.normalized : Vector3.up);
			Vector3 vector2 = TowardCamera(pos);
			Vector3 vector3 = pos + vector * 0.04f + vector2 * 0.06f;
			int num = Count(Mathf.Lerp(18f, 36f, strength), 12);
			for (int i = 0; i < num; i++)
			{
				Vector3 vel = (vector * 0.55f + vector2 * 0.2f + UnityEngine.Random.insideUnitSphere).normalized * UnityEngine.Random.Range(2.5f, 4.5f + 3f * strength);
				Color c = Color.Lerp(CombatFeedback.SparkCold, Color.white, 0.3f + UnityEngine.Random.value * 0.5f);
				sparks.Emit(P(vector3 + UnityEngine.Random.insideUnitSphere * 0.05f, vel, UnityEngine.Random.Range(0.02f, 0.04f), UnityEngine.Random.Range(0.07f, 0.15f + 0.08f * strength), c), 1);
			}
			float destellos = SettingsStore.Data.destellos;
			if (destellos > 0.01f)
			{
				Color color = new Color(0.8f, 0.9f, 1f);
				flash.Emit(P(pos + vector2 * 0.3f, Vector3.zero, Mathf.Lerp(0.3f, 0.55f, strength) * Mathf.Lerp(0.6f, 1f, destellos), 0.05f + 0.03f * strength, Scale(color, destellos)), 1);
				if (strength > 0.7f)
				{
					LightPulse(pos + vector2 * 0.4f, 700f * destellos, color);
				}
			}
		}

		public void Streak(Vector3 from, Vector3 to, float strength)
		{
			if (!built || streak == null)
			{
				return;
			}
			Vector3 vector = to - from;
			float magnitude = vector.magnitude;
			if (!(magnitude < 0.01f))
			{
				Vector3 vector2 = vector / magnitude;
				int num = Mathf.Clamp(Mathf.RoundToInt(magnitude * 16f * Q), 1, 8);
				Color c = new Color(0.78f, 0.86f, 1f, 0.55f * Mathf.Clamp01(strength));
				for (int i = 0; i < num; i++)
				{
					Vector3 pos = Vector3.Lerp(from, to, ((float)i + UnityEngine.Random.value) / (float)num);
					streak.Emit(P(pos, vector2 * UnityEngine.Random.Range(2.2f, 3.6f), UnityEngine.Random.Range(0.03f, 0.05f), UnityEngine.Random.Range(0.1f, 0.17f), c), 1);
				}
			}
		}

		private void FlashBillboard(Vector3 pos, float size, Color color, float life)
		{
			float destellos = SettingsStore.Data.destellos;
			if (!(destellos <= 0.01f))
			{
				flash.Emit(P(pos + TowardCamera(pos) * 0.2f, Vector3.zero, size * Mathf.Lerp(0.6f, 1f, destellos), life, Scale(color, destellos)), 1);
			}
		}

		private void LightPulse(Vector3 pos, float intensity, Color color)
		{
			int num = Mathf.Min(LightBudget, flashLights.Length);
			if (num > 0 && !(intensity <= 0f))
			{
				int num2 = nextLight % num;
				nextLight = (num2 + 1) % num;
				Light light = flashLights[num2];
				if (!(light == null))
				{
					flashTimers[num2] = 0.12f;
					flashPeaks[num2] = intensity;
					light.color = color;
					light.transform.position = pos;
					light.intensity = intensity;
					light.enabled = true;
				}
			}
		}

		public void Dust(Vector3 pos, float strength)
		{
			if (built)
			{
				int num = Count(Mathf.Lerp(2f, 9f, Mathf.Clamp01(strength)) * Mathf.Max(1f, strength), 1);
				for (int i = 0; i < num; i++)
				{
					Vector3 insideUnitSphere = UnityEngine.Random.insideUnitSphere;
					insideUnitSphere.y = Mathf.Abs(insideUnitSphere.y) * 0.25f;
					dust.Emit(P(pos + new Vector3(insideUnitSphere.x, 0.02f, insideUnitSphere.z) * 0.15f, new Vector3(insideUnitSphere.x, 0.15f, insideUnitSphere.z) * (0.4f + strength), UnityEngine.Random.Range(0.18f, 0.35f) * (0.6f + strength), UnityEngine.Random.Range(0.5f, 1f), new Color(0.6f, 0.58f, 0.55f, Mathf.Clamp01(0.32f * strength + 0.05f))), 1);
				}
			}
		}

		private void GroundBurst(Vector3 pos, Vector3 bias, float strength, float radius)
		{
			Vector3 vector = Ground(pos);
			int num = Count(Mathf.Lerp(8f, 26f, Mathf.Clamp01(strength)), 6);
			for (int i = 0; i < num; i++)
			{
				float f = ((float)i + UnityEngine.Random.value * 0.6f) / (float)num * MathF.PI * 2f;
				Vector3 vector2 = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
				Vector3 vel = (vector2 + bias * 0.35f) * UnityEngine.Random.Range(1.2f, 2.4f) * radius + Vector3.up * UnityEngine.Random.Range(0.1f, 0.45f);
				float size = UnityEngine.Random.Range(0.22f, 0.45f) * (0.7f + 0.5f * strength);
				dust.Emit(P(vector + vector2 * 0.15f, vel, size, UnityEngine.Random.Range(0.6f, 1.1f), new Color(0.62f, 0.6f, 0.56f, Mathf.Clamp01(0.3f + 0.25f * strength))), 1);
			}
		}

		public void Steam(Vector3 pos, Vector3 dir, float strength)
		{
			if (built)
			{
				int num = Count(Mathf.Lerp(4f, 18f, Mathf.Clamp01(strength)), 2);
				for (int i = 0; i < num; i++)
				{
					Vector3 vel = (dir + UnityEngine.Random.insideUnitSphere * 0.5f) * UnityEngine.Random.Range(0.6f, 2.2f) * (0.5f + strength);
					steam.Emit(P(pos + UnityEngine.Random.insideUnitSphere * 0.05f, vel, UnityEngine.Random.Range(0.12f, 0.3f), UnityEngine.Random.Range(0.4f, 0.9f), new Color(0.9f, 0.9f, 0.95f, 0.35f)), 1);
				}
			}
		}

		public void Chips(Vector3 pos, Vector3 dir, float strength, Color color)
		{
			if (built)
			{
				int num = Count(Mathf.Lerp(3f, 16f, Mathf.Clamp01(strength)), 2);
				for (int i = 0; i < num; i++)
				{
					Vector3 vel = (dir + UnityEngine.Random.insideUnitSphere * 0.9f + Vector3.up * 0.5f).normalized * UnityEngine.Random.Range(1.5f, 4.5f);
					chips.Emit(P(pos, vel, UnityEngine.Random.Range(0.02f, 0.05f), UnityEngine.Random.Range(0.6f, 1.4f), color), 1);
				}
			}
		}

		public void SmokePuff(Vector3 pos, float strength)
		{
			if (built)
			{
				smoke.Emit(P(pos + UnityEngine.Random.insideUnitSphere * 0.05f, Vector3.up * UnityEngine.Random.Range(0.3f, 0.7f) + UnityEngine.Random.insideUnitSphere * 0.1f, UnityEngine.Random.Range(0.18f, 0.35f), UnityEngine.Random.Range(1.2f, 2.2f), new Color(0.15f, 0.14f, 0.13f, Mathf.Clamp01(0.35f * strength))), 1);
			}
		}

		public void Weld(Vector3 pos, float strength)
		{
			if (built)
			{
				int num = Count(Mathf.Lerp(6f, 26f, Mathf.Clamp01(strength)), 2);
				for (int i = 0; i < num; i++)
				{
					Vector3 vel = (UnityEngine.Random.insideUnitSphere + Vector3.down * 0.3f).normalized * UnityEngine.Random.Range(0.8f, 3.2f);
					weld.Emit(P(pos, vel, UnityEngine.Random.Range(0.01f, 0.02f), UnityEngine.Random.Range(0.3f, 0.9f), new Color(1f, 0.85f, 0.6f)), 1);
				}
			}
		}

		private static Transform ResolveVent(Transform anchor, Fighter owner)
		{
			if (anchor != null)
			{
				return anchor;
			}
			RobotRig robotRig = ((owner != null) ? owner.Rig : null);
			if (robotRig == null)
			{
				return null;
			}
			if (robotRig.salidaVapor != null)
			{
				return robotRig.salidaVapor;
			}
			Transform transform = robotRig.Bone("SalidaVapor");
			if (transform != null)
			{
				return transform;
			}
			transform = robotRig.Bone("Escape");
			if (!(transform != null))
			{
				return robotRig.antebrazoR;
			}
			return transform;
		}

		private static Vector3 VentDirection(Transform vent, Fighter owner, Vector3 fallbackFwd)
		{
			Vector3 vector = ((owner != null) ? owner.Forward : fallbackFwd);
			Vector3 normalized = (-vector * 0.5f + Vector3.up * 0.85f).normalized;
			if (vent == null)
			{
				return normalized;
			}
			Vector3 forward = vent.forward;
			if (Vector3.Dot(forward, vector) > 0.3f || forward.y < -0.3f)
			{
				return normalized;
			}
			return (forward + Vector3.up * 0.25f).normalized;
		}

		private void AddEmitter(int kind, Transform anchor, Fighter owner, Vector3 pos, Vector3 fwd, float duration, float k)
		{
			int num = -1;
			float num2 = -1f;
			for (int i = 0; i < emitters.Length; i++)
			{
				if (!emitters[i].active)
				{
					num = i;
					break;
				}
				float time = emitters[i].time;
				if (time > num2)
				{
					num2 = time;
					num = i;
				}
			}
			if (num >= 0)
			{
				emitters[num] = new Emitter
				{
					active = true,
					kind = kind,
					anchor = anchor,
					hasAnchor = (anchor != null),
					owner = owner,
					pos = ((anchor != null) ? anchor.position : pos),
					fwd = fwd,
					time = 0f,
					dur = duration,
					acc = 0f,
					k = k
				};
			}
		}

		private void UpdateEmitter(ref Emitter em, float dt)
		{
			em.time += dt;
			if (em.hasAnchor)
			{
				if (em.anchor != null)
				{
					em.pos = em.anchor.position;
				}
				else
				{
					em.hasAnchor = false;
					em.anchor = null;
				}
			}
			float num = ((em.dur > 0f) ? (em.time / em.dur) : 1f);
			if (num >= 1f)
			{
				em.active = false;
				em.anchor = null;
				em.owner = null;
				return;
			}
			float num2 = 1f - Mathf.SmoothStep(0.55f, 1f, num);
			int kind = em.kind;
			em.acc += kind switch
			{
				1 => 75f * (1f - 0.4f * num), 
				2 => 18f, 
				_ => 48f, 
			} * Q * em.k * dt;
			int num3 = (int)em.acc;
			em.acc -= num3;
			if (num3 <= 0)
			{
				return;
			}
			if (num3 > 10)
			{
				num3 = 10;
			}
			switch (em.kind)
			{
			case 1:
			{
				Vector3 vector = VentDirection(em.anchor, em.owner, em.fwd);
				for (int i = 0; i < num3; i++)
				{
					Vector3 vel = (vector + UnityEngine.Random.insideUnitSphere * 0.22f) * UnityEngine.Random.Range(2.2f, 3.8f);
					steam.Emit(P(em.pos + UnityEngine.Random.insideUnitSphere * 0.02f, vel, UnityEngine.Random.Range(0.08f, 0.18f), UnityEngine.Random.Range(0.3f, 0.55f), new Color(0.92f, 0.93f, 0.97f, 0.45f * (0.4f + 0.6f * num2))), 1);
				}
				return;
			}
			case 2:
			{
				Vector3 vector2 = -em.fwd * 0.15f;
				for (int j = 0; j < num3; j++)
				{
					Vector3 vel2 = Vector3.up * UnityEngine.Random.Range(0.35f, 0.75f) + vector2 + UnityEngine.Random.insideUnitSphere * 0.08f;
					smoke.Emit(P(em.pos + UnityEngine.Random.insideUnitSphere * 0.03f, vel2, UnityEngine.Random.Range(0.12f, 0.24f), UnityEngine.Random.Range(1.1f, 1.7f), new Color(0.2f, 0.19f, 0.18f, 0.5f * num2)), 1);
				}
				return;
			}
			}
			Vector3 vector3 = Ground(em.pos);
			for (int k = 0; k < num3; k++)
			{
				Vector3 vector4 = Vector3.Cross(Vector3.up, em.fwd) * UnityEngine.Random.Range(-0.6f, 0.6f);
				Vector3 vel3 = -em.fwd * UnityEngine.Random.Range(0.6f, 1.4f) + vector4 + Vector3.up * UnityEngine.Random.Range(0.15f, 0.5f);
				dust.Emit(P(vector3 + UnityEngine.Random.insideUnitSphere * 0.06f, vel3, UnityEngine.Random.Range(0.18f, 0.34f), UnityEngine.Random.Range(0.45f, 0.8f), new Color(0.62f, 0.6f, 0.56f, 0.4f * num2)), 1);
			}
			if (UnityEngine.Random.value < 0.35f)
			{
				sparks.Emit(P(vector3 + Vector3.up * 0.03f, (-em.fwd + Vector3.up * 0.3f + UnityEngine.Random.insideUnitSphere * 0.4f).normalized * UnityEngine.Random.Range(2f, 3.5f), UnityEngine.Random.Range(0.018f, 0.03f), UnityEngine.Random.Range(0.12f, 0.25f), CombatFeedback.SparkWarm), 1);
			}
		}

		private void JointSparks(Fighter owner, Vector3 fallback, float k)
		{
			Color c = new Color(0.45f, 0.9f, 1f);
			RobotRig robotRig = ((owner != null) ? owner.Rig : null);
			int num = 0;
			if (robotRig != null && robotRig.lucesArticulacion != null && robotRig.lucesArticulacion.Length != 0)
			{
				for (int i = 0; i < robotRig.lucesArticulacion.Length; i++)
				{
					Renderer renderer = robotRig.lucesArticulacion[i];
					if (!(renderer == null))
					{
						JointBurst(renderer.transform.position, c, k);
						num++;
					}
				}
			}
			if (num == 0 && robotRig != null)
			{
				JointBurst((robotRig.antebrazoL != null) ? robotRig.antebrazoL.position : fallback, c, k);
				JointBurst((robotRig.antebrazoR != null) ? robotRig.antebrazoR.position : fallback, c, k);
				JointBurst((robotRig.piernaL != null) ? robotRig.piernaL.position : fallback, c, k);
				JointBurst((robotRig.piernaR != null) ? robotRig.piernaR.position : fallback, c, k);
				JointBurst((robotRig.pelvis != null) ? robotRig.pelvis.position : fallback, c, k);
				num = 5;
			}
			if (num == 0)
			{
				JointBurst(fallback, c, k * 2f);
			}
		}

		private void JointBurst(Vector3 p, Color c, float k)
		{
			int num = Count(6f * k, 3);
			for (int i = 0; i < num; i++)
			{
				Vector3 vel = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(1.2f, 2.6f) + Vector3.up * 0.3f;
				sparks.Emit(P(p + UnityEngine.Random.insideUnitSphere * 0.03f, vel, UnityEngine.Random.Range(0.014f, 0.026f), UnityEngine.Random.Range(0.08f, 0.18f), Color.Lerp(c, Color.white, UnityEngine.Random.value * 0.4f)), 1);
			}
			FlashBillboard(p, 0.22f, c, 0.08f);
		}
	}
}
