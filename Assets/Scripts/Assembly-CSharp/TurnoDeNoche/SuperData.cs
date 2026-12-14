using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[CreateAssetMenu(menuName = "Turno de Noche/Superataque", fileName = "Super")]
	public sealed class SuperData : ScriptableObject
	{
		[Header("Identidad")]
		public string id;

		public string nombre;

		[TextArea(2, 5)]
		public string descripcion;

		[Tooltip("Frase corta para la selección de robot y el entrenamiento.")]
		public string resumen;

		[Header("Arranque (máquina de ataque normal)")]
		[Tooltip("MoveData de tipo Super: anticipación = carga, activo = ventana del primer contacto. clip / clipFallo / clipBloqueado.")]
		public MoveData golpe;

		[Tooltip("Sonidos del arranque con tiempo desde el inicio del movimiento (pie clavado, seguros, compresión…).")]
		public SuperCue[] sonidosArranque = Array.Empty<SuperCue>();

		[Tooltip("Efectos del arranque con tiempo desde el inicio del movimiento (polvo, chispas de articulación…).")]
		public SuperCue[] efectosArranque = Array.Empty<SuperCue>();

		[Tooltip("Sonidos y efectos al fallar o ser bloqueado (t desde el fin del activo).")]
		public SuperCue[] sonidosFallo = Array.Empty<SuperCue>();

		public SuperCue[] efectosFallo = Array.Empty<SuperCue>();

		[Tooltip("Sonidos al ser bloqueado si su tiempo difiere del fallo (vacío = sonidosFallo).")]
		public SuperCue[] sonidosBloqueo = Array.Empty<SuperCue>();

		[Header("Secuencia al acertar")]
		[Tooltip("Duración total de la secuencia (s). Al terminar, el control vuelve a los dos jugadores.")]
		public float duracion = 2f;

		[Tooltip("Distancia entre raíces al empezar la secuencia (la víctima se coloca en (0,0,distancia) del ancla).")]
		public float distanciaInicial = 1.4f;

		[Tooltip("Clip del atacante durante la secuencia (nombre sin prefijo del robot).")]
		public string clipAtacante;

		[Tooltip("Clip de la víctima durante la secuencia; existe en ambos robots con el mismo nombre.")]
		public string clipVictima;

		[Tooltip("Clip del atacante al recuperar la guardia tras la secuencia (opcional; si falta se mezcla a guardia).")]
		public string clipRecuperacion;

		public SuperImpact[] impactos = Array.Empty<SuperImpact>();

		public SuperRootKey[] pistaAtacante = Array.Empty<SuperRootKey>();

		public SuperRootKey[] pistaVictima = Array.Empty<SuperRootKey>();

		public SuperShot[] planos = Array.Empty<SuperShot>();

		public SuperCue[] sonidos = Array.Empty<SuperCue>();

		[Tooltip("Efectos visuales con tiempo de secuencia (estela, humo, polvo, chispas de articulación…).")]
		public SuperCue[] efectos = Array.Empty<SuperCue>();

		[Tooltip("Al terminar, la víctima queda derribada y se levanta (si no está KO).")]
		public bool victimaDerribada = true;

		[Tooltip("Segundos de mezcla de la cámara de vuelta al encuadre de combate.")]
		public float vueltaCamara = 0.35f;

		public int DanioTotal
		{
			get
			{
				int num = 0;
				SuperImpact[] array = impactos;
				for (int i = 0; i < array.Length; i++)
				{
					SuperImpact superImpact = array[i];
					num += superImpact.danio;
				}
				return num;
			}
		}

		public static void Sample(SuperRootKey[] keys, float t, out Vector3 pos, out float yaw)
		{
			pos = Vector3.zero;
			yaw = 0f;
			if (keys == null || keys.Length == 0)
			{
				return;
			}
			if (t <= keys[0].t)
			{
				pos = keys[0].pos;
				yaw = keys[0].yaw;
				return;
			}
			for (int i = 1; i < keys.Length; i++)
			{
				if (t <= keys[i].t)
				{
					SuperRootKey superRootKey = keys[i - 1];
					SuperRootKey superRootKey2 = keys[i];
					float num = Mathf.InverseLerp(superRootKey.t, superRootKey2.t, t);
					num = (superRootKey2.suave ? (num * num * (3f - 2f * num)) : num);
					pos = Vector3.Lerp(superRootKey.pos, superRootKey2.pos, num);
					yaw = Mathf.LerpAngle(superRootKey.yaw, superRootKey2.yaw, num);
					return;
				}
			}
			SuperRootKey superRootKey3 = keys[^1];
			pos = superRootKey3.pos;
			yaw = superRootKey3.yaw;
		}
	}
}
