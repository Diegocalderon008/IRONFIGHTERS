using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnoDeNoche
{
	[DisallowMultipleComponent]
	public sealed class RobotRig : MonoBehaviour
	{
		public Transform pelvis;

		public Transform cintura;

		public Transform torso;

		public Transform cuello;

		public Transform cabeza;

		public Transform hombroL;

		public Transform brazoL;

		public Transform antebrazoL;

		public Transform manoL;

		public Transform hombroR;

		public Transform brazoR;

		public Transform antebrazoR;

		public Transform manoR;

		public Transform musloL;

		public Transform piernaL;

		public Transform pieL;

		public Transform puntaL;

		public Transform musloR;

		public Transform piernaR;

		public Transform pieR;

		public Transform puntaR;

		[Tooltip("Opcional: contrapeso trasero con inercia (Remache).")]
		public Transform contrapeso;

		[Tooltip("Opcional: vástago del pistón del antebrazo (Remache).")]
		public Transform piston;

		[Tooltip("Recorrido del vástago del pistón en metros (eje Z local).")]
		public float recorridoPiston = 0.32f;

		[Tooltip("Altura del tobillo sobre el suelo cuando el pie está plano.")]
		public float alturaTobillo = 0.12f;

		public Renderer[] lucesEmisivas = Array.Empty<Renderer>();

		[Header("Superataques")]
		[Tooltip("Remache: seguros del antebrazo prensa que se abren al cargar el súper (rotan en su eje X local).")]
		public Transform[] segurosAntebrazo = Array.Empty<Transform>();

		[Tooltip("Vértice: luces de las articulaciones que se encienden durante el súper (emisión controlada por RobotPoser.JointGlow).")]
		public Renderer[] lucesArticulacion = Array.Empty<Renderer>();

		[Tooltip("Puntos que siguen las estelas del súper (Vértice: pelvis, manos, rodillas).")]
		public Transform[] anclasEstela = Array.Empty<Transform>();

		[Tooltip("Remache: salida de vapor/humo del brazo prensa tras disparar el pistón.")]
		public Transform salidaVapor;

		private Dictionary<string, Transform> map;

		public Vector3 Center
		{
			get
			{
				if (!(pelvis != null))
				{
					return base.transform.position + Vector3.up;
				}
				return pelvis.position;
			}
		}

		public Vector3 HeadPos
		{
			get
			{
				if (!(cabeza != null))
				{
					return base.transform.position + Vector3.up * 2f;
				}
				return cabeza.position;
			}
		}

		public Transform Bone(string boneName)
		{
			if (map == null)
			{
				map = new Dictionary<string, Transform>();
				Transform[] componentsInChildren = GetComponentsInChildren<Transform>(includeInactive: true);
				foreach (Transform transform in componentsInChildren)
				{
					if (!map.ContainsKey(transform.name))
					{
						map[transform.name] = transform;
					}
				}
			}
			if (boneName == null || !map.TryGetValue(boneName, out var value))
			{
				return null;
			}
			return value;
		}
	}
}
