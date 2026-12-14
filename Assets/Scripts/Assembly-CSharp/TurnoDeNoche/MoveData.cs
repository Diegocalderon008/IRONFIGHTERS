using System;
using UnityEngine;

namespace TurnoDeNoche
{
	[CreateAssetMenu(menuName = "Turno de Noche/Movimiento", fileName = "Movimiento")]
	public sealed class MoveData : ScriptableObject
	{
		[Header("Identidad")]
		public string id;

		public string nombre;

		[TextArea(2, 4)]
		public string funcion;

		public MoveInput entrada;

		public MoveKind tipo;

		public HitHeight altura;

		[Header("Clips")]
		public string clip;

		[Tooltip("Recuperación alternativa cuando el golpe no toca nada (desequilibrio).")]
		public string clipFallo;

		[Tooltip("Recuperación alternativa cuando el golpe es bloqueado (rebote contra la guardia). Vacío = clip normal.")]
		public string clipBloqueado;

		[Range(0.02f, 0.4f)]
		public float mezclaEntrada = 0.06f;

		[Tooltip("Al entrar por un enlace de combo, segundos de la anticipación que se saltan (la carga ya va lanzada).")]
		[Min(0f)]
		public float inicioEnlace;

		[Header("Tiempos")]
		[Min(0.01f)]
		public float anticipacion = 0.15f;

		[Min(0.01f)]
		public float activo = 0.06f;

		[Min(0.01f)]
		public float recuperacion = 0.25f;

		[Min(0f)]
		public float recuperacionExtraFallo = 0.08f;

		[Min(0f)]
		public float recuperacionExtraBloqueo;

		[Header("Zona de golpe")]
		public string hueso = "Mano.R";

		public Vector3 offsetHueso = Vector3.zero;

		[Min(0.02f)]
		public float radio = 0.16f;

		[Tooltip("Distancia entre centros a la que este golpe llega a conectar. Referencia para la IA y para construir el clip.")]
		[Min(0.1f)]
		public float alcance = 1.6f;

		[Tooltip("Alcance medido contra cada rival concreto (las zonas de daño cambian). Si falta el rival se usa 'alcance'.")]
		public RivalReach[] alcances = Array.Empty<RivalReach>();

		[Tooltip("Metros que avanza el cuerpo durante anticipación + activo.")]
		public float avance = 0.2f;

		[Tooltip("Medio paso adicional si falla (desequilibrio).")]
		public float avanceFallo;

		[Tooltip("Grados por segundo que puede corregir hacia el rival mientras anticipa.")]
		public float seguimiento = 200f;

		[Range(0f, 1f)]
		public float seguimientoHasta = 0.6f;

		[Header("Efecto")]
		public int danio = 10;

		public int danioBloqueo = 1;

		public float aturdimiento = 0.32f;

		public float aturdimientoBloqueo = 0.16f;

		public float empuje = 0.35f;

		public float empujeBloqueo = 0.18f;

		public float costeEnergia;

		public float desgasteGuardia = 6f;

		public bool pesado;

		public bool derriba;

		public bool derribaEnContra;

		public bool imparable;

		[Tooltip("Absorbe golpes ligeros durante la anticipación (no recibe aturdimiento).")]
		public bool armadura;

		[Tooltip("Dirección lateral del barrido del golpe en espacio local del atacante (-1 izquierda, 1 derecha, 0 recto).")]
		[Range(-1f, 1f)]
		public float barridoLateral;

		[Header("Esquiva / desplazamiento")]
		[Tooltip("Desplazamiento local total (x lateral, y adelante) para esquivas y embestidas.")]
		public Vector2 desplazamiento;

		[Tooltip("Si es verdadero, la esquiva rodea al rival manteniendo la distancia.")]
		public bool rodear;

		public float invulnerableDesde;

		public float invulnerableHasta;

		[Header("Cancelaciones y combos")]
		public MoveLink[] enlaces = Array.Empty<MoveLink>();

		[Tooltip("Desde qué segundo de la recuperación se puede cancelar en esquiva si el golpe conectó o fue bloqueado.")]
		public float cancelEsquivaDesde = -1f;

		[Header("Audio")]
		public string sonidoCarga;

		public string sonidoBarrido;

		[Header("Clip generado (referencia para estirar el clip si cambias los tiempos)")]
		public float clipAnticipacion;

		public float clipActivo;

		public float ActiveStart => anticipacion;

		public float ActiveEnd => anticipacion + activo;

		public float Total => anticipacion + activo + recuperacion;

		public bool IsDodge => tipo == MoveKind.Esquiva;

		public bool IsSuper => tipo == MoveKind.Super;

		public float AlcanceContra(RobotData rival)
		{
			if (rival != null && alcances != null)
			{
				RivalReach[] array = alcances;
				for (int i = 0; i < array.Length; i++)
				{
					RivalReach rivalReach = array[i];
					if (rivalReach.rival == rival.id && rivalReach.alcance > 0f)
					{
						return rivalReach.alcance;
					}
				}
				string twin = ExpansionRoster.BodyTwin(rival.id);
				if (twin != null)
				{
					for (int j = 0; j < array.Length; j++)
					{
						if (array[j].rival == twin && array[j].alcance > 0f)
						{
							return array[j].alcance;
						}
					}
				}
			}
			return alcance;
		}
	}
}
