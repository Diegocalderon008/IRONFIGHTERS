using UnityEngine;

namespace TurnoDeNoche
{
	public static class CombatSounds
	{
		private enum Zone
		{
			Torso = 0,
			Cabeza = 1,
			Extremidad = 2
		}

		private const float Spatial = 0.75f;

		private const float ComboWindow = 0.9f;

		private static readonly float[] comboAt = new float[2] { -10f, -10f };

		private static readonly int[] comboCount = new int[2];

		public static bool IsRemache(Fighter f)
		{
			if (f != null && f.data != null)
			{
				if (!(f.data.prefijoSonido == "Remache"))
				{
					return f.data.id == "remache";
				}
				return true;
			}
			return false;
		}

		private static Zone ZoneOf(string bone)
		{
			if (string.IsNullOrEmpty(bone))
			{
				return Zone.Torso;
			}
			if (bone.Contains("Cabeza"))
			{
				return Zone.Cabeza;
			}
			if (bone.Contains("Torso") || bone.Contains("Pecho") || bone.Contains("Pelvis") || bone.Contains("Cintura"))
			{
				return Zone.Torso;
			}
			return Zone.Extremidad;
		}

		private static int Chain(Fighter def)
		{
			int num = ((def != null) ? Mathf.Clamp(def.Slot, 0, 1) : 0);
			float time = Time.time;
			int num2 = ((!(time - comboAt[num] < 0.9f)) ? 1 : (comboCount[num] + 1));
			comboAt[num] = time;
			comboCount[num] = num2;
			return num2;
		}

		private static string CoreGroup(AudioHub hub, Fighter atk, MoveData m, bool heavy, out float pitch)
		{
			pitch = 1f;
			bool flag = IsRemache(atk);
			string text;
			if (m == null)
			{
				text = (heavy ? "Golpe_Metal_Pesado" : "Golpe_Metal_Ligero");
			}
			else
			{
				switch (m.entrada)
				{
				case MoveInput.Ligero:
					text = (flag ? "Golpe_Puno" : "Golpe_Punzon");
					if (m.hueso == "Mano.R")
					{
						pitch = (flag ? 0.9f : 0.95f);
					}
					break;
				case MoveInput.Patada:
					text = "Golpe_Patada";
					pitch = (flag ? 0.86f : 1.1f);
					break;
				case MoveInput.Pesado:
					text = (flag ? "Golpe_Prensa" : "Golpe_Gancho");
					break;
				case MoveInput.Tecnica:
					text = (flag ? "Golpe_Piston" : (heavy ? "Golpe_Gancho" : "Golpe_Punzon"));
					break;
				case MoveInput.Super:
					text = (flag ? "Golpe_Piston" : "Golpe_Gancho");
					break;
				default:
					text = (heavy ? "Golpe_Metal_Pesado" : "Golpe_Metal_Ligero");
					break;
				}
			}
			if (!hub.Has(text))
			{
				text = (heavy ? "Golpe_Metal_Pesado" : "Golpe_Metal_Ligero");
			}
			return text;
		}

		public static void Hit(in HitEvent e, Vector3 point, bool heavy, bool ceramic)
		{
			if (!(e.attacker == null) && !(e.defender == null))
			{
				AudioHub i = AudioHub.I;
				Fighter defender = e.defender;
				int num = Chain(defender);
				string text = CoreGroup(i, e.attacker, e.move, heavy, out var pitch);
				float num2 = 1f + (float)Mathf.Min(num - 1, 4) * 0.018f;
				bool flag = heavy || e.knockout;
				i.Play(text, point, 1f, pitch * num2, SoundCat.Efectos, 0.75f, flag ? 2 : 6, 0.04f);
				bool flag2 = IsRemache(defender);
				Zone zone = ZoneOf(e.bone);
				float pitch2 = zone switch
				{
					Zone.Extremidad => 1.07f, 
					Zone.Cabeza => 1.15f, 
					_ => 1f, 
				};
				float num3 = zone switch
				{
					Zone.Extremidad => 0.6f, 
					Zone.Cabeza => 0.75f, 
					_ => 1f, 
				};
				i.Play(flag2 ? "Cuerpo_Remache" : "Cuerpo_Vertice", point, (flag ? 0.95f : 0.6f) * num3, pitch2, SoundCat.Efectos, 0.75f, 30, 0.05f);
				if (ceramic)
				{
					i.Play("Golpe_Ceramica", point, flag ? 0.9f : 0.7f, 1f, SoundCat.Efectos, 0.75f, 32, 0.06f);
				}
				if (flag)
				{
					i.Play("Resonancia", point, 0.7f, flag2 ? 0.85f : 1.1f, SoundCat.Efectos, 0.75f, 25, 0.04f);
					i.PlayDelayed(0.05f + Random.value * 0.04f, "Cascotes", defender.Position + Vector3.up * 0.2f, 0.65f, 1f, SoundCat.Efectos, 0.75f, 40);
				}
				if (e.counter || e.dodgeCounter)
				{
					i.Play("Golpe_Contra", point, 0.85f, 1f, SoundCat.Efectos, 0.75f, 7);
				}
				if (e.dodgeCounter)
				{
					i.Play2D("UI_Contra", 0.9f, 1f, SoundCat.Efectos);
				}
				if (e.knockdown || e.knockout)
				{
					i.Play("Golpe_Derribo", point, 0.9f, flag2 ? 0.9f : 1.06f, SoundCat.Efectos, 0.75f, 3);
				}
				if (num >= 3)
				{
					i.Play("Golpe_Combo", point, 0.45f + 0.1f * (float)Mathf.Min(num - 3, 3), 1f, SoundCat.Efectos, 0.75f, 35, 0.06f);
				}
				if (defender.Health01 < 0.35f)
				{
					i.Play("Dano_Chispazo", point, 0.5f + (0.35f - defender.Health01), 1f, SoundCat.Efectos, 0.75f, 38, 0.08f);
				}
				if (e.knockout)
				{
					i.Duck(0.3f, 0.9f);
				}
				else if (flag)
				{
					i.Duck(0.5f, 0.35f);
				}
				else
				{
					i.Duck(0.82f, 0.12f);
				}
				if (e.knockout || (flag && (e.counter || e.dodgeCounter)))
				{
					i.PlayDelayed(0.12f, "Publico_Reaccion", Vector3.zero, 0.7f, 1f, SoundCat.Ambiente, 0f, 150);
				}
			}
		}

		public static void Block(in HitEvent e, Vector3 point, bool heavy)
		{
			AudioHub i = AudioHub.I;
			bool flag = IsRemache(e.defender);
			float pitch = (heavy ? 0.9f : 1f) * (flag ? 0.94f : 1.06f);
			i.Play("Bloqueo", point, heavy ? 1f : 0.85f, pitch, SoundCat.Efectos, 0.75f, 8, 0.04f);
			if (heavy)
			{
				i.Play("Bloqueo_Grave", point, 0.7f, flag ? 0.92f : 1.05f, SoundCat.Efectos, 0.75f, 20);
				i.Play("Bloqueo_Chispa", point, 0.45f, 1f, SoundCat.Efectos, 0.75f, 30, 0.06f);
			}
			i.Duck(heavy ? 0.7f : 0.88f, 0.12f);
		}

		public static void SuperImpact(in HitEvent e, string snd, Vector3 point, bool finisher)
		{
			AudioHub i = AudioHub.I;
			if (string.IsNullOrEmpty(snd) || !i.Has(snd))
			{
				snd = "Golpe_Metal_Pesado";
			}
			bool flag = IsRemache(e.attacker);
			bool flag2 = IsRemache(e.defender);
			i.Play(snd, point, 1f, 1f, SoundCat.Efectos, 0.6f, 1, 0.02f);
			i.Play(flag ? "Super_Descarga_Remache" : "Super_Descarga_Vertice", point, 0.75f, 1f, SoundCat.Efectos, 0.6f, 2, 0.04f);
			i.Play(flag2 ? "Cuerpo_Remache" : "Cuerpo_Vertice", point, 0.8f, 1f, SoundCat.Efectos, 0.6f, 30, 0.05f);
			if (finisher)
			{
				i.Play(flag ? "Super_Explosion_Remache" : "Super_Explosion_Vertice", point, 1f, 1f, SoundCat.Efectos, 0.5f, 1, 0.02f);
				i.Play("Resonancia", point, 0.8f, flag2 ? 0.8f : 1.05f, SoundCat.Efectos, 0.6f, 20);
				i.PlayDelayed(0.08f, "Cascotes", (e.defender != null) ? (e.defender.Position + Vector3.up * 0.3f) : point, 0.8f, 0.9f, SoundCat.Efectos, 0.6f, 30);
				i.PlayDelayed(0.2f, "Publico_Reaccion", Vector3.zero, 0.8f, 1f, SoundCat.Ambiente, 0f, 150);
				i.Duck(0.22f, 1.3f);
			}
			else
			{
				i.Duck(0.32f, 0.5f);
			}
		}
	}
}
