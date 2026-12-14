using System;
using System.Collections.Generic;
using UnityEngine;

namespace TurnoDeNoche
{
	public sealed class ArenaLife : MonoBehaviour
	{
		[Serializable]
		public sealed class Grua
		{
			public Transform giro;

			public Transform carro;

			public Transform gancho;

			[Tooltip("Grados de giro a cada lado del reposo.")]
			public float giroMax = 18f;

			public float periodoGiro = 80f;

			public float recorridoCarro = 5f;

			public float periodoCarro = 47f;

			public Light baliza;

			public string sonido = "Amb_Grua";

			[NonSerialized]
			public AudioHub.LoopHandle bucle;

			[NonSerialized]
			public float carroPrev;
		}

		[Serializable]
		public sealed class Soldadura
		{
			public Transform punto;

			public Light luz;

			public float intensidad = 6000f;

			public Vector2 pausa = new Vector2(2.5f, 7f);

			public Vector2 rafaga = new Vector2(0.8f, 2.6f);

			[NonSerialized]
			public float timer;

			[NonSerialized]
			public bool activa;

			[NonSerialized]
			public float chispa;

			[NonSerialized]
			public AudioHub.LoopHandle bucle;
		}

		[Serializable]
		public sealed class Prensa
		{
			public Transform pison;

			public float carrera = 0.9f;

			public float periodo = 3.4f;

			[Range(0f, 1f)]
			public float fase;

			public float volumen = 0.55f;

			[NonSerialized]
			public Vector3 reposo;

			[NonSerialized]
			public bool golpeo;
		}

		[Serializable]
		public sealed class Tren
		{
			public Transform tren;

			public Vector3 desde;

			public Vector3 hasta;

			public float duracion = 11f;

			public Vector2 espera = new Vector2(16f, 28f);

			public Light faro;

			[NonSerialized]
			public float timer;

			[NonSerialized]
			public float t = -1f;

			[NonSerialized]
			public AudioHub.LoopHandle bucle;
		}

		[Serializable]
		public sealed class Parpadeo
		{
			public Light luz;

			[Range(0f, 0.2f)]
			public float probabilidad = 0.015f;

			[NonSerialized]
			public float baseIntensidad = -1f;

			[NonSerialized]
			public float apagadaHasta;
		}

		[Serializable]
		public sealed class Vapor
		{
			public Transform salida;

			public Vector2 intervalo = new Vector2(3f, 8f);

			public float fuerza = 0.5f;

			[NonSerialized]
			public float timer;
		}

		[Serializable]
		public sealed class Brasa
		{
			public Light luz;

			[Range(0f, 0.5f)]
			public float variacion = 0.15f;

			public float velocidad = 0.45f;

			[NonSerialized]
			public float baseIntensidad = -1f;

			[NonSerialized]
			public float ruido;
		}

		[Serializable]
		public sealed class Senal
		{
			public Light luz;

			public GameObject lente;

			public float periodo = 1.1f;

			[Range(0f, 1f)]
			public float fase;

			[NonSerialized]
			public int estado = -1;
		}

		public Grua[] gruas = Array.Empty<Grua>();

		public Soldadura[] soldaduras = Array.Empty<Soldadura>();

		public Prensa[] prensas = Array.Empty<Prensa>();

		public Tren[] trenes = Array.Empty<Tren>();

		public Parpadeo[] parpadeos = Array.Empty<Parpadeo>();

		public Vapor[] vapores = Array.Empty<Vapor>();

		public Brasa[] brasas = Array.Empty<Brasa>();

		public Senal[] senales = Array.Empty<Senal>();

		[Tooltip("Semilla fija: la captura y las pruebas ven siempre el mismo fondo.")]
		public int semilla = 31;

		[Tooltip("Centro del área de combate (el vapor no se emite en la línea cámara → centro).")]
		public Vector3 centroRing = new Vector3(0f, 1f, 0f);

		[Tooltip("Distancia mínima de una boca de vapor a la cámara y a su línea de visión al centro.")]
		public float margenCamara = 4f;

		public float margenLinea = 2.5f;

		private System.Random rng;

		private float time;

		private int perfil = 1;

		private bool super;

		private readonly List<AudioHub.LoopHandle> loops = new List<AudioHub.LoopHandle>();

		private float R(Vector2 range)
		{
			return Mathf.Lerp(range.x, range.y, (float)rng.NextDouble());
		}

		private void Start()
		{
			rng = new System.Random(semilla);
			perfil = GraphicsProfiles.Current;
			Grua[] array = gruas;
			foreach (Grua grua in array)
			{
				if (grua.carro != null)
				{
					grua.carroPrev = grua.carro.localPosition.x;
				}
				if (grua.giro != null && !string.IsNullOrEmpty(grua.sonido))
				{
					Track(grua.bucle = AudioHub.I.StartLoop(grua.sonido, grua.giro, 0f, 1f, SoundCat.Ambiente, 0.85f));
				}
			}
			Soldadura[] array2 = soldaduras;
			foreach (Soldadura soldadura in array2)
			{
				soldadura.timer = R(soldadura.pausa) * 0.5f;
				if (soldadura.luz != null)
				{
					soldadura.luz.enabled = false;
				}
				if (soldadura.punto != null)
				{
					Track(soldadura.bucle = AudioHub.I.StartLoop("Amb_Soldadura", soldadura.punto, 0f, 1f, SoundCat.Ambiente, 0.9f));
				}
			}
			Prensa[] array3 = prensas;
			foreach (Prensa prensa in array3)
			{
				if (prensa.pison != null)
				{
					prensa.reposo = prensa.pison.localPosition;
				}
			}
			Tren[] array4 = trenes;
			foreach (Tren tren in array4)
			{
				tren.timer = R(tren.espera) * 0.35f;
				tren.t = -1f;
				if (!(tren.tren == null))
				{
					tren.tren.localPosition = tren.desde;
					if (tren.faro != null)
					{
						tren.faro.enabled = false;
					}
					tren.tren.gameObject.SetActive(value: false);
				}
			}
			Vapor[] array5 = vapores;
			foreach (Vapor vapor in array5)
			{
				vapor.timer = R(vapor.intervalo);
			}
			for (int j = 0; j < brasas.Length; j++)
			{
				Brasa brasa = brasas[j];
				brasa.ruido = 13.7f * (float)(j + 1);
				if (brasa.luz != null)
				{
					brasa.baseIntensidad = brasa.luz.intensity;
				}
			}
		}

		private void Track(AudioHub.LoopHandle h)
		{
			if (h != null)
			{
				loops.Add(h);
			}
		}

		private void OnDestroy()
		{
			if (!AudioHub.Exists)
			{
				return;
			}
			foreach (AudioHub.LoopHandle loop in loops)
			{
				AudioHub.I.StopLoop(loop);
			}
			loops.Clear();
		}

		private void Update()
		{
			float deltaTime = Time.deltaTime;
			if (!(deltaTime <= 0f))
			{
				time += deltaTime;
				perfil = GraphicsProfiles.Current;
				CombatDirector instance = CombatDirector.Instance;
				super = instance != null && instance.SuperSequenceActive;
				Grua[] array = gruas;
				foreach (Grua g in array)
				{
					TickCrane(g, deltaTime);
				}
				Soldadura[] array2 = soldaduras;
				foreach (Soldadura s in array2)
				{
					TickWelder(s, deltaTime);
				}
				Prensa[] array3 = prensas;
				foreach (Prensa p in array3)
				{
					TickPress(p);
				}
				Tren[] array4 = trenes;
				foreach (Tren t in array4)
				{
					TickTrain(t, deltaTime);
				}
				Parpadeo[] array5 = parpadeos;
				foreach (Parpadeo f in array5)
				{
					TickFlicker(f);
				}
				Brasa[] array6 = brasas;
				foreach (Brasa b in array6)
				{
					TickEmber(b);
				}
				Senal[] array7 = senales;
				foreach (Senal s2 in array7)
				{
					TickSignal(s2);
				}
				Vapor[] array8 = vapores;
				foreach (Vapor v in array8)
				{
					TickVapor(v, deltaTime);
				}
			}
		}

		private void TickVapor(Vapor v, float dt)
		{
			if (v.salida == null)
			{
				return;
			}
			v.timer -= dt;
			if (v.timer > 0f)
			{
				return;
			}
			v.timer = R(v.intervalo) * ((perfil == 0) ? 2f : 1f);
			if (!super)
			{
				Vector3 position = v.salida.position;
				if (!BlocksView(position))
				{
					Fx.I.Steam(position, v.salida.forward, v.fuerza);
				}
			}
		}

		private bool BlocksView(Vector3 pos)
		{
			Camera main = Camera.main;
			if (main == null)
			{
				return false;
			}
			Vector3 position = main.transform.position;
			Vector2 vector = new Vector2(pos.x, pos.z);
			Vector2 vector2 = new Vector2(position.x, position.z);
			Vector2 vector3 = new Vector2(centroRing.x, centroRing.z);
			if ((vector - vector2).sqrMagnitude < margenCamara * margenCamara)
			{
				return true;
			}
			Vector2 vector4 = vector3 - vector2;
			float sqrMagnitude = vector4.sqrMagnitude;
			if (sqrMagnitude < 0.0001f)
			{
				return false;
			}
			float num = Mathf.Clamp01(Vector2.Dot(vector - vector2, vector4) / sqrMagnitude);
			return (vector2 + vector4 * num - vector).sqrMagnitude < margenLinea * margenLinea;
		}

		private void TickCrane(Grua g, float dt)
		{
			if (g.giro != null)
			{
				float f = Mathf.Sin(time * MathF.PI * 2f / g.periodoGiro);
				float num = Mathf.Sign(f) * Mathf.SmoothStep(0f, 1f, Mathf.Abs(f));
				g.giro.localRotation = Quaternion.Euler(0f, num * g.giroMax, 0f);
			}
			float num2 = 0f;
			if (g.carro != null)
			{
				float num3 = Mathf.Sin(time * MathF.PI * 2f / g.periodoCarro + 1.3f);
				float num4 = Mathf.SmoothStep(-1f, 1f, num3 * 0.5f + 0.5f) * g.recorridoCarro * 0.5f;
				Vector3 localPosition = g.carro.localPosition;
				localPosition.x = num4;
				g.carro.localPosition = localPosition;
				num2 = Mathf.Abs(num4 - g.carroPrev) / dt;
				g.carroPrev = num4;
			}
			if (g.gancho != null)
			{
				float x = Mathf.Sin(time * 1.1f) * 2.5f + num2 * 3f;
				g.gancho.localRotation = Quaternion.Euler(x, 0f, Mathf.Sin(time * 0.7f) * 1.5f);
			}
			if (g.bucle != null)
			{
				g.bucle.Set(0.18f + Mathf.Clamp01(num2 * 2.5f) * 0.45f, 0.9f + Mathf.Clamp01(num2 * 2f) * 0.2f);
			}
			if (g.baliza != null)
			{
				bool flag = perfil > 0 && Mathf.Repeat(time, 1.6f) < 0.18f;
				if (g.baliza.enabled != flag)
				{
					g.baliza.enabled = flag;
				}
			}
		}

		private void TickWelder(Soldadura s, float dt)
		{
			if (s.punto == null)
			{
				return;
			}
			s.timer -= dt;
			if (s.timer <= 0f)
			{
				s.activa = !s.activa;
				s.timer = (s.activa ? R(s.rafaga) : R(s.pausa));
			}
			if (s.activa && !super)
			{
				float num = Mathf.PerlinNoise(time * 23f, s.punto.position.x);
				float num2 = 0.55f + 0.45f * num;
				if (s.luz != null)
				{
					bool flag = perfil > 0;
					if (s.luz.enabled != flag)
					{
						s.luz.enabled = flag;
					}
					if (flag)
					{
						s.luz.intensity = s.intensidad * num2 * SettingsStore.Data.destellos;
					}
				}
				s.chispa -= dt;
				if (s.chispa <= 0f)
				{
					s.chispa = (0.05f + (float)rng.NextDouble() * 0.12f) * ((perfil == 0) ? 2f : 1f);
					Fx.I.Weld(s.punto.position, 0.3f + 0.5f * num);
				}
				s.bucle?.Set(0.5f * num2, 0.95f + 0.1f * num);
			}
			else
			{
				if (s.luz != null && s.luz.enabled)
				{
					s.luz.enabled = false;
				}
				s.bucle?.Set(0f, 1f);
			}
		}

		private void TickPress(Prensa p)
		{
			if (p.pison == null)
			{
				return;
			}
			float num = Mathf.Repeat(time / p.periodo + p.fase, 1f);
			float num2 = ((num < 0.12f) ? Mathf.Pow(num / 0.12f, 2f) : ((num < 0.35f) ? 1f : ((!(num < 0.85f)) ? 0f : (1f - Mathf.SmoothStep(0f, 1f, (num - 0.35f) / 0.5f)))));
			p.pison.localPosition = p.reposo + Vector3.down * (p.carrera * num2);
			bool flag = num >= 0.12f && num < 0.35f;
			if (flag && !p.golpeo && !super)
			{
				Vector3 position = p.pison.position;
				AudioHub.I.Play("Amb_Prensa_Golpe", position, p.volumen, 1f, SoundCat.Ambiente, 0.9f, 160, 0.05f);
				Fx.I.Dust(position + Vector3.down * 0.3f, 0.35f);
				if (perfil > 0)
				{
					Fx.I.Steam(position + Vector3.up * 0.4f, Vector3.up, 0.25f);
				}
			}
			p.golpeo = flag;
		}

		private void TickTrain(Tren t, float dt)
		{
			if (t.tren == null)
			{
				return;
			}
			if (t.t < 0f)
			{
				t.timer -= dt;
				if (t.timer > 0f)
				{
					return;
				}
				t.t = 0f;
				t.tren.localPosition = t.desde;
				t.tren.gameObject.SetActive(value: true);
				if (t.faro != null)
				{
					t.faro.enabled = true;
				}
				if (t.bucle == null)
				{
					Track(t.bucle = AudioHub.I.StartLoop("Amb_Tren_Paso", t.tren, 0.1f, 1f, SoundCat.Ambiente, 0.95f, randomStart: false));
				}
			}
			t.t += dt / t.duracion;
			float t2 = t.t;
			t.tren.localPosition = Vector3.LerpUnclamped(t.desde, t.hasta, t2);
			t.bucle?.Set(0.75f * Mathf.Sin(Mathf.Clamp01(t2) * MathF.PI) + 0.1f, 0.95f + 0.05f * Mathf.Sin(t2 * 9f));
			if (!(t.t >= 1f))
			{
				return;
			}
			t.t = -1f;
			t.timer = R(t.espera);
			if (t.bucle != null)
			{
				loops.Remove(t.bucle);
				if (AudioHub.Exists)
				{
					AudioHub.I.StopLoop(t.bucle);
				}
				t.bucle = null;
			}
			if (t.faro != null)
			{
				t.faro.enabled = false;
			}
			t.tren.gameObject.SetActive(value: false);
		}

		private void TickFlicker(Parpadeo f)
		{
			if (f.luz == null)
			{
				return;
			}
			if (f.baseIntensidad < 0f)
			{
				f.baseIntensidad = f.luz.intensity;
			}
			if (time < f.apagadaHasta)
			{
				f.luz.intensity = f.baseIntensidad * (0.15f + 0.25f * Mathf.PerlinNoise(time * 40f, 0f));
				return;
			}
			f.luz.intensity = f.baseIntensidad;
			if (rng.NextDouble() < (double)(f.probabilidad * Time.deltaTime * 60f))
			{
				f.apagadaHasta = time + 0.04f + (float)rng.NextDouble() * 0.18f;
			}
		}

		private void TickEmber(Brasa b)
		{
			if (!(b.luz == null))
			{
				if (b.baseIntensidad < 0f)
				{
					b.baseIntensidad = b.luz.intensity;
				}
				float value = 0.65f * Mathf.PerlinNoise(time * b.velocidad, b.ruido) + 0.35f * Mathf.PerlinNoise(time * b.velocidad * 3.1f, b.ruido + 5.3f);
				b.luz.intensity = b.baseIntensidad * (1f - b.variacion * Mathf.Clamp01(value));
			}
		}

		private void TickSignal(Senal s)
		{
			float num = ((s.periodo > 0.05f) ? s.periodo : 0.05f);
			bool flag = Mathf.Repeat(time / num + s.fase, 1f) < 0.5f;
			int num2 = (flag ? 1 : 0);
			if (num2 != s.estado)
			{
				s.estado = num2;
				if (s.lente != null)
				{
					s.lente.SetActive(flag);
				}
			}
			if (s.luz != null)
			{
				bool flag2 = flag && perfil > 0;
				if (s.luz.enabled != flag2)
				{
					s.luz.enabled = flag2;
				}
			}
		}
	}
}
