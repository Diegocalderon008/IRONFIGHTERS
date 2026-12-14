using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TurnoDeNoche
{
	public sealed class HitboxView : MonoBehaviour
	{
		private sealed class Capsule
		{
			public Transform bone;

			public Transform view;

			public MeshRenderer renderer;

			public Vector3 a;

			public Vector3 b;

			public float r;

			public int fighter;

			public int zone;

			public string boneName;

			public float flash;

			public bool flashBlock;
		}

		private static readonly Color HurtColor = new Color(0.15f, 0.45f, 1f, 1f);

		private static readonly Color FlashHit = new Color(1f, 0.55f, 0.15f, 1f);

		private static readonly Color FlashBlock = new Color(0.75f, 0.9f, 1f, 1f);

		private static readonly int ColorId = Shader.PropertyToID("_Color");

		private const float FlashTime = 0.3f;

		private Fighter[] fighters;

		private readonly List<Capsule> capsules = new List<Capsule>();

		private readonly Transform[] spheres = new Transform[2];

		private readonly MeshRenderer[] sphereRenderers = new MeshRenderer[2];

		private readonly MaterialPropertyBlock[] blocks = new MaterialPropertyBlock[2]
		{
			new MaterialPropertyBlock(),
			new MaterialPropertyBlock()
		};

		private readonly MaterialPropertyBlock capsuleBlock = new MaterialPropertyBlock();

		private readonly Dictionary<long, Mesh> capsuleMeshes = new Dictionary<long, Mesh>();

		private Material hurtMat;

		private Material hitMat;

		private Mesh sphereMesh;

		private bool visible;

		private bool built;

		private int flashing;

		private CombatDirector director;

		public bool Visible
		{
			get
			{
				return visible;
			}
			set
			{
				SettingsStore.Data.zonasImpacto = value;
				Show(value);
			}
		}

		public void Init(Fighter[] fs)
		{
			fighters = fs;
			Show(SettingsStore.Data.zonasImpacto && Session.Mode == MatchMode.Entrenamiento);
		}

		private void Show(bool on)
		{
			visible = on;
			if (on)
			{
				Build();
			}
			if (!built)
			{
				return;
			}
			for (int i = 0; i < capsules.Count; i++)
			{
				if (capsules[i].view != null)
				{
					capsules[i].view.gameObject.SetActive(on);
				}
			}
			for (int j = 0; j < spheres.Length; j++)
			{
				if (spheres[j] != null)
				{
					spheres[j].gameObject.SetActive(value: false);
				}
			}
		}

		private Material MakeMaterial(string name, Color color, float intensity)
		{
			Material material = Resources.Load<Material>("FX/Mat_Zonas");
			Material material2;
			if (material != null)
			{
				material2 = new Material(material);
			}
			else
			{
				Shader shader = Shader.Find("TurnoDeNoche/ParticulaAditiva");
				if (shader == null)
				{
					return null;
				}
				material2 = new Material(shader);
				material2.SetTexture("_MainTex", Texture2D.whiteTexture);
			}
			material2.name = name;
			material2.SetColor(ColorId, color);
			material2.SetFloat("_Intensidad", intensity);
			return material2;
		}

		private Mesh CapsuleMesh(float radius, float length)
		{
			long key = ((long)Mathf.RoundToInt(radius * 1000f) << 32) | (uint)Mathf.RoundToInt(length * 1000f);
			if (capsuleMeshes.TryGetValue(key, out var value) && value != null)
			{
				return value;
			}
			value = MeshUtil.Capsule(radius, length, 12, 5);
			capsuleMeshes[key] = value;
			return value;
		}

		private void Build()
		{
			if (built || fighters == null)
			{
				return;
			}
			built = true;
			hurtMat = MakeMaterial("ZonaRecibe", HurtColor, 3f);
			hitMat = MakeMaterial("ZonaGolpea", Color.white, 9f);
			sphereMesh = MeshUtil.Sphere(1f, 14, 10);
			for (int i = 0; i < fighters.Length; i++)
			{
				Fighter fighter = fighters[i];
				if (fighter == null || fighter.data == null || fighter.data.zonas == null || fighter.Rig == null)
				{
					continue;
				}
				for (int j = 0; j < fighter.data.zonas.Length; j++)
				{
					HurtboxSpec hurtboxSpec = fighter.data.zonas[j];
					Transform transform = fighter.Rig.Bone(hurtboxSpec.hueso);
					if (!(transform == null))
					{
						GameObject gameObject = new GameObject("Zona_" + hurtboxSpec.pieza);
						gameObject.transform.SetParent(transform, worldPositionStays: false);
						gameObject.AddComponent<MeshFilter>().sharedMesh = CapsuleMesh(hurtboxSpec.radio, Vector3.Distance(hurtboxSpec.desde, hurtboxSpec.hasta));
						MeshRenderer meshRenderer = gameObject.AddComponent<MeshRenderer>();
						meshRenderer.sharedMaterial = hurtMat;
						meshRenderer.shadowCastingMode = ShadowCastingMode.Off;
						meshRenderer.receiveShadows = false;
						meshRenderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
						Vector3 vector = hurtboxSpec.hasta - hurtboxSpec.desde;
						gameObject.transform.localPosition = (hurtboxSpec.desde + hurtboxSpec.hasta) * 0.5f;
						gameObject.transform.localRotation = ((vector.sqrMagnitude > 1E-06f) ? Quaternion.FromToRotation(Vector3.up, vector.normalized) : Quaternion.identity);
						capsules.Add(new Capsule
						{
							bone = transform,
							view = gameObject.transform,
							renderer = meshRenderer,
							a = hurtboxSpec.desde,
							b = hurtboxSpec.hasta,
							r = hurtboxSpec.radio,
							fighter = i,
							zone = j,
							boneName = hurtboxSpec.hueso
						});
					}
				}
			}
			for (int k = 0; k < 2; k++)
			{
				GameObject gameObject2 = new GameObject("GolpeActivo" + k);
				gameObject2.transform.SetParent(base.transform, worldPositionStays: false);
				gameObject2.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
				MeshRenderer meshRenderer2 = gameObject2.AddComponent<MeshRenderer>();
				meshRenderer2.sharedMaterial = hitMat;
				meshRenderer2.shadowCastingMode = ShadowCastingMode.Off;
				meshRenderer2.receiveShadows = false;
				meshRenderer2.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
				spheres[k] = gameObject2.transform;
				sphereRenderers[k] = meshRenderer2;
				gameObject2.SetActive(value: false);
			}
			director = CombatDirector.Instance;
			if (director != null)
			{
				director.HitResolved += OnHit;
			}
		}

		private void OnDestroy()
		{
			if ((object)director != null)
			{
				director.HitResolved -= OnHit;
			}
			director = null;
			for (int i = 0; i < capsules.Count; i++)
			{
				if (capsules[i].view != null)
				{
					Object.Destroy(capsules[i].view.gameObject);
				}
			}
			capsules.Clear();
			foreach (KeyValuePair<long, Mesh> capsuleMesh in capsuleMeshes)
			{
				if (capsuleMesh.Value != null)
				{
					Object.Destroy(capsuleMesh.Value);
				}
			}
			capsuleMeshes.Clear();
			if (sphereMesh != null)
			{
				Object.Destroy(sphereMesh);
			}
			if (hurtMat != null)
			{
				Object.Destroy(hurtMat);
			}
			if (hitMat != null)
			{
				Object.Destroy(hitMat);
			}
			sphereMesh = null;
			hurtMat = (hitMat = null);
		}

		private void OnHit(HitEvent e)
		{
			if (!visible || fighters == null || e.defender == null)
			{
				return;
			}
			int num = -1;
			for (int i = 0; i < fighters.Length; i++)
			{
				if (fighters[i] == e.defender)
				{
					num = i;
					break;
				}
			}
			if (num < 0)
			{
				return;
			}
			for (int j = 0; j < capsules.Count; j++)
			{
				Capsule capsule = capsules[j];
				if (capsule.fighter != num)
				{
					continue;
				}
				bool num2;
				if (e.zone < 0)
				{
					if (string.IsNullOrEmpty(e.bone))
					{
						continue;
					}
					num2 = capsule.boneName == e.bone;
				}
				else
				{
					num2 = capsule.zone == e.zone;
				}
				if (num2)
				{
					if (capsule.flash <= 0f)
					{
						flashing++;
					}
					capsule.flash = 0.3f;
					capsule.flashBlock = e.outcome == HitOutcome.Bloqueo;
				}
			}
		}

		private void LateUpdate()
		{
			if (!visible || !built || fighters == null)
			{
				return;
			}
			for (int i = 0; i < 2 && i < fighters.Length; i++)
			{
				Fighter fighter = fighters[i];
				Transform transform = spheres[i];
				if (!(transform == null))
				{
					bool flag = fighter != null && fighter.Move != null && fighter.State == FighterState.Ataque;
					if (transform.gameObject.activeSelf != flag)
					{
						transform.gameObject.SetActive(flag);
					}
					if (flag)
					{
						transform.position = fighter.HitboxCenter;
						transform.localScale = Vector3.one * (fighter.Move.radio * 2f);
						Color value = (fighter.InStartup ? new Color(1f, 0.6f, 0.1f) : (fighter.InActive ? new Color(1f, 0.12f, 0.05f) : new Color(0.35f, 0.35f, 0.35f)));
						MeshRenderer obj = sphereRenderers[i];
						obj.GetPropertyBlock(blocks[i]);
						blocks[i].SetColor(ColorId, value);
						obj.SetPropertyBlock(blocks[i]);
					}
				}
			}
			if (flashing <= 0)
			{
				return;
			}
			float unscaledDeltaTime = Time.unscaledDeltaTime;
			flashing = 0;
			for (int j = 0; j < capsules.Count; j++)
			{
				Capsule capsule = capsules[j];
				if (!(capsule.flash <= 0f) && !(capsule.renderer == null))
				{
					capsule.flash -= unscaledDeltaTime;
					if (capsule.flash <= 0f)
					{
						capsule.flash = 0f;
						capsule.renderer.SetPropertyBlock(null);
						continue;
					}
					flashing++;
					float num = capsule.flash / 0.3f;
					capsuleBlock.Clear();
					capsuleBlock.SetColor(ColorId, Color.Lerp(HurtColor, capsule.flashBlock ? FlashBlock : FlashHit, num * num) * (1f + 2f * num));
					capsule.renderer.SetPropertyBlock(capsuleBlock);
				}
			}
		}
	}
}
