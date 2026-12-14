using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnoDeNoche
{
	public static class MeshUtil
	{
		private static List<Color> White(int n)
		{
			List<Color> list = new List<Color>(n);
			for (int i = 0; i < n; i++)
			{
				list.Add(Color.white);
			}
			return list;
		}

		public static Mesh Sphere(float radius, int lon, int lat)
		{
			List<Vector3> list = new List<Vector3>();
			List<int> list2 = new List<int>();
			for (int i = 0; i <= lat; i++)
			{
				float f = MathF.PI * (float)i / (float)lat;
				for (int j = 0; j <= lon; j++)
				{
					float f2 = MathF.PI * 2f * (float)j / (float)lon;
					list.Add(new Vector3(Mathf.Sin(f) * Mathf.Cos(f2), Mathf.Cos(f), Mathf.Sin(f) * Mathf.Sin(f2)) * (radius * 0.5f));
				}
			}
			for (int k = 0; k < lat; k++)
			{
				for (int l = 0; l < lon; l++)
				{
					int num = k * (lon + 1) + l;
					int num2 = num + lon + 1;
					list2.Add(num);
					list2.Add(num + 1);
					list2.Add(num2);
					list2.Add(num2);
					list2.Add(num + 1);
					list2.Add(num2 + 1);
				}
			}
			Mesh mesh = new Mesh();
			mesh.name = "Esfera";
			mesh.SetVertices(list);
			mesh.SetColors(White(list.Count));
			mesh.SetTriangles(list2, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}

		public static Mesh Capsule(float radius, float length, int sides, int capRings)
		{
			List<Vector3> list = new List<Vector3>();
			List<int> list2 = new List<int>();
			float num = length * 0.5f;
			int num2 = capRings * 2 + 2;
			for (int i = 0; i < num2; i++)
			{
				float y;
				float num3;
				if (i <= capRings)
				{
					float f = MathF.PI / 2f * (1f - (float)i / (float)capRings);
					y = num + Mathf.Sin(f) * radius;
					num3 = Mathf.Cos(f) * radius;
				}
				else
				{
					int num4 = i - capRings - 1;
					float f2 = MathF.PI / 2f * ((float)num4 / (float)capRings);
					y = 0f - num - Mathf.Sin(f2) * radius;
					num3 = Mathf.Cos(f2) * radius;
				}
				for (int j = 0; j <= sides; j++)
				{
					float f3 = MathF.PI * 2f * (float)j / (float)sides;
					list.Add(new Vector3(Mathf.Cos(f3) * num3, y, Mathf.Sin(f3) * num3));
				}
			}
			for (int k = 0; k < num2 - 1; k++)
			{
				for (int l = 0; l < sides; l++)
				{
					int num5 = k * (sides + 1) + l;
					int num6 = num5 + sides + 1;
					list2.Add(num5);
					list2.Add(num6);
					list2.Add(num5 + 1);
					list2.Add(num5 + 1);
					list2.Add(num6);
					list2.Add(num6 + 1);
				}
			}
			Mesh mesh = new Mesh();
			mesh.name = "Capsula";
			mesh.SetVertices(list);
			mesh.SetColors(White(list.Count));
			mesh.SetTriangles(list2, 0);
			mesh.RecalculateNormals();
			mesh.RecalculateBounds();
			return mesh;
		}
	}
}
