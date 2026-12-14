using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnoDeNoche
{
	[DisallowMultipleComponent]
	public sealed class DamageVisuals : MonoBehaviour
	{
		public ArmorPart[] piezas = Array.Empty<ArmorPart>();

		public Color colorQuemado = new Color(0.08f, 0.07f, 0.06f, 1f);

		[Range(0f, 15f)]
		public float abolladuraMaxima = 9f;

		[Tooltip("Empuje transitorio de la chapa golpeada (metros) para golpes ligeros y pesados.")]
		public float empujeLigero = 0.03f;

		[Tooltip("Empuje transitorio de la chapa golpeada (metros) para golpes ligeros y pesados.")]
		public float empujePesado = 0.05f;

		[Tooltip("Frecuencia del rebote de la chapa (Hz).")]
		public float frecuenciaRebote = 12f;

		[Tooltip("Destello caliente al recibir el golpe: duración (s) y luminancia máxima (nits).")]
		public float duracionDestello = 0.11f;

		public float nitsDestello = 36f;

		public Color colorDestello = new Color(1f, 0.52f, 0.22f, 1f);

		private static readonly int BaseColor0Id = Shader.PropertyToID("_BaseColor0");

		private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

		private static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");

		private const float PushDecay = 0.075f;

		private readonly Dictionary<string, ArmorPart> map = new Dictionary<string, ArmorPart>();

		private MaterialPropertyBlock mpb;

		private readonly Dictionary<Renderer, Color[]> baseColors = new Dictionary<Renderer, Color[]>();

		private int activeEffects;

		public float TotalDamage
		{
			get
			{
				float num = 0f;
				int num2 = 0;
				ArmorPart[] array = piezas;
				foreach (ArmorPart armorPart in array)
				{
					if (armorPart != null)
					{
						num += armorPart.damage;
						num2++;
					}
				}
				if (num2 <= 0)
				{
					return 0f;
				}
				return num / (float)num2;
			}
		}

		public event Action<ArmorPart, Vector3> PartDetached;

		private void Awake()
		{
			mpb = new MaterialPropertyBlock();
			if (piezas == null)
			{
				piezas = Array.Empty<ArmorPart>();
			}
			RobotRig component = GetComponent<RobotRig>();
			HashSet<Renderer> hashSet = new HashSet<Renderer>();
			if (component != null)
			{
				if (component.lucesEmisivas != null)
				{
					Renderer[] lucesEmisivas = component.lucesEmisivas;
					foreach (Renderer renderer in lucesEmisivas)
					{
						if (renderer != null)
						{
							hashSet.Add(renderer);
						}
					}
				}
				if (component.lucesArticulacion != null)
				{
					Renderer[] lucesEmisivas = component.lucesArticulacion;
					foreach (Renderer renderer2 in lucesEmisivas)
					{
						if (renderer2 != null)
						{
							hashSet.Add(renderer2);
						}
					}
				}
			}
			List<Renderer> list = new List<Renderer>();
			List<Renderer> list2 = new List<Renderer>();
			ArmorPart[] array = piezas;
			foreach (ArmorPart armorPart in array)
			{
				if (armorPart == null || armorPart.placas == null)
				{
					continue;
				}
				if (!string.IsNullOrEmpty(armorPart.nombre))
				{
					map[armorPart.nombre] = armorPart;
				}
				int num = armorPart.placas.Length;
				armorPart.basePos = new Vector3[num];
				armorPart.baseRot = new Quaternion[num];
				armorPart.baseParent = new Transform[num];
				armorPart.dentPos = new Vector3[num];
				list.Clear();
				for (int j = 0; j < num; j++)
				{
					if (armorPart.placas[j] == null)
					{
						continue;
					}
					armorPart.basePos[j] = armorPart.placas[j].localPosition;
					armorPart.dentPos[j] = armorPart.basePos[j];
					armorPart.baseRot[j] = armorPart.placas[j].localRotation;
					armorPart.baseParent[j] = armorPart.placas[j].parent;
					if (armorPart.desprendible)
					{
						PrepareDetachPhysics(armorPart.placas[j]);
					}
					list2.Clear();
					armorPart.placas[j].GetComponentsInChildren(includeInactive: true, list2);
					foreach (Renderer item in list2)
					{
						if (item != null && !hashSet.Contains(item) && !list.Contains(item))
						{
							list.Add(item);
						}
					}
				}
				armorPart.renderers = list.ToArray();
				armorPart.baseEmissive = new Color[armorPart.renderers.Length];
				armorPart.dentAxis = UnityEngine.Random.onUnitSphere;
				armorPart.pushTime = (armorPart.flashTime = -1f);
				for (int k = 0; k < armorPart.renderers.Length; k++)
				{
					Renderer renderer3 = armorPart.renderers[k];
					Material sharedMaterial = renderer3.sharedMaterial;
					armorPart.baseEmissive[k] = ((sharedMaterial != null && sharedMaterial.HasProperty(EmissiveColorId)) ? sharedMaterial.GetColor(EmissiveColorId) : Color.black);
					if (!baseColors.ContainsKey(renderer3))
					{
						Material[] sharedMaterials = renderer3.sharedMaterials;
						Color[] array2 = new Color[sharedMaterials.Length];
						for (int l = 0; l < sharedMaterials.Length; l++)
						{
							Material material = sharedMaterials[l];
							array2[l] = ((material == null) ? Color.white : (material.HasProperty(BaseColor0Id) ? material.GetColor(BaseColor0Id) : (material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.white)));
						}
						baseColors[renderer3] = array2;
					}
				}
			}
		}

		private void OnDestroy()
		{
			if (piezas == null)
			{
				return;
			}
			ArmorPart[] array = piezas;
			foreach (ArmorPart armorPart in array)
			{
				if (armorPart == null || !armorPart.detached || armorPart.placas == null)
				{
					continue;
				}
				for (int j = 0; j < armorPart.placas.Length; j++)
				{
					Transform transform = armorPart.placas[j];
					if (transform != null && !transform.IsChildOf(base.transform))
					{
						UnityEngine.Object.Destroy(transform.gameObject);
					}
				}
			}
		}

		public ArmorPart Find(string part)
		{
			if (part == null || !map.TryGetValue(part, out var value))
			{
				return null;
			}
			return value;
		}

		public Vector3 PartCenter(string part, Vector3 fallback)
		{
			ArmorPart armorPart = Find(part);
			if (armorPart == null || armorPart.placas == null || armorPart.placas.Length == 0 || armorPart.placas[0] == null)
			{
				return fallback;
			}
			return armorPart.placas[0].position;
		}

		public void Hit(string part, Vector3 point, Vector3 direction, float amount)
		{
			ArmorPart armorPart = Find(part);
			if (armorPart != null && !armorPart.detached)
			{
				armorPart.damage = Mathf.Clamp01(armorPart.damage + amount);
				ApplyPart(armorPart, direction);
				Impulse(armorPart, direction, Mathf.InverseLerp(0.1f, 0.36f, amount));
				if (armorPart.desprendible && armorPart.damage >= 0.999f)
				{
					Detach(armorPart, direction);
				}
			}
		}

		public void Impulse(string part, Vector3 direction, float heaviness)
		{
			ArmorPart armorPart = Find(part);
			if (armorPart != null)
			{
				Impulse(armorPart, direction, heaviness);
			}
		}

		private void Impulse(ArmorPart p, Vector3 direction, float heaviness)
		{
			if (p != null && p.renderers != null)
			{
				heaviness = Mathf.Clamp01(heaviness);
				Vector3 direction2 = ((direction.sqrMagnitude > 1E-06f) ? direction.normalized : (-base.transform.forward));
				if (!p.detached)
				{
					p.pushDir = base.transform.InverseTransformDirection(direction2);
					p.pushAmp = Mathf.Lerp(empujeLigero, empujePesado, heaviness);
					p.pushTime = 0f;
				}
				p.flashAmp = Mathf.Lerp(0.65f, 1f, heaviness);
				p.flashTime = 0f;
				activeEffects = 1;
				Animate(p, 0f);
			}
		}

		private void LateUpdate()
		{
			if (activeEffects == 0)
			{
				return;
			}
			float deltaTime = Time.deltaTime;
			int num = 0;
			for (int i = 0; i < piezas.Length; i++)
			{
				ArmorPart armorPart = piezas[i];
				if (armorPart != null && (!(armorPart.pushTime < 0f) || !(armorPart.flashTime < 0f)))
				{
					if (armorPart.pushTime >= 0f)
					{
						armorPart.pushTime += deltaTime;
					}
					if (armorPart.flashTime >= 0f)
					{
						armorPart.flashTime += deltaTime;
					}
					Animate(armorPart, deltaTime);
					if (armorPart.pushTime >= 0f || armorPart.flashTime >= 0f)
					{
						num++;
					}
				}
			}
			activeEffects = num;
		}

		private void Animate(ArmorPart p, float dt)
		{
			if (p.pushTime >= 0f)
			{
				float pushTime = p.pushTime;
				bool flag = pushTime > 0.45000002f || p.detached;
				float num = (flag ? 0f : (p.pushAmp * Mathf.Exp((0f - pushTime) / 0.075f) * Mathf.Cos(MathF.PI * 2f * frecuenciaRebote * pushTime)));
				Vector3 vector = base.transform.TransformDirection(p.pushDir) * num;
				for (int i = 0; i < p.placas.Length; i++)
				{
					Transform transform = p.placas[i];
					if (!(transform == null) && !p.detached)
					{
						Vector3 vector2 = ((transform.parent != null) ? transform.parent.InverseTransformVector(vector) : vector);
						transform.localPosition = p.dentPos[i] + vector2;
					}
				}
				if (flag)
				{
					p.pushTime = -1f;
				}
			}
			if (!(p.flashTime >= 0f))
			{
				return;
			}
			float num2 = Mathf.Clamp01(p.flashTime / Mathf.Max(0.02f, duracionDestello));
			bool flag2 = num2 >= 1f;
			float num3 = (flag2 ? 0f : ((1f - num2) * (1f - num2) * p.flashAmp));
			Color color = colorDestello.linear * (nitsDestello * num3);
			for (int j = 0; j < p.renderers.Length; j++)
			{
				Renderer renderer = p.renderers[j];
				if (!(renderer == null))
				{
					renderer.GetPropertyBlock(mpb);
					Color color2 = ((j < p.baseEmissive.Length) ? p.baseEmissive[j] : Color.black);
					mpb.SetColor(EmissiveColorId, color2 + color);
					renderer.SetPropertyBlock(mpb);
				}
			}
			if (flag2)
			{
				p.flashTime = -1f;
			}
		}

		private void ApplyPart(ArmorPart p, Vector3 direction)
		{
			for (int i = 0; i < p.placas.Length; i++)
			{
				Transform transform = p.placas[i];
				if (!(transform == null))
				{
					float angle = p.damage * abolladuraMaxima;
					Vector3 vector = ((transform.parent != null) ? transform.parent.InverseTransformDirection(direction) : direction);
					if (vector.sqrMagnitude > 1E-06f)
					{
						vector.Normalize();
					}
					transform.localRotation = p.baseRot[i] * Quaternion.AngleAxis(angle, p.dentAxis);
					p.dentPos[i] = p.basePos[i] + vector * (0.015f * p.damage);
					transform.localPosition = p.dentPos[i];
				}
			}
			for (int j = 0; j < p.renderers.Length; j++)
			{
				Renderer renderer = p.renderers[j];
				if (!(renderer == null) && baseColors.TryGetValue(renderer, out var value))
				{
					renderer.GetPropertyBlock(mpb);
					Color value2 = Color.Lerp((value.Length != 0) ? value[0] : Color.white, colorQuemado, p.damage * 0.55f);
					mpb.SetColor(BaseColor0Id, value2);
					mpb.SetColor(BaseColorId, value2);
					renderer.SetPropertyBlock(mpb);
				}
			}
		}

		private void Detach(ArmorPart p, Vector3 direction)
		{
			p.detached = true;
			p.pushTime = -1f;
			for (int i = 0; i < p.placas.Length; i++)
			{
				Transform transform = p.placas[i];
				if (!(transform == null))
				{
					transform.localPosition = p.dentPos[i];
					transform.SetParent(null, worldPositionStays: true);
					BoxCollider component = transform.GetComponent<BoxCollider>();
					if (component == null)
					{
						PrepareDetachPhysics(transform);
						component = transform.GetComponent<BoxCollider>();
					}
					component.enabled = true;
					Rigidbody component2 = transform.GetComponent<Rigidbody>();
					component2.isKinematic = false;
					component2.detectCollisions = true;
					component2.mass = 25f;
					component2.interpolation = RigidbodyInterpolation.Interpolate;
					Vector3 vector = ((direction.sqrMagnitude > 1E-06f) ? direction.normalized : (-base.transform.forward));
					component2.AddForce((vector + Vector3.up * 0.6f) * 160f, ForceMode.Impulse);
					component2.AddTorque(UnityEngine.Random.onUnitSphere * 40f, ForceMode.Impulse);
					PartDetached?.Invoke(p, transform.position);
				}
			}
		}

		private static void PrepareDetachPhysics(Transform t)
		{
			BoxCollider boxCollider = t.GetComponent<BoxCollider>();
			if (boxCollider == null)
			{
				boxCollider = t.gameObject.AddComponent<BoxCollider>();
				MeshFilter componentInChildren = t.GetComponentInChildren<MeshFilter>();
				if (componentInChildren != null && componentInChildren.sharedMesh != null)
				{
					boxCollider.center = componentInChildren.sharedMesh.bounds.center;
					boxCollider.size = Vector3.Max(componentInChildren.sharedMesh.bounds.size, Vector3.one * 0.05f);
				}
			}
			boxCollider.enabled = false;
			Rigidbody rigidbody = t.GetComponent<Rigidbody>();
			if (rigidbody == null)
			{
				rigidbody = t.gameObject.AddComponent<Rigidbody>();
			}
			rigidbody.isKinematic = true;
			rigidbody.detectCollisions = false;
			rigidbody.interpolation = RigidbodyInterpolation.None;
		}

		public void ResetAll()
		{
			if (piezas == null)
			{
				return;
			}
			ArmorPart[] array = piezas;
			foreach (ArmorPart armorPart in array)
			{
				if (armorPart == null || armorPart.placas == null || armorPart.basePos == null)
				{
					continue;
				}
				armorPart.damage = 0f;
				armorPart.pushTime = (armorPart.flashTime = -1f);
				for (int j = 0; j < armorPart.placas.Length; j++)
				{
					Transform transform = armorPart.placas[j];
					if (transform == null)
					{
						continue;
					}
					if (armorPart.detached || transform.parent != armorPart.baseParent[j])
					{
						Rigidbody component = transform.GetComponent<Rigidbody>();
						if (component != null)
						{
							component.interpolation = RigidbodyInterpolation.None;
							component.isKinematic = true;
							component.detectCollisions = false;
						}
						BoxCollider component2 = transform.GetComponent<BoxCollider>();
						if (component2 != null)
						{
							component2.enabled = false;
						}
						if (armorPart.baseParent[j] != null)
						{
							transform.SetParent(armorPart.baseParent[j], worldPositionStays: false);
						}
					}
					transform.localPosition = armorPart.basePos[j];
					transform.localRotation = armorPart.baseRot[j];
					if (armorPart.dentPos != null)
					{
						armorPart.dentPos[j] = armorPart.basePos[j];
					}
				}
				armorPart.detached = false;
				if (armorPart.renderers == null)
				{
					continue;
				}
				Renderer[] renderers = armorPart.renderers;
				foreach (Renderer renderer in renderers)
				{
					if (renderer != null)
					{
						renderer.SetPropertyBlock(null);
					}
				}
			}
			activeEffects = 0;
		}
	}
}
