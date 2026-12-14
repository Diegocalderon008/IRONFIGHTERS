using System.Collections.Generic;
using UnityEngine;

namespace TurnoDeNoche
{
	public static class GeometriaQA
	{
		private sealed class Pieza
		{
			public Transform t;

			public Vector3[] v;

			public Renderer r;
		}

		private static readonly Dictionary<Fighter, List<Pieza>> piezas = new Dictionary<Fighter, List<Pieza>>();

		public static bool Exacta { get; private set; } = true;

		public static float KneeTwist(Fighter f)
		{
			RobotRig rig = f.Rig;
			Vector3 right = Quaternion.Euler(0f, f.Yaw, 0f) * Vector3.right;
			return Mathf.Max(KneeTwist(rig, left: true, right), KneeTwist(rig, left: false, right));
		}

		public static float KneeTwist(RobotRig r, bool left, Vector3 right)
		{
			Transform transform = (left ? r.musloL : r.musloR);
			Transform transform2 = (left ? r.piernaL : r.piernaR);
			Transform transform3 = (left ? r.pieL : r.pieR);
			if (transform == null || transform2 == null || transform3 == null)
			{
				return 0f;
			}
			return TwoBoneIK.KneeTwist(transform.position, transform2.position, transform3.position, right);
		}

		public static float PuntoMasBajo(Fighter f, float floorY, out string pieza)
		{
			pieza = "";
			if (f == null || f.Rig == null || f.Rig.pelvis == null)
			{
				return 0f;
			}
			if (!piezas.TryGetValue(f, out var value) || value.Count == 0 || value[0].t == null)
			{
				value = new List<Pieza>();
				MeshFilter[] componentsInChildren = f.Rig.pelvis.GetComponentsInChildren<MeshFilter>(includeInactive: true);
				foreach (MeshFilter meshFilter in componentsInChildren)
				{
					Mesh sharedMesh = meshFilter.sharedMesh;
					MeshRenderer component = meshFilter.GetComponent<MeshRenderer>();
					if (!(sharedMesh == null) && !(component == null))
					{
						Vector3[] v = null;
						if (sharedMesh.isReadable)
						{
							v = sharedMesh.vertices;
						}
						else
						{
							Exacta = false;
						}
						value.Add(new Pieza
						{
							t = meshFilter.transform,
							v = v,
							r = component
						});
					}
				}
				piezas[f] = value;
			}
			float num = float.MaxValue;
			foreach (Pieza item in value)
			{
				if (item.t == null || !item.t.gameObject.activeInHierarchy || !item.r.enabled)
				{
					continue;
				}
				float num2;
				if (item.v != null)
				{
					Matrix4x4 localToWorldMatrix = item.t.localToWorldMatrix;
					num2 = float.MaxValue;
					float m = localToWorldMatrix.m10;
					float m2 = localToWorldMatrix.m11;
					float m3 = localToWorldMatrix.m12;
					float m4 = localToWorldMatrix.m13;
					Vector3[] v2 = item.v;
					for (int j = 0; j < v2.Length; j++)
					{
						float num3 = m * v2[j].x + m2 * v2[j].y + m3 * v2[j].z + m4;
						if (num3 < num2)
						{
							num2 = num3;
						}
					}
				}
				else
				{
					num2 = item.r.bounds.min.y;
				}
				if (num2 < num)
				{
					num = num2;
					pieza = item.t.name;
				}
			}
			if (num != float.MaxValue)
			{
				return num - floorY;
			}
			return 0f;
		}

		public static void Olvidar()
		{
			piezas.Clear();
		}
	}
}
