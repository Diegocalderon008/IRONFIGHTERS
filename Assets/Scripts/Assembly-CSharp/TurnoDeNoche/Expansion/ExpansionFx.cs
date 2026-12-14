using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TurnoDeNoche
{
	/// <summary>
	/// Efectos de la expansión: rayos, fuego, hielo, hologramas y gravedad.
	/// Recibe las señales de súper desconocidas para Fx (Fx.PlayCue -> default) y escucha al CombatDirector
	/// para los especiales (proyectiles, desvanecimiento, atracción). No cambia ninguna regla de combate:
	/// el daño lo siguen calculando Fighter y CombatDirector con los datos de cada movimiento.
	/// </summary>
	public sealed class ExpansionFx : MonoBehaviour
	{
		private struct Job
		{
			public string kind;

			public Fighter owner;

			public Transform anchor;

			public Vector3 pos;

			public Vector3 fwd;

			public float t0;

			public float dur;

			public float k;

			public float acc;
		}

		private struct Shot
		{
			public string kind;

			public Fighter owner;

			public Vector3 from;

			public Vector3 to;

			public float t0;

			public float travel;
		}

		private struct Pull
		{
			public Fighter attacker;

			public Fighter victim;

			public float t0;

			public float dur;

			public float meters;

			public float done;
		}

		private sealed class Ghost
		{
			public GameObject root;

			public float t0;

			public float life;

			public Color color;

			public Fighter owner;

			public Vector3 target;

			public bool converge;

			public float convergeAt;

			public List<Renderer> renderers = new List<Renderer>();
		}

		private sealed class Frozen
		{
			public Fighter victim;

			public List<GameObject> parts = new List<GameObject>();

			public float until;
		}

		private sealed class MoveFx
		{
			public string kind;

			public Vector3 hit;

			public float travel;

			public float pull;
		}

		private static ExpansionFx instance;

		private ParticleSystem glow;

		private ParticleSystem spark;

		private ParticleSystem smoke;

		private ParticleSystem shard;

		private Material lineMat;

		private Texture2D lineTex;

		private readonly List<LineRenderer> lines = new List<LineRenderer>();

		private readonly List<float> lineEnd = new List<float>();

		private readonly List<Job> jobs = new List<Job>();

		private readonly List<Shot> shots = new List<Shot>();

		private readonly List<Pull> pulls = new List<Pull>();

		private readonly List<Ghost> ghosts = new List<Ghost>();

		private readonly List<Frozen> frozen = new List<Frozen>();

		private readonly List<KeyValuePair<ExpansionArmor, float>> vanish = new List<KeyValuePair<ExpansionArmor, float>>();

		private readonly Dictionary<Color, Material> ghostMats = new Dictionary<Color, Material>();

		private Material iceMat;

		private CombatDirector bound;

		private bool built;

		private static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");

		private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

		public static readonly Color Electric = new Color(0.45f, 0.8f, 1f);

		public static readonly Color Fire = new Color(1f, 0.45f, 0.08f);

		public static readonly Color Ice = new Color(0.65f, 0.92f, 1f);

		public static readonly Color Phantom = new Color(0.72f, 0.38f, 1f);

		public static readonly Color Gravity = new Color(0.62f, 0.3f, 1f);

		public static readonly Color Hydraulic = new Color(1f, 0.58f, 0.18f);

		private static readonly Dictionary<string, MoveFx> moveFx = new Dictionary<string, MoveFx>
		{
			{ "volt_chispa", new MoveFx { kind = "zap" } },
			{ "volt_doblechispa", new MoveFx { kind = "zap" } },
			{ "volt_arco", new MoveFx { kind = "arc" } },
			{ "volt_giratoria", new MoveFx { kind = "arc" } },
			{ "volt_descarga", new MoveFx { kind = "bolt", hit = new Vector3(0f, 1.45f, 2f), travel = 0.04f } },
			{ "volt_tormenta", new MoveFx { kind = "zap" } },
			{ "pyrax_brasa", new MoveFx { kind = "ember" } },
			{ "pyrax_llamarada", new MoveFx { kind = "ember" } },
			{ "pyrax_igneo", new MoveFx { kind = "blast" } },
			{ "pyrax_detonante", new MoveFx { kind = "blast" } },
			{ "pyrax_termico", new MoveFx { kind = "fireball", hit = new Vector3(0f, 1.4f, 2.2f), travel = 0.16f } },
			{ "pyrax_supernova", new MoveFx { kind = "ember" } },
			{ "frost_esquirla", new MoveFx { kind = "chip" } },
			{ "frost_cristal", new MoveFx { kind = "chip" } },
			{ "frost_tempano", new MoveFx { kind = "chip" } },
			{ "frost_polar", new MoveFx { kind = "chip" } },
			{ "frost_congelante", new MoveFx { kind = "iceshot", hit = new Vector3(0f, 1.5f, 2.15f), travel = 0.14f } },
			{ "frost_cero", new MoveFx { kind = "chip" } },
			{ "spectre_destello", new MoveFx { kind = "phase" } },
			{ "spectre_reflejo", new MoveFx { kind = "phase" } },
			{ "spectre_guadana", new MoveFx { kind = "phase" } },
			{ "spectre_creciente", new MoveFx { kind = "phase" } },
			{ "spectre_holograma", new MoveFx { kind = "blink" } },
			{ "spectre_legion", new MoveFx { kind = "phase" } },
			{ "gravitas_pulso", new MoveFx { kind = "ripple" } },
			{ "gravitas_contrapulso", new MoveFx { kind = "ripple" } },
			{ "gravitas_prensa", new MoveFx { kind = "ripple" } },
			{ "gravitas_barrido", new MoveFx { kind = "ripple" } },
			{ "gravitas_pozo", new MoveFx { kind = "well", hit = new Vector3(0f, 1.2f, 2.2f), travel = 0.12f, pull = 1.05f } },
			{ "gravitas_singularidad", new MoveFx { kind = "sphere", hit = new Vector3(0f, 1.3f, 1.95f), travel = 0.14f } },
			{ "titan_martinete", new MoveFx { kind = "steam" } },
			{ "titan_contramartinete", new MoveFx { kind = "steam" } },
			{ "titan_mazo", new MoveFx { kind = "slam" } },
			{ "titan_pisoton", new MoveFx { kind = "steam" } },
			{ "titan_sismo", new MoveFx { kind = "quake", hit = new Vector3(0f, 0.75f, 1.85f), travel = 0.18f } },
			{ "titan_cataclismo", new MoveFx { kind = "steam" } }
		};

		public static ExpansionFx I
		{
			get
			{
				if (instance == null)
				{
					instance = new GameObject("EfectosExpansion").AddComponent<ExpansionFx>();
					instance.Build();
				}
				return instance;
			}
		}

		/// <summary>Punto de entrada desde Fx.PlayCue para las señales que Fx no conoce.</summary>
		public static void HandleCue(SuperCueEvent e, Vector3 pos, Vector3 fwd, float k)
		{
			if (string.IsNullOrEmpty(e.cue.nombre))
			{
				return;
			}
			try
			{
				I.PlayCue(e, pos, fwd, k);
			}
			catch (System.Exception ex)
			{
				Debug.LogWarning("ExpansionFx: fallo en el efecto " + e.cue.nombre + ": " + ex.Message);
			}
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
		private static void Boot()
		{
			ExpansionFx fx = I;
			fx.enabled = true;
		}

		private void Build()
		{
			if (built)
			{
				return;
			}
			built = true;
			DontDestroyOnLoad(gameObject);
			SceneManager.sceneUnloaded += OnSceneUnloaded;
			Material dest = Resources.Load<Material>("FX/Mat_Destello");
			Material chis = Resources.Load<Material>("FX/Mat_Chispa");
			Material humo = Resources.Load<Material>("FX/Mat_Humo");
			Material esq = Resources.Load<Material>("FX/Mat_Esquirla");
			glow = MakeSystem("Brillo", dest, stretched: false, -0.05f, 1600);
			spark = MakeSystem("Chispa", chis, stretched: true, 0.6f, 900);
			smoke = MakeSystem("Humo", humo, stretched: false, -0.08f, 500);
			shard = MakeSystem("Esquirla", esq, stretched: false, 1.1f, 500);
			lineTex = new Texture2D(4, 32, TextureFormat.RGBA32, mipChain: false);
			lineTex.wrapMode = TextureWrapMode.Clamp;
			for (int y = 0; y < 32; y++)
			{
				float v = 1f - Mathf.Abs(((float)y + 0.5f) / 32f * 2f - 1f);
				v = v * v;
				for (int x = 0; x < 4; x++)
				{
					lineTex.SetPixel(x, y, new Color(1f, 1f, 1f, v));
				}
			}
			lineTex.Apply();
			if (dest != null)
			{
				lineMat = new Material(dest);
				lineMat.name = "Exp_Linea";
				lineMat.SetTexture("_MainTex", lineTex);
			}
			for (int i = 0; i < 24; i++)
			{
				GameObject go = new GameObject("Rayo" + i);
				go.transform.SetParent(transform, worldPositionStays: false);
				LineRenderer lr = go.AddComponent<LineRenderer>();
				lr.sharedMaterial = lineMat;
				lr.useWorldSpace = true;
				lr.positionCount = 2;
				lr.textureMode = LineTextureMode.Stretch;
				lr.alignment = LineAlignment.View;
				lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
				lr.receiveShadows = false;
				lr.enabled = false;
				lines.Add(lr);
				lineEnd.Add(0f);
			}
		}

		private ParticleSystem MakeSystem(string name, Material mat, bool stretched, float gravity, int max)
		{
			GameObject go = new GameObject(name);
			go.transform.SetParent(transform, worldPositionStays: false);
			ParticleSystem ps = go.AddComponent<ParticleSystem>();
			ps.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = ps.main;
			main.playOnAwake = false;
			main.loop = true;
			main.simulationSpace = ParticleSystemSimulationSpace.World;
			main.maxParticles = max;
			main.gravityModifier = gravity;
			main.startSpeed = 0f;
			main.startLifetime = 1f;
			main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
			ParticleSystem.EmissionModule em = ps.emission;
			em.enabled = false;
			ParticleSystem.ShapeModule sh = ps.shape;
			sh.enabled = false;
			ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
			col.enabled = true;
			Gradient g = new Gradient();
			g.SetKeys(new GradientColorKey[2]
			{
				new GradientColorKey(Color.white, 0f),
				new GradientColorKey(Color.white, 1f)
			}, new GradientAlphaKey[3]
			{
				new GradientAlphaKey(1f, 0f),
				new GradientAlphaKey(0.75f, 0.45f),
				new GradientAlphaKey(0f, 1f)
			});
			col.color = g;
			ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
			size.enabled = true;
			size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, stretched ? 0.3f : 1.6f));
			ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
			r.sharedMaterial = mat;
			r.renderMode = (stretched ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard);
			if (stretched)
			{
				r.velocityScale = 0.04f;
				r.lengthScale = 2.2f;
			}
			r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
			r.receiveShadows = false;
			ps.Play();
			return ps;
		}

		private void OnDestroy()
		{
			SceneManager.sceneUnloaded -= OnSceneUnloaded;
			Unbind();
			if (instance == this)
			{
				instance = null;
			}
		}

		private void OnSceneUnloaded(Scene s)
		{
			ClearAll();
		}

		private void ClearAll()
		{
			jobs.Clear();
			shots.Clear();
			pulls.Clear();
			foreach (Ghost g in ghosts)
			{
				if (g.root != null)
				{
					Destroy(g.root);
				}
			}
			ghosts.Clear();
			foreach (Frozen f in frozen)
			{
				ClearFrozen(f);
			}
			frozen.Clear();
			for (int i = 0; i < vanish.Count; i++)
			{
				if (vanish[i].Key != null)
				{
					vanish[i].Key.SetHidden(value: false);
				}
			}
			vanish.Clear();
			for (int j = 0; j < lines.Count; j++)
			{
				if (lines[j] != null)
				{
					lines[j].enabled = false;
				}
			}
		}

		// ------------------------------------------------------------------ primitivas de partículas
		private static float Q
		{
			get
			{
				int c = GraphicsProfiles.Current;
				if (c <= 0)
				{
					return 0.55f;
				}
				if (c != 1)
				{
					return 1f;
				}
				return 0.8f;
			}
		}

		private void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, float life, Color c, int n = 1, float spread = 0f, float jitter = 0f)
		{
			if (ps == null)
			{
				return;
			}
			int count = Mathf.Max(1, Mathf.RoundToInt((float)n * Q));
			ParticleSystem.EmitParams ep = default(ParticleSystem.EmitParams);
			for (int i = 0; i < count; i++)
			{
				ep.position = pos + Random.insideUnitSphere * jitter;
				ep.velocity = vel + Random.insideUnitSphere * spread;
				ep.startSize = size * Random.Range(0.7f, 1.3f);
				ep.startLifetime = life * Random.Range(0.75f, 1.25f);
				ep.startColor = c;
				ep.rotation = Random.Range(0f, 360f);
				ps.Emit(ep, 1);
			}
		}

		private void Burst(Vector3 pos, Color c, float k)
		{
			Emit(glow, pos, Vector3.zero, 0.9f * k, 0.18f, c, 2);
			Emit(glow, pos, Vector3.zero, 0.35f * k, 0.5f, c, 14, 2.6f * k, 0.1f);
			Emit(spark, pos, Vector3.zero, 0.05f, 0.4f, c, 18, 7f * k, 0.05f);
			if (Fx.I != null)
			{
				Fx.I.Flash(pos, Mathf.Min(1.5f, k), c);
			}
		}

		private void Bolt(Vector3 a, Vector3 b, Color c, float width, float life, int segments = 8, float jag = 0.18f)
		{
			int idx = -1;
			float oldest = float.MaxValue;
			for (int i = 0; i < lines.Count; i++)
			{
				if (!lines[i].enabled)
				{
					idx = i;
					break;
				}
				if (lineEnd[i] < oldest)
				{
					oldest = lineEnd[i];
					idx = i;
				}
			}
			if (idx < 0)
			{
				return;
			}
			LineRenderer lr = lines[idx];
			lr.positionCount = segments + 1;
			Vector3 d = b - a;
			Vector3 side = Vector3.Cross(d.normalized, Vector3.up);
			if (side.sqrMagnitude < 0.01f)
			{
				side = Vector3.right;
			}
			side.Normalize();
			Vector3 up = Vector3.Cross(side, d.normalized);
			for (int j = 0; j <= segments; j++)
			{
				float u = (float)j / (float)segments;
				float amp = Mathf.Sin(u * Mathf.PI) * jag * d.magnitude * 0.35f;
				Vector3 off = (j == 0 || j == segments) ? Vector3.zero : (side * Random.Range(0f - amp, amp) + up * Random.Range(0f - amp, amp));
				lr.SetPosition(j, a + d * u + off);
			}
			lr.startWidth = width;
			lr.endWidth = width * 0.6f;
			lr.startColor = c;
			lr.endColor = new Color(c.r, c.g, c.b, 0.6f);
			lr.enabled = lineMat != null;
			lineEnd[idx] = Time.time + life;
		}

		public void Exhaust(Vector3 pos, bool fire, float k)
		{
			if (fire)
			{
				Emit(glow, pos, Vector3.up * 1.2f, 0.14f, 0.45f, Fire, 1, 0.25f, 0.03f);
				if (Random.value < 0.4f)
				{
					Emit(spark, pos, Vector3.up * 2f, 0.025f, 0.7f, new Color(1f, 0.6f, 0.2f), 1, 0.8f);
				}
				Emit(smoke, pos + Vector3.up * 0.1f, Vector3.up * 0.6f, 0.25f, 1.1f, new Color(0.18f, 0.16f, 0.15f, 0.35f), 1, 0.15f);
			}
			else
			{
				Emit(smoke, pos, Vector3.up * 0.7f, 0.2f + 0.2f * k, 0.9f, new Color(0.75f, 0.73f, 0.7f, 0.25f + 0.25f * k), 1, 0.15f);
			}
		}

		// ------------------------------------------------------------------ efectos compuestos
		private void Shockwave(Vector3 from, Vector3 dir, float length, Color c, float k)
		{
			dir.y = 0f;
			if (dir.sqrMagnitude < 0.001f)
			{
				dir = Vector3.forward;
			}
			dir.Normalize();
			Vector3 g = new Vector3(from.x, 0.03f, from.z);
			Fx.I.Ring(g + Vector3.up * 0.1f, 1.6f * k, 0.3f, new Color(c.r, c.g, c.b, 0.6f));
			Fx.I.Dust(g, 1.3f * k);
			jobs.Add(new Job { kind = "onda", pos = g, fwd = dir, t0 = Time.time, dur = 0.28f, k = k * length });
			Emit(glow, g, Vector3.up * 0.5f, 0.6f * k, 0.25f, c, 4, 1.5f);
		}

		private void Fireball(Vector3 pos, Vector3 vel, float k)
		{
			Emit(glow, pos, vel * 0.2f, 0.45f * k, 0.12f, Fire, 2, 0.3f, 0.05f);
			Emit(glow, pos, vel * 0.05f, 0.25f * k, 0.3f, new Color(1f, 0.2f, 0.03f), 2, 0.6f, 0.08f);
			Emit(smoke, pos, Vector3.up * 0.4f, 0.22f * k, 0.6f, new Color(0.15f, 0.12f, 0.1f, 0.35f), 1, 0.2f, 0.05f);
		}

		private void FireBlast(Vector3 pos, Vector3 fwd, float k)
		{
			Burst(pos, Fire, k);
			Emit(glow, pos, fwd * 1.5f, 0.6f * k, 0.45f, new Color(1f, 0.35f, 0.05f), 16, 3f * k, 0.15f);
			Emit(smoke, pos, Vector3.up * 1f, 0.6f * k, 1.4f, new Color(0.12f, 0.1f, 0.09f, 0.5f), 8, 1.2f, 0.2f);
			Fx.I.Ring(pos, 1.6f * k, 0.22f, new Color(1f, 0.6f, 0.2f, 0.7f));
		}

		private void IceBurst(Vector3 pos, Vector3 fwd, float k)
		{
			Emit(shard, pos, fwd * 2f, 0.12f * k, 0.8f, Ice, 14, 4f * k, 0.12f);
			Emit(glow, pos, Vector3.zero, 0.55f * k, 0.25f, Ice, 4, 1.2f, 0.1f);
			Emit(smoke, pos, Vector3.down * 0.2f, 0.45f * k, 1.2f, new Color(0.85f, 0.95f, 1f, 0.3f), 6, 0.6f, 0.2f);
			Fx.I.Flash(pos, 0.8f * k, Ice);
		}

		private void Implosion(Vector3 pos, Color c, float k)
		{
			for (int i = 0; i < 18; i++)
			{
				Vector3 d = Random.onUnitSphere * 1.2f * k;
				Emit(glow, pos + d, -d * 4f, 0.18f * k, 0.25f, c, 1);
			}
			Fx.I.Ring(pos, 1.4f * k, 0.2f, new Color(c.r, c.g, c.b, 0.7f));
		}

		private Material GhostMat(Color c, Renderer src)
		{
			if (ghostMats.TryGetValue(c, out Material m) && m != null)
			{
				return m;
			}
			if (src == null || src.sharedMaterial == null)
			{
				return null;
			}
			m = new Material(src.sharedMaterial);
			m.name = "Exp_Holograma";
			if (m.HasProperty(BaseColorId))
			{
				m.SetColor(BaseColorId, new Color(c.r * 0.15f, c.g * 0.15f, c.b * 0.15f, 1f));
			}
			if (m.HasProperty("_BaseColor0"))
			{
				m.SetColor("_BaseColor0", new Color(c.r * 0.15f, c.g * 0.15f, c.b * 0.15f, 1f));
			}
			if (m.HasProperty(EmissiveId))
			{
				m.SetColor(EmissiveId, c * 30f);
			}
			ghostMats[c] = m;
			return m;
		}

		/// <summary>Copia holográfica estática de un robot en su pose actual.</summary>
		public void Snapshot(Fighter owner, Transform root, Color c, float life)
		{
			if (root == null)
			{
				return;
			}
			MeshRenderer[] rs = root.GetComponentsInChildren<MeshRenderer>();
			if (rs.Length == 0)
			{
				return;
			}
			Renderer plantilla = null;
			foreach (MeshRenderer r0 in rs)
			{
				if (r0 != null && r0.enabled && r0.sharedMaterial != null)
				{
					plantilla = r0;
					break;
				}
			}
			Material m = GhostMat(c, plantilla);
			if (m == null)
			{
				return;
			}
			Ghost g = new Ghost
			{
				root = new GameObject("Holograma"),
				t0 = Time.time,
				life = life,
				color = c,
				owner = owner
			};
			foreach (MeshRenderer r in rs)
			{
				if (r == null || !r.enabled || r.gameObject.name.StartsWith("Exp_Holo"))
				{
					continue;
				}
				MeshFilter mf = r.GetComponent<MeshFilter>();
				if (mf == null || mf.sharedMesh == null)
				{
					continue;
				}
				GameObject go = new GameObject("Exp_Holo");
				go.transform.SetParent(g.root.transform, worldPositionStays: false);
				go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
				go.transform.localScale = r.transform.lossyScale;
				go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
				MeshRenderer nr = go.AddComponent<MeshRenderer>();
				Material[] mats = new Material[Mathf.Max(1, mf.sharedMesh.subMeshCount)];
				for (int k = 0; k < mats.Length; k++)
				{
					mats[k] = m;
				}
				nr.sharedMaterials = mats;
				nr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
				g.renderers.Add(nr);
			}
			ghosts.Add(g);
			Emit(glow, root.position + Vector3.up * 1.1f, Vector3.zero, 1.2f, 0.2f, c, 2);
		}

		private void Freeze(Fighter victim, float dur)
		{
			if (victim == null || victim.Rig == null)
			{
				return;
			}
			foreach (Frozen f0 in frozen)
			{
				if (f0.victim == victim)
				{
					f0.until = Mathf.Max(f0.until, Time.time + dur);
					return;
				}
			}
			if (iceMat == null)
			{
				Renderer src = victim.GetComponentInChildren<MeshRenderer>();
				if (src != null && src.sharedMaterial != null)
				{
					iceMat = new Material(src.sharedMaterial);
					iceMat.name = "Exp_Hielo";
					if (iceMat.HasProperty(BaseColorId))
					{
						iceMat.SetColor(BaseColorId, new Color(0.7f, 0.9f, 1f, 1f));
					}
					if (iceMat.HasProperty("_BaseColor0"))
					{
						iceMat.SetColor("_BaseColor0", new Color(0.8f, 0.95f, 1f, 1f));
					}
					if (iceMat.HasProperty(EmissiveId))
					{
						iceMat.SetColor(EmissiveId, Ice * 6f);
					}
				}
			}
			Frozen fz = new Frozen
			{
				victim = victim,
				until = Time.time + dur
			};
			string[] bones = new string[9] { "Torso", "Pelvis", "Cabeza", "Brazo.L", "Brazo.R", "Antebrazo.L", "Antebrazo.R", "Pierna.L", "Pierna.R" };
			for (int i = 0; i < bones.Length; i++)
			{
				Transform b = victim.Rig.Bone(bones[i]);
				if (b == null)
				{
					continue;
				}
				int n = (i < 2) ? 3 : 2;
				for (int j = 0; j < n; j++)
				{
					GameObject c = GameObject.CreatePrimitive(PrimitiveType.Cube);
					Collider col = c.GetComponent<Collider>();
					if (col != null)
					{
						col.enabled = false;
						Destroy(col);
					}
					c.name = "Exp_Hielo";
					c.transform.SetParent(b, worldPositionStays: false);
					c.transform.localPosition = new Vector3(Random.Range(-0.12f, 0.12f), (i < 3) ? Random.Range(0f, 0.3f) : Random.Range(-0.3f, -0.05f), Random.Range(-0.1f, 0.12f));
					c.transform.localRotation = Random.rotation;
					float s = (i < 2) ? Random.Range(0.16f, 0.26f) : Random.Range(0.09f, 0.15f);
					c.transform.localScale = new Vector3(s, s * Random.Range(1.2f, 2f), s);
					MeshRenderer mr = c.GetComponent<MeshRenderer>();
					if (mr != null)
					{
						mr.sharedMaterial = iceMat;
					}
					fz.parts.Add(c);
				}
			}
			frozen.Add(fz);
			IceBurst(victim.Rig.Center, Vector3.up, 1f);
		}

		private void ClearFrozen(Frozen f)
		{
			foreach (GameObject p in f.parts)
			{
				if (p != null)
				{
					Destroy(p);
				}
			}
			f.parts.Clear();
		}

		private void Shatter(Fighter victim, float k)
		{
			for (int i = frozen.Count - 1; i >= 0; i--)
			{
				if (frozen[i].victim == victim)
				{
					foreach (GameObject p in frozen[i].parts)
					{
						if (p != null)
						{
							Emit(shard, p.transform.position, Random.onUnitSphere * 3f, 0.14f, 0.9f, Ice, 3, 2f);
						}
					}
					ClearFrozen(frozen[i]);
					frozen.RemoveAt(i);
				}
			}
			if (victim != null && victim.Rig != null)
			{
				IceBurst(victim.Rig.Center, Vector3.up, 1.6f * k);
			}
		}

		// ------------------------------------------------------------------ señales de súper
		private void PlayCue(SuperCueEvent e, Vector3 pos, Vector3 fwd, float k)
		{
			if (!built)
			{
				Build();
			}
			float now = Time.time;
			float dur = Mathf.Max(0.05f, e.cue.duracion);
			Fighter owner = e.owner;
			Transform anchor = e.anchor;
			switch (e.cue.nombre)
			{
			case "TitanGolpe":
				Burst(pos, Hydraulic, 0.9f * k);
				Fx.I.Steam(pos, -fwd, 0.6f);
				break;
			case "TitanCarga":
				jobs.Add(new Job { kind = "vapor", owner = owner, anchor = anchor, pos = pos, fwd = fwd, t0 = now, dur = dur, k = k });
				break;
			case "TitanSismo":
				Shockwave(pos, fwd, 3.2f, Hydraulic, 1.2f * k);
				Fx.I.Chips(new Vector3(pos.x, 0.05f, pos.z), Vector3.up, 1.2f * k, new Color(0.45f, 0.43f, 0.4f));
				Burst(new Vector3(pos.x, 0.2f, pos.z), Hydraulic, 1.2f * k);
				break;
			case "TitanExplosion":
				Burst(pos, Hydraulic, 1.8f * k);
				Fx.I.Star(pos, 1.6f, new Color(1f, 0.85f, 0.5f));
				Fx.I.Ring(pos, 3.2f * k, 0.3f, new Color(1f, 0.7f, 0.3f, 0.8f));
				Fx.I.Ring(pos, 2f * k, 0.22f, new Color(1f, 0.95f, 0.8f, 0.9f));
				Emit(glow, pos, Vector3.zero, 0.5f, 0.7f, Hydraulic, 40, 6f * k, 0.2f);
				Emit(smoke, pos, Vector3.up, 0.7f, 1.6f, new Color(0.2f, 0.18f, 0.16f, 0.45f), 12, 1.6f, 0.3f);
				break;
			case "VoltParpadeo":
				if (owner != null)
				{
					Snapshot(null, owner.transform, Electric, 0.22f);
				}
				for (int i = 0; i < 3; i++)
				{
					Bolt(new Vector3(pos.x, 0.02f, pos.z) + Random.insideUnitSphere * 0.3f, pos + Vector3.up * 0.8f + Random.insideUnitSphere * 0.4f, Electric, 0.06f, 0.12f);
				}
				Burst(pos, Electric, 0.8f);
				break;
			case "VoltChispazo":
				Burst(pos, Electric, 1f * k);
				for (int i2 = 0; i2 < 4; i2++)
				{
					Bolt(pos, pos + Random.onUnitSphere * 0.7f, Electric, 0.035f, 0.1f, 5);
				}
				break;
			case "VoltCarga":
				jobs.Add(new Job { kind = "chisporroteo", owner = owner, anchor = anchor, pos = pos, fwd = fwd, t0 = now, dur = dur, k = k });
				break;
			case "VoltDescargaFinal":
			{
				Vector3 src = pos - fwd * 1.3f;
				if (e.super != null && CombatDirector.Instance != null && CombatDirector.Instance.SuperAttacker != null && CombatDirector.Instance.SuperAttacker.Rig != null)
				{
					src = CombatDirector.Instance.SuperAttacker.Rig.Center + Vector3.up * 0.3f;
				}
				for (int i3 = 0; i3 < 6; i3++)
				{
					Bolt(src + Random.insideUnitSphere * 0.15f, pos + Random.insideUnitSphere * 0.25f, Electric, 0.12f, 0.25f, 10, 0.25f);
				}
				Burst(pos, Electric, 1.9f * k);
				Fx.I.Ring(pos, 3f * k, 0.3f, new Color(0.5f, 0.85f, 1f, 0.85f));
				break;
			}
			case "PyraxExplosionGolpe":
				FireBlast(pos, fwd, 0.9f * k);
				break;
			case "PyraxNucleo":
				jobs.Add(new Job { kind = "nucleo", owner = owner, anchor = anchor, pos = pos, fwd = fwd, t0 = now, dur = dur, k = k });
				break;
			case "PyraxOndaFuego":
				jobs.Add(new Job { kind = "ondafuego", owner = owner, anchor = anchor, pos = pos, fwd = fwd, t0 = now, dur = Mathf.Max(0.4f, dur), k = k });
				FireBlast(pos + fwd * 0.6f, fwd, 1.2f * k);
				break;
			case "FrostCongelar":
				Freeze(owner, dur);
				break;
			case "FrostGrieta":
				IceBurst(pos, -fwd, 0.9f * k);
				Fx.I.Flash(pos, 0.9f, Color.white);
				break;
			case "FrostCarga":
				jobs.Add(new Job { kind = "escarcha", owner = owner, anchor = anchor, pos = pos, fwd = fwd, t0 = now, dur = dur, k = k });
				break;
			case "FrostEstallido":
				Shatter(owner, k);
				Fx.I.Ring(pos, 3f * k, 0.3f, new Color(0.7f, 0.95f, 1f, 0.85f));
				Fx.I.Star(pos, 1.4f, Color.white);
				break;
			case "SpectreEco":
				if (owner != null)
				{
					Snapshot(owner, owner.transform, Phantom, Mathf.Max(0.4f, dur));
				}
				else if (anchor != null)
				{
					Transform r = anchor.root;
					Snapshot(null, r, Phantom, 0.5f);
				}
				break;
			case "SpectreCorte":
			{
				Vector3 side = Vector3.Cross(fwd, Vector3.up);
				Bolt(pos - side * 0.6f + Vector3.up * 0.4f, pos + side * 0.6f - Vector3.up * 0.3f, Phantom, 0.08f, 0.14f, 3, 0.02f);
				Burst(pos, Phantom, 0.9f * k);
				break;
			}
			case "SpectreConvergencia":
				foreach (Ghost g in ghosts)
				{
					if (!g.converge)
					{
						g.converge = true;
						g.convergeAt = now;
						g.target = pos;
						g.life = Mathf.Min(g.life, now - g.t0 + 0.22f);
					}
				}
				Implosion(pos, Phantom, 1.2f);
				break;
			case "SpectreFinal":
				Burst(pos, Phantom, 1.8f * k);
				Fx.I.Ring(pos, 3f * k, 0.28f, new Color(0.75f, 0.45f, 1f, 0.85f));
				Emit(glow, pos, Vector3.up * 2f, 0.4f, 0.6f, Phantom, 30, 4f, 0.2f);
				break;
			case "GravitasEsfera":
				jobs.Add(new Job { kind = "esfera", owner = owner, anchor = anchor, pos = pos, fwd = fwd, t0 = now, dur = dur, k = k });
				break;
			case "GravitasPulso":
				Implosion(pos, Gravity, 1f * k);
				Fx.I.Flash(pos, 0.6f, Gravity);
				break;
			case "GravitasCarga":
				jobs.Add(new Job { kind = "masa", owner = owner, anchor = anchor, pos = pos, fwd = fwd, t0 = now, dur = dur, k = k });
				break;
			case "GravitasLiberacion":
				Burst(pos, Gravity, 2f * k);
				Fx.I.Ring(pos, 3.4f * k, 0.32f, new Color(0.7f, 0.4f, 1f, 0.85f));
				Fx.I.Ring(pos, 2f * k, 0.22f, new Color(0.95f, 0.85f, 1f, 0.9f));
				Emit(glow, pos, Vector3.zero, 0.45f, 0.7f, Gravity, 40, 7f * k, 0.25f);
				break;
			case "GravitasProyectil":
				shots.Add(new Shot { kind = "sphere", owner = owner, from = pos, to = pos + fwd * 1.8f, t0 = now, travel = dur });
				break;
			}
		}

		// ------------------------------------------------------------------ especiales en combate
		private void Bind(CombatDirector d)
		{
			Unbind();
			bound = d;
			if (bound != null)
			{
				bound.MoveStarted += OnMoveStarted;
				bound.MoveActive += OnMoveActive;
				bound.HitResolved += OnHit;
				bound.SuperSequenceEnded += OnSuperEnded;
			}
		}

		private void Unbind()
		{
			if ((object)bound != null)
			{
				bound.MoveStarted -= OnMoveStarted;
				bound.MoveActive -= OnMoveActive;
				bound.HitResolved -= OnHit;
				bound.SuperSequenceEnded -= OnSuperEnded;
				bound = null;
			}
		}

		private static Vector3 Local(Fighter f, Vector3 p)
		{
			return f.Position + Quaternion.Euler(0f, f.Yaw, 0f) * p;
		}

		private void OnMoveStarted(Fighter f, MoveData m)
		{
			if (f == null || m == null || !moveFx.TryGetValue(m.id, out MoveFx fx))
			{
				return;
			}
			float now = Time.time;
			switch (fx.kind)
			{
			case "fireball":
			case "iceshot":
			case "well":
			case "quake":
			case "bolt":
			{
				Vector3 to = Local(f, fx.hit + new Vector3(0f, 0f, m.avance));
				Transform hand = (f.Rig != null) ? f.Rig.Bone(m.hueso) : null;
				Vector3 from = (hand != null) ? hand.position : (f.Position + Vector3.up * 1.4f);
				shots.Add(new Shot
				{
					kind = fx.kind,
					owner = f,
					from = from,
					to = to,
					t0 = now + Mathf.Max(0f, m.anticipacion - fx.travel),
					travel = fx.travel
				});
				break;
			}
			case "blink":
			{
				Snapshot(f, f.transform, Phantom, 0.35f);
				ExpansionArmor armor = f.GetComponent<ExpansionArmor>();
				if (armor != null)
				{
					armor.SetHidden(value: true);
					vanish.Add(new KeyValuePair<ExpansionArmor, float>(armor, now + Mathf.Max(0.05f, m.anticipacion - 0.02f)));
				}
				break;
			}
			}
		}

		private void OnMoveActive(Fighter f, MoveData m)
		{
			if (f == null || m == null || !moveFx.TryGetValue(m.id, out MoveFx fx))
			{
				return;
			}
			Vector3 hb = f.HitboxCenter;
			switch (fx.kind)
			{
			case "arc":
				Emit(glow, hb, Vector3.zero, 0.3f, 0.25f, Electric, 6, 0.6f, 0.1f);
				break;
			case "ember":
				Emit(glow, hb, f.Forward * 2f, 0.28f, 0.25f, Fire, 6, 0.8f, 0.06f);
				break;
			case "phase":
				Emit(glow, hb, Vector3.zero, 0.25f, 0.3f, Phantom, 4, 0.5f, 0.08f);
				break;
			case "steam":
				Fx.I.Steam(hb, -f.Forward, 0.35f);
				break;
			case "slam":
				Shockwave(new Vector3(hb.x, 0f, hb.z), f.Forward, 1f, Hydraulic, 0.7f);
				break;
			case "blink":
				Emit(glow, hb, Vector3.zero, 0.9f, 0.18f, Phantom, 3);
				break;
			}
		}

		private void OnHit(HitEvent e)
		{
			if (e.attacker == null || e.move == null || e.super || !moveFx.TryGetValue(e.move.id, out MoveFx fx))
			{
				return;
			}
			bool hit = e.outcome == HitOutcome.Impacto;
			bool blk = e.outcome == HitOutcome.Bloqueo;
			if (!hit && !blk)
			{
				return;
			}
			float k = hit ? 1f : 0.55f;
			Vector3 p = e.point;
			Vector3 dir = (e.direction.sqrMagnitude > 0.0001f) ? e.direction.normalized : e.attacker.Forward;
			switch (fx.kind)
			{
			case "zap":
			case "arc":
			case "bolt":
				Burst(p, Electric, 0.8f * k);
				Bolt(p, p + Random.onUnitSphere * 0.5f, Electric, 0.035f, 0.1f, 5);
				Bolt(p, p + Random.onUnitSphere * 0.5f, Electric, 0.035f, 0.1f, 5);
				break;
			case "ember":
			case "fireball":
				FireBlast(p, dir, 0.6f * k);
				break;
			case "blast":
				FireBlast(p, dir, 1.05f * k);
				break;
			case "chip":
				IceBurst(p, dir, 0.6f * k);
				break;
			case "iceshot":
				IceBurst(p, dir, 1f * k);
				if (hit)
				{
					Freeze(e.defender, 0.75f);
				}
				break;
			case "phase":
			case "blink":
				Burst(p, Phantom, 0.7f * k);
				break;
			case "ripple":
				Implosion(p, Gravity, 0.7f * k);
				break;
			case "well":
				Implosion(p, Gravity, 1.2f * k);
				if (hit && e.defender != null && fx.pull > 0f)
				{
					pulls.Add(new Pull { attacker = e.attacker, victim = e.defender, t0 = Time.time, dur = 0.32f, meters = fx.pull });
				}
				break;
			case "steam":
				Burst(p, Hydraulic, 0.6f * k);
				Fx.I.Steam(p, -dir, 0.4f);
				break;
			case "slam":
			case "quake":
				Burst(p, Hydraulic, 1.1f * k);
				break;
			}
		}

		private void OnSuperEnded(Fighter atk, Fighter vic, SuperData sd, bool ko)
		{
			for (int i = frozen.Count - 1; i >= 0; i--)
			{
				if (frozen[i].victim == vic)
				{
					ClearFrozen(frozen[i]);
					frozen.RemoveAt(i);
				}
			}
		}

		// ------------------------------------------------------------------ bucle
		private void Update()
		{
			CombatDirector d = CombatDirector.Instance;
			if (d != bound)
			{
				Bind(d);
			}
			float now = Time.time;
			float dt = Time.deltaTime;
			for (int i = 0; i < lines.Count; i++)
			{
				if (lines[i].enabled && now >= lineEnd[i])
				{
					lines[i].enabled = false;
				}
			}
			for (int j = jobs.Count - 1; j >= 0; j--)
			{
				Job jb = jobs[j];
				float u = (now - jb.t0) / Mathf.Max(0.01f, jb.dur);
				if (u >= 1f)
				{
					jobs.RemoveAt(j);
					continue;
				}
				Vector3 p = (jb.anchor != null) ? jb.anchor.position : jb.pos;
				RunJob(ref jb, p, u, dt);
				jobs[j] = jb;
			}
			for (int s = shots.Count - 1; s >= 0; s--)
			{
				Shot sh = shots[s];
				if (now < sh.t0)
				{
					if (sh.owner != null && sh.owner.Move == null)
					{
						shots.RemoveAt(s);
					}
					continue;
				}
				float u2 = Mathf.Clamp01((now - sh.t0) / Mathf.Max(0.01f, sh.travel));
				if (sh.owner != null && sh.owner.Rig != null && sh.kind != "quake" && u2 < 0.05f && sh.owner.Move != null)
				{
					Transform hb = sh.owner.Rig.Bone(sh.owner.Move.hueso);
					if (hb != null)
					{
						sh.from = hb.position;
					}
				}
				Vector3 pos = Vector3.Lerp(sh.from, sh.to, u2);
				Vector3 vel = (sh.to - sh.from) / Mathf.Max(0.01f, sh.travel);
				switch (sh.kind)
				{
				case "fireball":
					Fireball(pos, vel, 1f);
					break;
				case "iceshot":
					Emit(shard, pos, vel * 0.1f, 0.12f, 0.25f, Ice, 2, 0.3f, 0.04f);
					Emit(glow, pos, Vector3.zero, 0.35f, 0.1f, Ice, 1);
					break;
				case "well":
				case "sphere":
					Emit(glow, pos, Vector3.zero, 0.5f, 0.12f, Gravity, 1);
					Emit(glow, pos + Random.onUnitSphere * 0.3f, Vector3.zero, 0.12f, 0.25f, new Color(0.9f, 0.8f, 1f), 2);
					break;
				case "quake":
				{
					Vector3 g = new Vector3(pos.x, 0.03f, pos.z);
					Fx.I.Dust(g, 0.5f);
					Emit(glow, g, Vector3.up * 1.5f, 0.35f, 0.25f, Hydraulic, 2, 0.6f);
					Emit(shard, g, Vector3.up * 3f, 0.08f, 0.8f, new Color(0.45f, 0.42f, 0.38f), 2, 1.2f);
					break;
				}
				case "bolt":
					if (u2 <= 0.34f)
					{
						Bolt(sh.from, sh.to, Electric, 0.09f, 0.14f, 10, 0.22f);
						Bolt(sh.from, sh.to, new Color(0.8f, 0.95f, 1f), 0.04f, 0.1f, 10, 0.28f);
					}
					break;
				}
				if (u2 >= 1f)
				{
					switch (sh.kind)
					{
					case "fireball":
						FireBlast(sh.to, vel.normalized, 0.7f);
						break;
					case "iceshot":
						IceBurst(sh.to, vel.normalized, 0.6f);
						break;
					case "well":
					case "sphere":
						Implosion(sh.to, Gravity, 1f);
						break;
					case "quake":
						Shockwave(sh.to, vel, 1f, Hydraulic, 0.8f);
						break;
					case "bolt":
						Burst(sh.to, Electric, 0.9f);
						break;
					}
					shots.RemoveAt(s);
				}
				else
				{
					shots[s] = sh;
				}
			}
			for (int v = vanish.Count - 1; v >= 0; v--)
			{
				if (vanish[v].Key == null)
				{
					vanish.RemoveAt(v);
				}
				else if (now >= vanish[v].Value)
				{
					vanish[v].Key.SetHidden(value: false);
					Emit(glow, vanish[v].Key.transform.position + Vector3.up * 1.1f, Vector3.zero, 1.3f, 0.2f, Phantom, 3);
					vanish.RemoveAt(v);
				}
			}
			for (int pI = pulls.Count - 1; pI >= 0; pI--)
			{
				Pull pl = pulls[pI];
				if (pl.attacker == null || pl.victim == null || pl.victim.IsKO)
				{
					pulls.RemoveAt(pI);
					continue;
				}
				float u3 = Mathf.Clamp01((now - pl.t0) / pl.dur);
				float target = pl.meters * (1f - (1f - u3) * (1f - u3));
				float step = target - pl.done;
				Vector3 to = pl.attacker.Position - pl.victim.Position;
				to.y = 0f;
				float dist = to.magnitude;
				float minGap = Mathf.Max(1f, ((pl.attacker.data != null) ? pl.attacker.data.radioCuerpo : 0.5f) + ((pl.victim.data != null) ? pl.victim.data.radioCuerpo : 0.5f)) + 0.12f;
				if (dist > minGap && step > 0f)
				{
					float mv = Mathf.Min(step, dist - minGap);
					pl.victim.SetPosition(pl.victim.Position + to / dist * mv);
					Emit(glow, pl.victim.Position + Vector3.up * 1.1f, Vector3.zero, 0.2f, 0.2f, Gravity, 2, 0.6f, 0.4f);
				}
				pl.done = target;
				if (u3 >= 1f)
				{
					pulls.RemoveAt(pI);
				}
				else
				{
					pulls[pI] = pl;
				}
			}
			for (int gI = ghosts.Count - 1; gI >= 0; gI--)
			{
				Ghost g = ghosts[gI];
				float age = now - g.t0;
				if (g.root == null || age >= g.life)
				{
					if (g.root != null)
					{
						Destroy(g.root);
					}
					ghosts.RemoveAt(gI);
					continue;
				}
				if (g.converge)
				{
					Vector3 cur = g.root.transform.position;
					Vector3 center = cur;
					if (g.renderers.Count > 0 && g.renderers[0] != null)
					{
						center = g.renderers[0].transform.position;
					}
					Vector3 delta = g.target - center;
					delta.y = 0f;
					g.root.transform.position = cur + delta * Mathf.Clamp01(dt * 9f);
				}
				bool on = age > g.life - 0.12f ? (Mathf.Repeat(age * 40f, 1f) > 0.5f) : (Mathf.PerlinNoise(age * 14f, gI) > 0.18f);
				if (g.root.activeSelf != on)
				{
					g.root.SetActive(on);
				}
			}
			for (int fI = frozen.Count - 1; fI >= 0; fI--)
			{
				if (frozen[fI].victim == null || now >= frozen[fI].until)
				{
					if (frozen[fI].victim != null)
					{
						foreach (GameObject part in frozen[fI].parts)
						{
							if (part != null)
							{
								Emit(shard, part.transform.position, Vector3.down, 0.1f, 0.6f, Ice, 1, 1f);
							}
						}
					}
					ClearFrozen(frozen[fI]);
					frozen.RemoveAt(fI);
				}
			}
		}

		private void RunJob(ref Job jb, Vector3 p, float u, float dt)
		{
			jb.acc += dt;
			switch (jb.kind)
			{
			case "onda":
			{
				Vector3 at = jb.pos + jb.fwd * (jb.k * u);
				if (jb.acc >= 0.03f)
				{
					jb.acc = 0f;
					Fx.I.Dust(at, 0.6f);
					Emit(glow, at, Vector3.up * 1.2f, 0.4f, 0.22f, Hydraulic, 2, 0.5f);
					Emit(shard, at, Vector3.up * 3.5f, 0.07f, 0.9f, new Color(0.45f, 0.42f, 0.38f), 3, 1.4f);
				}
				break;
			}
			case "vapor":
				if (jb.acc >= 0.05f)
				{
					jb.acc = 0f;
					Fx.I.Steam(p + Vector3.up * 0.4f + Random.insideUnitSphere * 0.2f, Vector3.up + Random.insideUnitSphere * 0.5f, 0.35f);
					Emit(glow, p + Random.insideUnitSphere * 0.4f, Vector3.zero, 0.2f, 0.2f, Hydraulic, 2);
				}
				break;
			case "chisporroteo":
				if (jb.acc >= 0.035f)
				{
					jb.acc = 0f;
					Bolt(p + Random.insideUnitSphere * 0.35f, p + Random.insideUnitSphere * 0.6f, Electric, 0.03f, 0.06f, 4);
					Emit(spark, p, Vector3.zero, 0.04f, 0.3f, Electric, 2, 3f, 0.2f);
				}
				break;
			case "nucleo":
				if (jb.acc >= 0.03f)
				{
					jb.acc = 0f;
					for (int i = 0; i < 3; i++)
					{
						Vector3 d = Random.onUnitSphere * 1.1f;
						Emit(glow, p + d, -d * 3f, 0.2f, 0.3f, Fire, 1);
					}
					Emit(glow, p, Vector3.zero, 0.5f + u, 0.1f, Fire, 1);
				}
				break;
			case "ondafuego":
			{
				float reach = 0.4f + 3.6f * u;
				for (int i2 = 0; i2 < 6; i2++)
				{
					Vector3 side = Vector3.Cross(jb.fwd, Vector3.up) * Random.Range(-0.4f - u, 0.4f + u);
					Vector3 at2 = p + jb.fwd * reach + side + Vector3.up * Random.Range(-0.6f, 0.6f) * (0.4f + u);
					Emit(glow, at2, jb.fwd * 4f, 0.5f * jb.k, 0.3f, (Random.value < 0.5f) ? Fire : new Color(1f, 0.25f, 0.04f), 1, 1f);
				}
				if (jb.acc >= 0.05f)
				{
					jb.acc = 0f;
					Emit(smoke, p + jb.fwd * reach, Vector3.up * 1.2f, 0.6f, 1.3f, new Color(0.12f, 0.1f, 0.09f, 0.4f), 2, 1f, 0.4f);
				}
				break;
			}
			case "escarcha":
				if (jb.acc >= 0.03f)
				{
					jb.acc = 0f;
					for (int i3 = 0; i3 < 2; i3++)
					{
						Vector3 d2 = Random.onUnitSphere * 0.9f;
						Emit(glow, p + d2, -d2 * 2.5f, 0.15f, 0.35f, Ice, 1);
					}
					Emit(smoke, p + Vector3.down * 0.6f, Vector3.zero, 0.4f, 1f, new Color(0.85f, 0.95f, 1f, 0.2f), 1, 0.3f, 0.3f);
				}
				break;
			case "esfera":
				if (jb.acc >= 0.02f)
				{
					jb.acc = 0f;
					float ang = Time.time * 7f;
					for (int i4 = 0; i4 < 3; i4++)
					{
						float a = ang + (float)i4 * 2.094f;
						Vector3 orbit = new Vector3(Mathf.Cos(a), Mathf.Sin(a * 0.7f) * 0.6f, Mathf.Sin(a)) * 0.95f;
						Vector3 tang = Vector3.Cross(orbit.normalized, Vector3.up) * 5f;
						Emit(glow, p + orbit, tang, 0.16f, 0.3f, Gravity, 1);
					}
					Emit(glow, p, Vector3.zero, 2.2f, 0.06f, new Color(0.25f, 0.1f, 0.45f, 0.5f), 1);
					if (Random.value < 0.15f)
					{
						Fx.I.Ring(p, 2f, 0.25f, new Color(0.6f, 0.35f, 1f, 0.5f));
					}
				}
				break;
			case "masa":
				if (jb.acc >= 0.03f)
				{
					jb.acc = 0f;
					for (int i5 = 0; i5 < 2; i5++)
					{
						Vector3 d3 = Random.onUnitSphere * 1.2f;
						Emit(glow, p + d3, -d3 * 4f, 0.18f, 0.28f, Gravity, 1);
					}
				}
				break;
			}
		}
	}
}
