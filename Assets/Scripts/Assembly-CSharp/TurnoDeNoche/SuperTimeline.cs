using System;
using UnityEngine;

namespace TurnoDeNoche
{
	public static class SuperTimeline
	{
		public const string RemacheId = "remache_fundicion";

		public const string RemacheNombre = "Martillo de fundición";

		public const string R_ClipInicio = "Fundicion_Inicio";

		public const string R_ClipFallo = "Fundicion_Fallo";

		public const string R_ClipBloqueado = "Fundicion_Bloqueado";

		public const string R_ClipSecuencia = "Fundicion_Secuencia";

		public const string R_ClipVictima = "Recibe_Fundicion";

		public const float R_PieClavado = 0.12f;

		public const float R_SegurosAbiertos = 0.28f;

		public const float R_Anticipacion = 0.56f;

		public const float R_Activo = 0.1f;

		public const float R_Recuperacion = 0.34f;

		public const float R_ExtraFallo = 0.16f;

		public const float R_ExtraBloqueo = 0.04f;

		public const float R_Avance = 0.55f;

		public const float R_Alcance = 2.05f;

		public const float R_Duracion = 2.1f;

		public const float R_Distancia = 1.4f;

		public const float R_Impacto1 = 0f;

		public const float R_Doblez = 0.4f;

		public const float R_Impacto2 = 0.46f;

		public const float R_Aterrizaje = 1.22f;

		public const float R_HumoDesde = 1.25f;

		public const float R_GuardiaDesde = 1.7f;

		public const int R_Danio1 = 12;

		public const int R_Danio2 = 22;

		public const string VerticeId = "vertice_vectorial";

		public const string VerticeNombre = "Corte vectorial";

		public const string V_ClipInicio = "Vectorial_Inicio";

		public const string V_ClipFallo = "Vectorial_Fallo";

		public const string V_ClipBloqueado = "Vectorial_Bloqueado";

		public const string V_ClipSecuencia = "Vectorial_Secuencia";

		public const string V_ClipVictima = "Recibe_Vectorial";

		public const float V_Agachado = 0.18f;

		public const float V_Anticipacion = 0.3f;

		public const float V_Activo = 0.26f;

		public const float V_Recuperacion = 0.3f;

		public const float V_ExtraFallo = 0.14f;

		public const float V_ExtraBloqueo = 0.04f;

		public const float V_CarreraAdelante = 2.6f;

		public const float V_CarreraLateral = 0.8f;

		public const float V_InvulnerableDesde = 0.3f;

		public const float V_InvulnerableHasta = 0.4f;

		public const float V_Duracion = 2f;

		public const float V_Distancia = 1.25f;

		public const float V_Impacto1 = 0f;

		public const float V_Impacto2 = 0.38f;

		public const float V_Impacto3 = 0.76f;

		public const float V_Remate = 1.2f;

		public const float V_Aterrizaje = 1.74f;

		public const int V_Danio1 = 6;

		public const int V_Danio2 = 6;

		public const int V_Danio3 = 6;

		public const int V_DanioRemate = 12;

		public const float MedidorMax = 100f;

		public const string S_RemachePie = "Remache_SuperPie";

		public const string S_RemacheSeguros = "Remache_SuperSeguros";

		public const string S_RemacheCompresion = "Remache_SuperCompresion";

		public const string S_RemacheDescarga = "Remache_SuperDescarga";

		public const string S_RemacheCierre = "Remache_SuperCierre";

		public const string S_RemacheVapor = "Remache_SuperVapor";

		public const string S_RemacheFallo = "Remache_SuperFallo";

		public const string S_VerticeAgacha = "Vertice_SuperAgacha";

		public const string S_VerticeCarga = "Vertice_SuperCarga";

		public const string S_VerticeCarrera = "Vertice_SuperCarrera";

		public const string S_VerticeFrenazo = "Vertice_SuperFrenazo";

		public const string S_GolpePecho = "Golpe_Super_Pecho";

		public const string S_GolpeImpulso = "Golpe_Super_Impulso";

		public const string S_GolpeCorte = "Golpe_Corte";

		public const string S_GolpeRemate = "Golpe_Remate";

		public const string S_CaidaSuper = "Caida_Super";

		public const string S_UISuperListo = "UI_SuperListo";

		public const string S_UIContra = "UI_Contra";

		public const string E_PolvoPie = "PolvoPie";

		public const string E_ChispasSeguros = "ChispasSeguros";

		public const string E_VaporFuga = "VaporFuga";

		public const string E_HumoBrazo = "HumoBrazo";

		public const string E_OndaImpacto = "OndaImpacto";

		public const string E_PolvoCaida = "PolvoCaida";

		public const string E_PolvoArranque = "PolvoArranque";

		public const string E_ChispasArticulacion = "ChispasArticulacion";

		public const string E_PolvoDerrape = "PolvoDerrape";

		public static SuperRootKey[] RemacheAtacante()
		{
			return new SuperRootKey[4]
			{
				K(0f, 0f, 0f, 0f, 0f),
				K(0.4f, 0f, 0f, 0.05f, 0f, smooth: true),
				K(0.52f, 0f, 0f, 0.3f, 0f, smooth: true),
				K(2.1f, 0f, 0f, 0.3f, 0f)
			};
		}

		public static SuperRootKey[] RemacheVictima()
		{
			return new SuperRootKey[7]
			{
				K(0f, 0f, 0f, 1.4f, 180f),
				K(0.4f, 0f, 0f, 1.5799999f, 180f, smooth: true),
				K(0.46f, 0f, 0f, 1.6f, 180f),
				K(0.8f, 0f, 0.85f, 2.75f, 180f, smooth: true),
				K(1.22f, 0f, 0f, 3.55f, 180f),
				K(1.5f, 0f, 0f, 3.85f, 180f, smooth: true),
				K(2.1f, 0f, 0f, 3.85f, 180f)
			};
		}

		public static SuperRootKey[] VerticeAtacante()
		{
			return new SuperRootKey[10]
			{
				K(0f, -0.3f, 0f, 0.05f, 12f),
				K(0.3f, 0.95f, 0f, 2.15f, -150f, smooth: true),
				K(0.38f, 0.95f, 0f, 2.1f, -150f),
				K(0.68f, -1f, 0f, 1.4f, 95f, smooth: true),
				K(0.76f, -1f, 0f, 1.35f, 95f),
				K(1.08f, 0f, 0f, 0.35f, 0f, smooth: true),
				K(1.2f, 0f, 0f, 0.45f, 0f),
				K(1.4f, 0f, 0.25f, 0.6f, 0f, smooth: true),
				K(1.7f, 0f, 0f, 0.55f, 0f, smooth: true),
				K(2f, 0f, 0f, 0.55f, 0f)
			};
		}

		public static SuperRootKey[] VerticeVictima()
		{
			return new SuperRootKey[10]
			{
				K(0f, 0f, 0f, 1.25f, 180f),
				K(0.2f, 0.05f, 0f, 1.33f, 170f, smooth: true),
				K(0.38f, 0.05f, 0f, 1.33f, 170f),
				K(0.55f, -0.05f, 0f, 1.25f, 195f, smooth: true),
				K(0.76f, -0.05f, 0f, 1.25f, 195f),
				K(0.95f, 0.08f, 0f, 1.3f, 175f, smooth: true),
				K(1.2f, 0.08f, 0f, 1.3f, 180f),
				K(1.45f, 0.05f, 0.75f, 1.9f, 180f, smooth: true),
				K(1.74f, 0.05f, 0f, 2.45f, 180f),
				K(2f, 0.05f, 0f, 2.6f, 180f, smooth: true)
			};
		}

		public static SuperImpact[] RemacheImpactos()
		{
			return new SuperImpact[2]
			{
				I(0f, 12, "Piston", "Torso", new Vector3(0f, 0.1f, 1f), 5, finisher: false, "Golpe_Super_Pecho", 0.6f),
				I(0.46f, 22, "Mano.R", "Torso", new Vector3(0f, 0.6f, 0.8f), 7, finisher: true, "Golpe_Super_Impulso", 0.9f)
			};
		}

		public static SuperImpact[] VerticeImpactos()
		{
			return new SuperImpact[4]
			{
				I(0f, 6, "Mano.R", "Torso", new Vector3(0.25f, 0f, 0.97f), 3, finisher: false, "Golpe_Corte", 0.35f),
				I(0.38f, 6, "Mano.L", "Hombro.L", new Vector3(-0.74f, 0f, -0.67f), 3, finisher: false, "Golpe_Corte", 0.35f),
				I(0.76f, 6, "Pie.L", "Hombro.R", new Vector3(0.99f, 0f, -0.1f), 3, finisher: false, "Golpe_Corte", 0.4f),
				I(1.2f, 12, "Mano.R", "Cabeza", new Vector3(0f, 0.85f, 0.5f), 6, finisher: true, "Golpe_Remate", 0.8f)
			};
		}

		public static SuperShot[] RemachePlanos()
		{
			return new SuperShot[3]
			{
				P(0f, new Vector3(3.87f, 1.19f, 1.55f), new Vector3(0f, 0.99f, 0.86f), 40f, cut: true, 0f, new Vector3(0f, 0f, 0.15f)),
				P(0.46f, new Vector3(4.49f, 1.26f, 0.4f), new Vector3(0.11f, 1.02f, 1.98f), 40f, cut: false, 0.18f, new Vector3(0f, 0f, 0.12f)),
				P(1.3f, new Vector3(3.23f, 1.34f, 5.77f), new Vector3(-0.44f, 0.58f, 2.69f), 40f, cut: true, 0f, new Vector3(0.08f, 0f, 0f))
			};
		}

		public static SuperShot[] VerticePlanos()
		{
			return new SuperShot[5]
			{
				P(0f, new Vector3(4.28f, 0.73f, 0.61f), new Vector3(0.12f, 1.03f, 1.35f), 40f, cut: true, 0f, Vector3.zero),
				P(0.36f, new Vector3(2.8f, 1.63f, -1.77f), new Vector3(0.04f, 0.95f, 1.51f), 40f, cut: true, 0f, Vector3.zero),
				P(0.62f, new Vector3(0.46f, 1.12f, -3.37f), new Vector3(-0.32f, 0.88f, 1.06f), 40f, cut: true, 0f, Vector3.zero),
				P(0.96f, new Vector3(5.09f, 0.94f, 0.81f), new Vector3(0.06f, 1.3f, 1.7f), 40f, cut: true, 0f, Vector3.zero),
				P(1.6f, new Vector3(4.47f, 1.25f, 1.14f), new Vector3(0.05f, 1.02f, 1.92f), 40f, cut: false, 0.2f, Vector3.zero)
			};
		}

		public static SuperCue[] RemacheSonidosArranque()
		{
			return new SuperCue[4]
			{
				C(0.12f, "Remache_SuperPie", "atacante", "Pie.L"),
				C(0.12f, "Remache_SuperSeguros", "atacante", "Antebrazo.R"),
				C(0.28f, "Remache_SuperCompresion", "atacante", "Antebrazo.R", 0.28f),
				C(0.56f, "Remache_SuperDescarga", "atacante", "Piston")
			};
		}

		public static SuperCue[] RemacheEfectosArranque()
		{
			return new SuperCue[3]
			{
				C(0.06f, "PolvoPie", "atacante", "Pie.L"),
				C(0.14f, "ChispasSeguros", "atacante", "Antebrazo.R"),
				C(0.3f, "VaporFuga", "atacante", "SalidaVapor", 0.28f)
			};
		}

		public static SuperCue[] RemacheSonidosFallo()
		{
			return new SuperCue[2]
			{
				C(0f, "Remache_SuperFallo", "atacante", "Antebrazo.R"),
				C(0.3f, "Remache_SuperCierre", "atacante", "Antebrazo.R")
			};
		}

		public static SuperCue[] RemacheSonidosBloqueo()
		{
			return new SuperCue[2]
			{
				C(0f, "Remache_SuperFallo", "atacante", "Antebrazo.R"),
				C(0.02f, "Remache_SuperCierre", "atacante", "Antebrazo.R")
			};
		}

		public static SuperCue[] RemacheEfectosFallo()
		{
			return new SuperCue[1] { C(0f, "VaporFuga", "atacante", "SalidaVapor", 0.4f) };
		}

		public static SuperCue[] RemacheSonidos()
		{
			return new SuperCue[4]
			{
				C(0.42000002f, "Remache_SuperDescarga", "atacante", "Piston"),
				C(1.22f, "Caida_Super", "victima", "Pelvis"),
				C(1.25f, "Remache_SuperVapor", "atacante", "SalidaVapor", 0.8499999f),
				C(1.45f, "Remache_SuperCierre", "atacante", "Antebrazo.R")
			};
		}

		public static SuperCue[] RemacheEfectos()
		{
			return new SuperCue[5]
			{
				C(0f, "OndaImpacto", "victima", "Torso"),
				C(0.46f, "OndaImpacto", "victima", "Torso"),
				C(0.48000002f, "VaporFuga", "atacante", "SalidaVapor", 0.3f),
				C(1.22f, "PolvoCaida", "victima", "Pelvis"),
				C(1.25f, "HumoBrazo", "atacante", "SalidaVapor", MathF.PI * 113f / 284f)
			};
		}

		public static SuperCue[] VerticeSonidosArranque()
		{
			return new SuperCue[3]
			{
				C(0f, "Vertice_SuperAgacha", "atacante", "Pelvis"),
				C(0.1f, "Vertice_SuperCarga", "atacante", "Torso", 0.20000002f),
				C(0.3f, "Vertice_SuperCarrera", "atacante", "Pelvis")
			};
		}

		public static SuperCue[] VerticeEfectosArranque()
		{
			return new SuperCue[2]
			{
				C(0.18f, "ChispasArticulacion", "atacante", "Pelvis"),
				C(0.3f, "PolvoArranque", "atacante", "Pie.R")
			};
		}

		public static SuperCue[] VerticeSonidosFallo()
		{
			return new SuperCue[1] { C(0f, "Vertice_SuperFrenazo", "atacante", "Pie.L") };
		}

		public static SuperCue[] VerticeEfectosFallo()
		{
			return new SuperCue[1] { C(0f, "PolvoDerrape", "atacante", "Pie.L", 0.3f) };
		}

		public static SuperCue[] VerticeSonidos()
		{
			return new SuperCue[5]
			{
				C(0.14f, "Vertice_SuperCarrera", "atacante", "Pelvis"),
				C(0.52f, "Vertice_SuperCarrera", "atacante", "Pelvis"),
				C(0.92f, "Vertice_SuperCarrera", "atacante", "Pelvis"),
				C(1.06f, "Vertice_SuperCarga", "atacante", "Torso", 0.14f),
				C(1.74f, "Caida_Super", "victima", "Pelvis")
			};
		}

		public static SuperCue[] VerticeEfectos()
		{
			return new SuperCue[6]
			{
				C(0f, "OndaImpacto", "victima", "Torso"),
				C(0.16f, "PolvoArranque", "atacante", "Pie.R"),
				C(0.54f, "PolvoArranque", "atacante", "Pie.L"),
				C(0.94f, "PolvoArranque", "atacante", "Pie.R"),
				C(1.2f, "OndaImpacto", "victima", "Cabeza"),
				C(1.74f, "PolvoCaida", "victima", "Pelvis")
			};
		}

		private static SuperRootKey K(float t, float x, float y, float z, float yaw, bool smooth = false)
		{
			return new SuperRootKey
			{
				t = t,
				pos = new Vector3(x, y, z),
				yaw = yaw,
				suave = smooth
			};
		}

		private static SuperImpact I(float t, int dmg, string atk, string vic, Vector3 dir, int pause, bool finisher, string sound, float shake)
		{
			return new SuperImpact
			{
				t = t,
				danio = dmg,
				huesoAtacante = atk,
				huesoVictima = vic,
				direccion = dir.normalized,
				pausa = pause,
				remate = finisher,
				sonido = sound,
				sacudida = shake
			};
		}

		private static SuperShot P(float t, Vector3 pos, Vector3 look, float fov, bool cut, float blend, Vector3 drift)
		{
			return new SuperShot
			{
				t = t,
				posicion = pos,
				mira = look,
				fov = fov,
				corte = cut,
				mezcla = blend,
				deriva = drift
			};
		}

		private static SuperCue C(float t, string name, string who, string bone, float duration = 0f)
		{
			return new SuperCue
			{
				t = t,
				nombre = name,
				quien = who,
				hueso = bone,
				duracion = duration
			};
		}
	}
}
