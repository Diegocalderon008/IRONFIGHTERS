using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[Serializable]
	public sealed class ArenaDef
	{
		public string id;

		public string nombre;

		public string escena;

		[TextArea(2, 4)]
		public string descripcion;

		public Texture2D vista;
	}
}
