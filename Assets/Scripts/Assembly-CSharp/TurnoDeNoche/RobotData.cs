using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnoDeNoche
{
	[CreateAssetMenu(menuName = "Turno de Noche/Robot", fileName = "Robot")]
	public sealed class RobotData : ScriptableObject
	{
		[Header("Identidad")]
		public string id;

		public string nombre;

		public string origen;

		[TextArea(2, 5)]
		public string descripcion;

		[TextArea(2, 5)]
		public string estilo;

		public Color colorAcento = Color.white;

		public GameObject prefab;

		[Range(1f, 5f)]
		public int potencia = 3;

		[Range(1f, 5f)]
		public int velocidad = 3;

		[Range(1f, 5f)]
		public int alcanceUI = 3;

		[Range(1f, 5f)]
		public int resistencia = 3;

		[Header("Cuerpo")]
		public int vida = 100;

		public float energiaMax = 100f;

		public float regeneracionEnergia = 12f;

		public float radioCuerpo = 0.5f;

		public float altura = 2.3f;

		[Tooltip("Multiplica el empuje recibido.")]
		public float empujeRecibido = 1f;

		[Tooltip("Multiplicador de daño y aturdimiento cuando está acorralado contra el borde.")]
		public float vulnerabilidadBorde = 1f;

		[Header("Desplazamiento")]
		public float velocidadAvance = 2.2f;

		public float velocidadRetroceso = 1.7f;

		public float velocidadLateral = 1.9f;

		public float aceleracion = 9f;

		public float frenado = 14f;

		public float giroGradosSeg = 300f;

		[Tooltip("Ángulo a partir del cual se reproduce el clip de giro en lugar de corregir arrastrando los pies.")]
		public float anguloGiro = 55f;

		[Tooltip("Metros recorridos por ciclo completo de los clips de locomoción (dos pasos).")]
		public float zancadaCiclo = 1.4f;

		[Header("Pies")]
		public float derivaMaximaPie = 0.28f;

		public float duracionPasoCorrectivo = 0.2f;

		public float alturaPaso = 0.1f;

		[Header("Torso y masa secundaria")]
		[Tooltip("Frecuencia del muelle con que el torso sigue al apoyo en los giros (Hz).")]
		public float frecuenciaTorso = 3f;

		[Range(0.2f, 1.2f)]
		public float amortiguacionTorso = 0.75f;

		public float limiteCintura = 35f;

		[Header("Movimientos")]
		public MoveData ligero;

		public MoveData pesado;

		public MoveData patada;

		public MoveData tecnica;

		public MoveData esquivaIzq;

		public MoveData esquivaDer;

		public MoveData esquivaAtras;

		public float costeEsquiva = 12f;

		[Header("Superataque")]
		public SuperData super;

		[Tooltip("Medidor de súper máximo (independiente de la energía).")]
		public float superMax = 100f;

		public float superPorGolpeLigero = 7f;

		public float superPorGolpePesado = 11f;

		public float superPorGolpeRecibido = 5f;

		[Tooltip("Ganancia del atacante cuando su golpe es bloqueado.")]
		public float superPorBloqueado = 3f;

		[Tooltip("Ganancia del defensor al bloquear.")]
		public float superPorBloquear = 5f;

		public float superPorEsquiva = 8f;

		public float superPorContra = 6f;

		[Tooltip("Segundos tras el fin del activo de un golpe que conectó en que se puede cancelar en súper.")]
		public float cancelSuperVentana = 0.25f;

		[Header("Contraataque tras esquiva")]
		[Tooltip("Segundos tras esquivar un golpe en que el siguiente ataque cuenta como contra.")]
		public float ventanaContra = 0.6f;

		public float multiplicadorContra = 1.3f;

		[Header("Animación")]
		public AnimationClip[] clips = Array.Empty<AnimationClip>();

		public float mezclaDefecto = 0.1f;

		public TransitionRule[] transiciones = Array.Empty<TransitionRule>();

		[Header("Zonas de daño")]
		public HurtboxSpec[] zonas = Array.Empty<HurtboxSpec>();

		[Header("Audio")]
		public string prefijoSonido = "Remache";

		private Dictionary<string, AnimationClip> clipMap;

		public AnimationClip Clip(string name)
		{
			if (clipMap == null)
			{
				clipMap = new Dictionary<string, AnimationClip>();
				AnimationClip[] array = clips;
				foreach (AnimationClip animationClip in array)
				{
					if (animationClip != null)
					{
						clipMap[StripPrefix(animationClip.name)] = animationClip;
					}
				}
			}
			if (name == null || !clipMap.TryGetValue(name, out var value))
			{
				return null;
			}
			return value;
		}

		public static string StripPrefix(string clipName)
		{
			int num = clipName.IndexOf('_');
			if (num < 0)
			{
				return clipName;
			}
			return clipName.Substring(num + 1);
		}

		public float BlendTime(string from, string to)
		{
			if (transiciones != null)
			{
				TransitionRule[] array = transiciones;
				for (int i = 0; i < array.Length; i++)
				{
					TransitionRule transitionRule = array[i];
					bool num = string.IsNullOrEmpty(transitionRule.desde) || transitionRule.desde == "*" || transitionRule.desde == from;
					bool flag = string.IsNullOrEmpty(transitionRule.hacia) || transitionRule.hacia == "*" || transitionRule.hacia == to;
					if (num & flag)
					{
						return transitionRule.segundos;
					}
				}
			}
			return mezclaDefecto;
		}

		public MoveData MoveFor(MoveInput input)
		{
			switch (input)
			{
			case MoveInput.Ligero:
				return ligero;
			case MoveInput.Pesado:
				return pesado;
			case MoveInput.Patada:
				return patada;
			case MoveInput.Tecnica:
				return tecnica;
			case MoveInput.Super:
				if (!(super != null))
				{
					return null;
				}
				return super.golpe;
			default:
				return null;
			}
		}

		private void OnValidate()
		{
			clipMap = null;
		}
	}
}
