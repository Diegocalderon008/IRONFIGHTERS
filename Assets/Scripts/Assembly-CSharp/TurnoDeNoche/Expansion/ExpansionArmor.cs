using System.Collections.Generic;
using UnityEngine;

namespace TurnoDeNoche
{
	/// <summary>
	/// Vida de los modelos 3D de la expansión: pulso de luces y núcleos, anillo de Gravitas que gira,
	/// orbes que flotan, humo y brasas de las chimeneas y ocultación para el salto holográfico.
	/// </summary>
	[DisallowMultipleComponent]
	public sealed class ExpansionArmor : MonoBehaviour
	{
		public string robotId;

		public Color colorPrincipal = Color.white;

		public Color colorSecundario = Color.gray;

		public Color colorBrillo = Color.white;

		private RobotRig rig;

		private PoseSignals signals;

		private readonly List<Renderer> glows = new List<Renderer>();

		private readonly List<float> glowBase = new List<float>();

		private Transform anillo;

		private Transform orbeL;

		private Transform orbeR;

		private Vector3 orbeLBase;

		private Vector3 orbeRBase;

		private MaterialPropertyBlock mpb;

		private float nextEmber;

		private float seed;

		private bool hidden;

		private static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");

		public bool Hidden => hidden;

		private readonly List<int> glowSlot = new List<int>();

		private Vector3[] chimeneaLocal = new Vector3[0];

		private Transform torso;

		private void Awake()
		{
			rig = GetComponent<RobotRig>();
			signals = GetComponent<PoseSignals>();
			mpb = new MaterialPropertyBlock();
			seed = Random.value * 10f;
			try
			{
				Collect();
			}
			catch (System.Exception ex)
			{
				Debug.LogWarning("ExpansionArmor (" + robotId + "): " + ex.Message);
			}
		}

		private Transform Bone(string name)
		{
			Transform t = (rig != null) ? rig.Bone(name) : null;
			if (!(t != null))
			{
				return transform;
			}
			return t;
		}

		/// <summary>Localiza las luces, el anillo, los orbes y las chimeneas del modelo 3D del robot.</summary>
		private void Collect()
		{
			MeshRenderer[] all = GetComponentsInChildren<MeshRenderer>(includeInactive: true);
			foreach (MeshRenderer r in all)
			{
				if (r == null || !r.gameObject.name.StartsWith("Modelo3D_"))
				{
					continue;
				}
				Material[] ms = r.sharedMaterials;
				for (int i = 0; i < ms.Length; i++)
				{
					if (ms[i] != null && (ms[i].name.Contains("_Luz") || ms[i].name.Contains("_Nucleo")))
					{
						glows.Add(r);
						glowSlot.Add(i);
						glowBase.Add(ms[i].name.Contains("_Luz") ? 55f : 30f);
					}
				}
				string n = r.gameObject.name;
				if (n == "Modelo3D_Torso_Anillo")
				{
					anillo = r.transform;
				}
				else if (n == "Modelo3D_Hombro.L_Orbe")
				{
					orbeL = r.transform;
					orbeLBase = orbeL.localPosition;
				}
				else if (n == "Modelo3D_Hombro.R_Orbe")
				{
					orbeR = r.transform;
					orbeRBase = orbeR.localPosition;
				}
			}
			torso = Bone("Torso");
			if (robotId == "titan")
			{
				chimeneaLocal = new Vector3[2]
				{
					new Vector3(0.18f, 0.53f, -0.33f),
					new Vector3(-0.18f, 0.53f, -0.33f)
				};
			}
			else if (robotId == "pyrax")
			{
				chimeneaLocal = new Vector3[2]
				{
					new Vector3(0.2f, 0.6f, -0.37f),
					new Vector3(-0.2f, 0.6f, -0.37f)
				};
			}
		}

		/// <summary>Oculta o muestra todo el robot (lo usa el salto holográfico de Spectre).</summary>
		public void SetHidden(bool value)
		{
			if (hidden == value)
			{
				return;
			}
			hidden = value;
			Renderer[] rs = GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer r in rs)
			{
				if (r != null && !(r is ParticleSystemRenderer))
				{
					r.forceRenderingOff = value;
				}
			}
		}

		private void LateUpdate()
		{
			float t = Time.time + seed;
			float super = (signals != null) ? Mathf.Max(signals.articulaciones, signals.estela * 0.6f) : 0f;
			float eyes = (signals != null) ? signals.ojos : 1f;
			float pulse;
			switch (robotId)
			{
			case "volt":
				pulse = ((Mathf.PerlinNoise(t * 9f, 0.3f) > 0.78f) ? 1.6f : 1f);
				break;
			case "pyrax":
				pulse = 0.85f + 0.25f * Mathf.PerlinNoise(t * 3f, 1.7f);
				break;
			case "spectre":
				pulse = ((Mathf.PerlinNoise(t * 4f, 2.1f) > 0.82f) ? 0.35f : 1f);
				break;
			case "gravitas":
				pulse = 0.8f + 0.2f * Mathf.Sin(t * 2.2f);
				break;
			case "frost":
				pulse = 0.85f + 0.15f * Mathf.Sin(t * 1.3f);
				break;
			default:
				pulse = 0.9f + 0.1f * Mathf.Sin(t * 1.7f);
				break;
			}
			float k = pulse * (1f + super * 1.8f) * Mathf.Lerp(0.25f, 1f, eyes);
			for (int i = 0; i < glows.Count; i++)
			{
				Renderer r = glows[i];
				if (r == null)
				{
					continue;
				}
				r.GetPropertyBlock(mpb, glowSlot[i]);
				mpb.SetColor(EmissiveId, colorBrillo * (glowBase[i] * k));
				r.SetPropertyBlock(mpb, glowSlot[i]);
			}
			if (anillo != null)
			{
				anillo.localRotation = Quaternion.Euler(0f, 0f, t * (24f + super * 260f));
			}
			if (orbeL != null)
			{
				orbeL.localPosition = orbeLBase + new Vector3(0f, Mathf.Sin(t * 2.1f) * 0.04f, 0f);
			}
			if (orbeR != null)
			{
				orbeR.localPosition = orbeRBase + new Vector3(0f, Mathf.Sin(t * 2.1f + 1.7f) * 0.04f, 0f);
			}
			if (chimeneaLocal.Length != 0 && torso != null && !hidden && Time.time >= nextEmber)
			{
				nextEmber = Time.time + ((robotId == "pyrax") ? 0.09f : 0.35f);
				Vector3 c = chimeneaLocal[Random.Range(0, chimeneaLocal.Length)];
				ExpansionFx.I.Exhaust(torso.TransformPoint(c), robotId == "pyrax", super);
			}
		}
	}
}
