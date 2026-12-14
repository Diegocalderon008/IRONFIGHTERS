using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[DefaultExecutionOrder(200)]
	[DisallowMultipleComponent]
	public sealed class CableRig : MonoBehaviour
	{
		public CableSpec[] cables = Array.Empty<CableSpec>();

		[Range(4f, 24f)]
		public int segmentos = 12;

		[Range(4f, 12f)]
		public int lados = 6;

		public float frecuencia = 2.4f;

		public float amortiguacion = 0.35f;

		private Vector3[] verts;

		private Vector3[] normals;

		private Vector2[] uvs;

		private int[] tris;

		private float[] cosTable;

		private float[] sinTable;

		private float[] uTable;

		private int segs;

		private int sides;

		private void Awake()
		{
			segs = Mathf.Clamp(segmentos, 4, 24);
			sides = Mathf.Clamp(lados, 4, 12);
			int num = sides + 1;
			int num2 = (segs + 1) * num;
			verts = new Vector3[num2];
			normals = new Vector3[num2];
			uvs = new Vector2[num2];
			tris = new int[segs * sides * 6];
			cosTable = new float[num];
			sinTable = new float[num];
			uTable = new float[num];
			for (int i = 0; i <= sides; i++)
			{
				float f = (float)i / (float)sides * MathF.PI * 2f;
				cosTable[i] = Mathf.Cos(f);
				sinTable[i] = Mathf.Sin(f);
				uTable[i] = (float)i / (float)sides;
			}
			int num3 = 0;
			for (int j = 0; j < segs; j++)
			{
				for (int k = 0; k < sides; k++)
				{
					int num4 = j * num + k;
					int num5 = num4 + 1;
					int num6 = num4 + num;
					int num7 = num6 + 1;
					tris[num3++] = num4;
					tris[num3++] = num6;
					tris[num3++] = num5;
					tris[num3++] = num5;
					tris[num3++] = num6;
					tris[num3++] = num7;
				}
			}
			if (cables == null)
			{
				cables = Array.Empty<CableSpec>();
			}
			CableSpec[] array = cables;
			foreach (CableSpec cableSpec in array)
			{
				if (cableSpec != null)
				{
					GameObject gameObject = new GameObject("Cable_" + cableSpec.nombre);
					gameObject.transform.SetParent(base.transform, worldPositionStays: false);
					MeshFilter meshFilter = gameObject.AddComponent<MeshFilter>();
					gameObject.AddComponent<MeshRenderer>().sharedMaterial = cableSpec.material;
					cableSpec.mesh = new Mesh
					{
						name = "Cable_" + cableSpec.nombre
					};
					cableSpec.mesh.MarkDynamic();
					cableSpec.topologyReady = false;
					cableSpec.init = false;
					cableSpec.view = gameObject;
					meshFilter.sharedMesh = cableSpec.mesh;
				}
			}
		}

		private void OnDestroy()
		{
			if (cables == null)
			{
				return;
			}
			CableSpec[] array = cables;
			foreach (CableSpec cableSpec in array)
			{
				if (cableSpec != null)
				{
					if (cableSpec.mesh != null)
					{
						UnityEngine.Object.Destroy(cableSpec.mesh);
					}
					cableSpec.mesh = null;
					cableSpec.view = null;
					cableSpec.topologyReady = false;
					cableSpec.init = false;
				}
			}
		}

		public void ResetCables()
		{
			if (cables == null)
			{
				return;
			}
			CableSpec[] array = cables;
			foreach (CableSpec cableSpec in array)
			{
				if (cableSpec != null)
				{
					cableSpec.init = false;
				}
			}
		}

		private void LateUpdate()
		{
			if (verts == null)
			{
				return;
			}
			float dt = Mathf.Min(Time.deltaTime, 0.05f);
			for (int i = 0; i < cables.Length; i++)
			{
				CableSpec cableSpec = cables[i];
				if (cableSpec != null && cableSpec.mesh != null && cableSpec.desde != null && cableSpec.hasta != null)
				{
					Build(cableSpec, dt);
				}
			}
		}

		private void Build(CableSpec c, float dt)
		{
			Vector3 vector = c.desde.TransformPoint(c.offsetDesde);
			Vector3 vector2 = c.hasta.TransformPoint(c.offsetHasta);
			float num = Vector3.Distance(vector, vector2);
			Vector3 vector3 = (vector + vector2) * 0.5f + Vector3.down * (num * c.holgura);
			if (!c.init || (c.sag.value - vector3).sqrMagnitude > 1f)
			{
				c.sag.value = vector3;
				c.sag.velocity = Vector3.zero;
				c.init = true;
			}
			c.sag.Step(vector3, frecuencia, amortiguacion, dt);
			Vector3 position = Vector3.Lerp(vector3, c.sag.value, 0.8f);
			Transform obj = base.transform;
			Vector3 vector4 = obj.InverseTransformPoint(vector);
			Vector3 vector5 = obj.InverseTransformPoint(vector2);
			Vector3 vector6 = obj.InverseTransformPoint(position);
			Vector3 vector7 = obj.InverseTransformDirection(Vector3.up);
			int num2 = sides + 1;
			Vector3 vector8 = vector6 - vector4;
			if (vector8.sqrMagnitude < 1E-08f)
			{
				vector8 = vector5 - vector4;
			}
			if (vector8.sqrMagnitude < 1E-08f)
			{
				vector8 = Vector3.forward;
			}
			vector8.Normalize();
			Vector3 rhs = ((Mathf.Abs(Vector3.Dot(vector8, vector7)) > 0.9f) ? Vector3.right : vector7);
			Vector3 vector9 = Vector3.Cross(vector8, rhs).normalized;
			float radio = c.radio;
			Vector3 vector10 = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
			Vector3 vector11 = new Vector3(float.MinValue, float.MinValue, float.MinValue);
			float num3 = num * 8f;
			for (int i = 0; i <= segs; i++)
			{
				float num4 = (float)i / (float)segs;
				float num5 = 1f - num4;
				Vector3 vector12 = num5 * num5 * vector4 + 2f * num5 * num4 * vector6 + num4 * num4 * vector5;
				Vector3 vector13 = 2f * num5 * (vector6 - vector4) + 2f * num4 * (vector5 - vector6);
				if (vector13.sqrMagnitude < 1E-10f)
				{
					vector13 = vector8;
				}
				else
				{
					vector13.Normalize();
				}
				vector9 = Vector3.ProjectOnPlane(vector9, vector13);
				if (vector9.sqrMagnitude < 1E-08f)
				{
					vector9 = Vector3.Cross(vector13, vector7);
				}
				if (vector9.sqrMagnitude < 1E-08f)
				{
					vector9 = Vector3.Cross(vector13, Vector3.right);
				}
				vector9.Normalize();
				Vector3 vector14 = Vector3.Cross(vector13, vector9);
				vector8 = vector13;
				vector10 = Vector3.Min(vector10, vector12);
				vector11 = Vector3.Max(vector11, vector12);
				float y = num4 * num3;
				int num6 = i * num2;
				for (int j = 0; j <= sides; j++)
				{
					Vector3 vector15 = vector9 * cosTable[j] + vector14 * sinTable[j];
					int num7 = num6 + j;
					verts[num7] = vector12 + vector15 * radio;
					normals[num7] = vector15;
					uvs[num7] = new Vector2(uTable[j], y);
				}
			}
			Mesh mesh = c.mesh;
			mesh.SetVertices(verts);
			mesh.SetNormals(normals);
			mesh.SetUVs(0, uvs);
			if (!c.topologyReady)
			{
				mesh.SetTriangles(tris, 0, calculateBounds: false);
				c.topologyReady = true;
			}
			Vector3 vector16 = new Vector3(radio, radio, radio);
			mesh.bounds = new Bounds((vector10 + vector11) * 0.5f, vector11 - vector10 + vector16 * 2f);
		}
	}
}
