using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;

namespace TurnoDeNoche
{
	public sealed class PerfRunner : MonoBehaviour
	{
		private sealed class Phase
		{
			public string name;

			public int index;

			public readonly List<float> ms = new List<float>(4096);

			public readonly List<float> cpu = new List<float>(4096);

			public readonly List<float> gpu = new List<float>(4096);

			public readonly List<float> allocKb = new List<float>(4096);

			public float load = -1f;

			public int gcCollections;

			public bool hasMem;

			public long monoUsed;

			public long monoHeap;

			public long totalAlloc;

			public long totalReserved;

			public long gfx;

			public long systemUsed;

			public readonly List<string> notes = new List<string>();
		}

		private struct Sample
		{
			public int phase;

			public float t;

			public float ms;

			public float cpu;

			public float gpu;

			public float allocKb;

			public float mainThread;

			public float renderThread;

			public bool super;

			public bool gc;
		}

		private sealed class IdleSource : ICommandSource
		{
			public FighterCommand Read(Fighter self, float dt)
			{
				return default;
			}

			public void ResetSource()
			{
			}
		}

		private struct Snap
		{
			public long mono;

			public long total;

			public long gfx;

			public int gos;

			public int sources;

			public int playing;

			public int particles;

			public int systemsAlive;

			public int trails;

			public int meshes;

			public int materials;

			public int maxSameClip;

			public override string ToString()
			{
				return $"mono {(float)mono / 1048576f:0.0} MB · total {(float)total / 1048576f:0.0} MB · gráficos {(float)gfx / 1048576f:0.0} MB · objetos {gos} · " + $"AudioSource {sources} (sonando {playing}, máx. mismo clip {maxSameClip}) · partículas vivas {particles} en {systemsAlive} sistemas · " + $"estelas emitiendo {trails} · mallas {meshes} · materiales {materials}";
			}

			public string Diff(Snap b)
			{
				return $"mono {(float)(mono - b.mono) / 1048576f:+0.0;-0.0} MB · total {(float)(total - b.total) / 1048576f:+0.0;-0.0} MB · objetos {gos - b.gos:+0;-0} · " + $"AudioSource {sources - b.sources:+0;-0} · mallas {meshes - b.meshes:+0;-0} · materiales {materials - b.materials:+0;-0}";
			}
		}

		private readonly List<Phase> phases = new List<Phase>();

		private readonly List<Sample> samples = new List<Sample>(65536);

		private Phase cur;

		private readonly FrameTiming[] timings = new FrameTiming[1];

		private float t0;

		private readonly Dictionary<string, float> firstSuperSpike = new Dictionary<string, float>();

		private string firstSuperWatch;

		private float firstSuperUntil;

		private readonly List<string> leakLines = new List<string>();

		private bool quick;

		private ProfilerRecorder gcAllocRecorder;

		private ProfilerRecorder systemUsedRecorder;

		private long lastThreadBytes = -1L;

		private long lastMonoUsed = -1L;

		private int lastGcCount;

		private bool recorderHasData;

		private bool threadHasData;

		private readonly List<float> allocThread = new List<float>(65536);

		private readonly List<float> allocMono = new List<float>(65536);

		private readonly List<float> allocRecorder = new List<float>(65536);

		private void OnEnable()
		{
			gcAllocRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
			systemUsedRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
			lastGcCount = GC.CollectionCount(0);
		}

		private void OnDisable()
		{
			gcAllocRecorder.Dispose();
			systemUsedRecorder.Dispose();
		}

		private void Update()
		{
			float item = 0f;
			if (gcAllocRecorder.Valid)
			{
				long lastValue = gcAllocRecorder.LastValue;
				if (lastValue > 0)
				{
					recorderHasData = true;
				}
				item = (float)lastValue / 1024f;
			}
			long allocatedBytesForCurrentThread = GC.GetAllocatedBytesForCurrentThread();
			float item2 = 0f;
			if (lastThreadBytes >= 0 && allocatedBytesForCurrentThread >= lastThreadBytes)
			{
				item2 = (float)(allocatedBytesForCurrentThread - lastThreadBytes) / 1024f;
				if (allocatedBytesForCurrentThread != lastThreadBytes)
				{
					threadHasData = true;
				}
			}
			lastThreadBytes = allocatedBytesForCurrentThread;
			long monoUsedSizeLong = Profiler.GetMonoUsedSizeLong();
			int num = GC.CollectionCount(0);
			bool flag = num != lastGcCount;
			float item3 = ((lastMonoUsed >= 0 && !flag && monoUsedSizeLong > lastMonoUsed) ? ((float)(monoUsedSizeLong - lastMonoUsed) / 1024f) : 0f);
			lastMonoUsed = monoUsedSizeLong;
			lastGcCount = num;
			if (cur == null)
			{
				return;
			}
			float num2 = Time.unscaledDeltaTime * 1000f;
			FrameTimingManager.CaptureFrameTimings();
			float num3 = 0f;
			float num4 = 0f;
			float mainThread = 0f;
			float renderThread = 0f;
			if (FrameTimingManager.GetLatestTimings(1u, timings) != 0)
			{
				num3 = (float)timings[0].cpuFrameTime;
				num4 = (float)timings[0].gpuFrameTime;
				renderThread = (float)timings[0].cpuRenderThreadFrameTime;
				double cpuMainThreadFrameTime = timings[0].cpuMainThreadFrameTime;
				if (cpuMainThreadFrameTime > 0.0)
				{
					mainThread = (float)Math.Max(0.0, cpuMainThreadFrameTime - timings[0].cpuMainThreadPresentWaitTime);
				}
			}
			cur.ms.Add(num2);
			if (num3 > 0f)
			{
				cur.cpu.Add(num3);
			}
			if (num4 > 0f)
			{
				cur.gpu.Add(num4);
			}
			if (flag)
			{
				cur.gcCollections++;
			}
			allocRecorder.Add(item);
			allocThread.Add(item2);
			allocMono.Add(item3);
			CombatDirector instance = CombatDirector.Instance;
			bool super = instance != null && instance.SuperSequenceActive;
			samples.Add(new Sample
			{
				phase = cur.index,
				t = Time.realtimeSinceStartup - t0,
				ms = num2,
				cpu = num3,
				gpu = num4,
				super = super,
				gc = flag,
				mainThread = mainThread,
				renderThread = renderThread
			});
			if (firstSuperWatch != null)
			{
				if (Time.realtimeSinceStartup <= firstSuperUntil)
				{
					firstSuperSpike.TryGetValue(firstSuperWatch, out var value);
					firstSuperSpike[firstSuperWatch] = Mathf.Max(value, num2);
				}
				else
				{
					firstSuperWatch = null;
				}
			}
		}

		private Phase Begin(string name)
		{
			cur = new Phase
			{
				name = name,
				index = phases.Count
			};
			phases.Add(cur);
			return cur;
		}

		private void End()
		{
			if (cur != null)
			{
				RecordMemory(cur);
			}
			cur = null;
		}

		private void RecordMemory(Phase p)
		{
			p.hasMem = true;
			p.monoUsed = Profiler.GetMonoUsedSizeLong();
			p.monoHeap = Profiler.GetMonoHeapSizeLong();
			p.totalAlloc = Profiler.GetTotalAllocatedMemoryLong();
			p.totalReserved = Profiler.GetTotalReservedMemoryLong();
			p.gfx = Profiler.GetAllocatedMemoryForGraphicsDriver();
			p.systemUsed = (systemUsedRecorder.Valid ? systemUsedRecorder.LastValue : 0);
		}

		private static IEnumerator Seconds(float s)
		{
			float end = Time.realtimeSinceStartup + s;
			while (Time.realtimeSinceStartup < end)
			{
				yield return null;
			}
		}

		private static IEnumerator Until(Func<bool> cond, float timeout)
		{
			float end = Time.realtimeSinceStartup + timeout;
			while (Time.realtimeSinceStartup < end)
			{
				bool flag;
				try
				{
					flag = cond();
				}
				catch
				{
					flag = false;
				}
				if (flag)
				{
					break;
				}
				yield return null;
			}
		}

		private IEnumerator Start()
		{
			t0 = Time.realtimeSinceStartup;
			quick = Environment.GetCommandLineArgs().Any((string a) => a.Equals("-rapido", StringComparison.OrdinalIgnoreCase));
			string dir = GameRoot.OutputDir;
			Directory.CreateDirectory(dir);
			yield return Until(() => MenuFlow.Current != null && !SceneLoader.Busy, 60f);
			float boot = Time.realtimeSinceStartup;
			Phase phase = Begin("Arranque");
			End();
			phase.load = boot;
			yield return Seconds(2f);
			Begin("Menú (hangar 3D)");
			yield return Seconds(quick ? 4f : 8f);
			End();
			yield return TestInput.Tap(Key.Enter);
			yield return Seconds(1.2f);
			Begin("Selección de robot");
			yield return Seconds(quick ? 3f : 5f);
			End();
			string text = GameRoot.Arg("-arena");
			string[] array = ((text == null) ? new string[3] { "astillero", "taller", "estacion" } : new string[1] { text });
			string[] array2 = array;
			Phase p;
			float nextFill;
			foreach (string text2 in array2)
			{
				p = Begin("Combate · " + text2);
				cur = null;
				float loadStart = Time.realtimeSinceStartup;
				yield return LoadFight(text2);
				p.load = Time.realtimeSinceStartup - loadStart;
				MatchSetup m = MatchSetup.Current;
				if (m == null)
				{
					p.notes.Add("la arena no cargó");
					continue;
				}
				HookFirstSuper(m.Director);
				cur = p;
				float fightEnd = Time.realtimeSinceStartup + (quick ? 14f : 30f);
				nextFill = Time.realtimeSinceStartup + 2f;
				int supers = 0;
				m.Director.SuperStarted += (Fighter f, SuperData s) =>
				{
					supers++;
				};
				while (Time.realtimeSinceStartup < fightEnd)
				{
					if (Time.realtimeSinceStartup >= nextFill)
					{
						Fighter[] fighters = m.Fighters;
						foreach (Fighter fighter in fighters)
						{
							if (!fighter.SuperReady)
							{
								fighter.FillSuper();
							}
						}
						nextFill = Time.realtimeSinceStartup + 4f;
					}
					KeepAlive(m);
					yield return null;
				}
				End();
				p.notes.Add($"súper lanzados: {supers}");
			}
			MatchSetup current = MatchSetup.Current;
			if (current != null)
			{
				p = Begin("KO");
				CombatDirector director = current.Director;
				bool ended = false;
				director.RoundEnded += (int w, RoundEndReason r) =>
				{
					ended = true;
				};
				current.Fighters[1].DebugSetHealth(1f);
				current.Fighters[0].FillSuper();
				yield return Until(() => ended, 15f);
				yield return Seconds(2.5f);
				End();
				p.notes.Add(ended ? "ronda terminada por KO" : "no hubo KO en 15 s");
			}
			p = Begin("Revanchas ×10");
			cur = null;
			nextFill = Time.realtimeSinceStartup;
			yield return LoadFight("astillero");
			p.load = Time.realtimeSinceStartup - nextFill;
			MatchSetup m2 = MatchSetup.Current;
			if (m2 != null)
			{
				yield return Seconds(3f);
				Snap baseline = Snapshot();
				List<string> list = leakLines;
				Snap snap = baseline;
				list.Add("antes  · " + snap.ToString());
				Snap snap2 = baseline;
				for (int num = 1; num <= 10; num++)
				{
					m2.Rematch();
					ResetSources(m2);
					yield return Until(() => m2.Director.Phase == RoundPhase.Combate, 10f);
					cur = p;
					float fightEnd = Time.realtimeSinceStartup + (quick ? 5f : 9f);
					float loadStart = Time.realtimeSinceStartup + 0.5f;
					Fighter[] fighters;
					while (Time.realtimeSinceStartup < fightEnd)
					{
						if (Time.realtimeSinceStartup >= loadStart)
						{
							fighters = m2.Fighters;
							foreach (Fighter fighter2 in fighters)
							{
								if (!fighter2.SuperReady)
								{
									fighter2.FillSuper();
								}
							}
							loadStart = Time.realtimeSinceStartup + 3f;
						}
						KeepAlive(m2);
						yield return null;
					}
					End();
					m2.Rematch();
					fighters = m2.Fighters;
					foreach (Fighter obj in fighters)
					{
						obj.DebugSetHealth(obj.MaxHealth);
					}
					m2.Director.SetSource(0, new IdleSource());
					m2.Director.SetSource(1, new IdleSource());
					yield return Seconds(1.5f);
					GC.Collect();
					yield return null;
					snap2 = Snapshot();
					List<string> list2 = leakLines;
					string text3 = $"rev {num,2} · ";
					snap = snap2;
					list2.Add(text3 + snap.ToString());
				}
				leakLines.Add("crecimiento total: " + snap2.Diff(baseline));
			}
			WriteReport(dir, boot);
			Application.Quit();
		}

		private static void ResetSources(MatchSetup m)
		{
			int tickCount = Environment.TickCount;
			m.Director.SetSource(0, new AIBrain(AIDifficulty.Dificil, tickCount));
			m.Director.SetSource(1, new AIBrain(AIDifficulty.Dificil, tickCount + 17));
			m.Director.InfiniteTime = true;
		}

		private static void KeepAlive(MatchSetup m)
		{
			CombatDirector director = m.Director;
			if (director.SuperSequenceActive)
			{
				return;
			}
			Fighter[] fighters = m.Fighters;
			foreach (Fighter fighter in fighters)
			{
				if (fighter.Health < (float)fighter.MaxHealth * 0.25f && !fighter.IsKO)
				{
					fighter.DebugSetHealth(fighter.MaxHealth);
				}
			}
			if (director.Phase == RoundPhase.FinPartida || (m.Results != null && m.Results.IsOpen))
			{
				m.Rematch();
				ResetSources(m);
			}
		}

		private IEnumerator LoadFight(string arena)
		{
			Session.Mode = MatchMode.VersusIA;
			Session.Robots = new string[2]
			{
				GameRoot.Arg("-robot1") ?? "vertice",
				GameRoot.Arg("-robot2") ?? "remache"
			};
			Session.Configured = true;
			Session.ShowIntro = false;
			Session.Difficulty = AIDifficulty.Dificil;
			ArenaDef arenaDef = GameCatalog.I.Arena(arena);
			AsyncOperation op = SceneManager.LoadSceneAsync((arenaDef != null) ? arenaDef.escena : "Astillero");
			while (op != null && !op.isDone)
			{
				yield return null;
			}
			yield return Until(() => MatchSetup.Current != null && MatchSetup.Current.Director != null, 30f);
			MatchSetup m = MatchSetup.Current;
			if (m == null)
			{
				yield break;
			}
			string[] commandLineArgs = Environment.GetCommandLineArgs();
			if (commandLineArgs.Contains("-sinlucesdecor"))
			{
				Light[] array = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
				foreach (Light light in array)
				{
					if (light.name.StartsWith("Astillero_Luz_") || light.name.StartsWith("Taller_Luz_") || light.name.StartsWith("Estacion_Luz_"))
					{
						light.gameObject.SetActive(value: false);
					}
				}
			}
			if (commandLineArgs.Contains("-sindecor"))
			{
				string[] array2 = new string[3] { "Ambientacion_Dique", "Taller_Decorado", "Estacion_Decor" };
				for (int num = 0; num < array2.Length; num++)
				{
					GameObject gameObject = GameObject.Find(array2[num]);
					if (gameObject != null)
					{
						gameObject.SetActive(value: false);
					}
				}
			}
			if (commandLineArgs.Contains("-sinhud") && m.Hud != null)
			{
				m.Hud.SetVisible(on: false);
			}
			ResetSources(m);
			yield return Until(() => m.Director.Phase == RoundPhase.Combate, 15f);
		}

		private void HookFirstSuper(CombatDirector d)
		{
			d.SuperStarted += (Fighter f, SuperData s) =>
			{
				string nombre = f.data.nombre;
				if (!firstSuperSpike.ContainsKey(nombre))
				{
					firstSuperSpike[nombre] = 0f;
					firstSuperWatch = nombre;
					firstSuperUntil = Time.realtimeSinceStartup + 0.8f;
				}
			};
			d.SuperSequenceStarted += (Fighter a, Fighter v, SuperData s) =>
			{
				string key = a.data.nombre + " (secuencia)";
				if (!firstSuperSpike.ContainsKey(key))
				{
					firstSuperSpike[key] = 0f;
					firstSuperWatch = key;
					firstSuperUntil = Time.realtimeSinceStartup + 2.6f;
				}
			};
		}

		private static Snap Snapshot()
		{
			Snap result = new Snap
			{
				mono = Profiler.GetMonoUsedSizeLong(),
				total = Profiler.GetTotalAllocatedMemoryLong(),
				gfx = Profiler.GetAllocatedMemoryForGraphicsDriver(),
				gos = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length,
				meshes = Resources.FindObjectsOfTypeAll<Mesh>().Length,
				materials = Resources.FindObjectsOfTypeAll<Material>().Length
			};
			AudioSource[] array = UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
			result.sources = array.Length;
			Dictionary<AudioClip, int> dictionary = new Dictionary<AudioClip, int>();
			AudioSource[] array2 = array;
			foreach (AudioSource audioSource in array2)
			{
				if (audioSource.isPlaying)
				{
					result.playing++;
					if (!(audioSource.clip == null) && !audioSource.loop)
					{
						dictionary.TryGetValue(audioSource.clip, out var value);
						dictionary[audioSource.clip] = value + 1;
					}
				}
			}
			result.maxSameClip = ((dictionary.Count > 0) ? dictionary.Values.Max() : 0);
			GameObject gameObject = GameObject.Find("Efectos");
			if (gameObject != null)
			{
				ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					int particleCount = componentsInChildren[i].particleCount;
					if (particleCount > 0)
					{
						result.particles += particleCount;
						result.systemsAlive++;
					}
				}
			}
			TrailRenderer[] array3 = UnityEngine.Object.FindObjectsByType<TrailRenderer>(FindObjectsSortMode.None);
			for (int i = 0; i < array3.Length; i++)
			{
				if (array3[i].emitting)
				{
					result.trails++;
				}
			}
			return result;
		}

		private static float Pct(List<float> v, float p)
		{
			if (v.Count == 0)
			{
				return 0f;
			}
			List<float> list = v.OrderBy((float x) => x).ToList();
			return list[Mathf.Clamp(Mathf.FloorToInt(p * (float)(list.Count - 1)), 0, list.Count - 1)];
		}

		private static float MB(long b)
		{
			return (float)b / 1048576f;
		}

		private static string AvgP95(List<float> v)
		{
			if (v.Count <= 0)
			{
				return "- | -";
			}
			return $"{v.Average():0.00} | {Pct(v, 0.95f):0.00}";
		}

		private string ResolveAllocSource()
		{
			List<float> list;
			string result;
			if (recorderHasData)
			{
				list = allocRecorder;
				result = "contador «GC Allocated In Frame» (compilación de desarrollo)";
			}
			else if (threadHasData)
			{
				list = allocThread;
				result = "bytes asignados por el hilo principal (GC.GetAllocatedBytesForCurrentThread)";
			}
			else
			{
				list = allocMono;
				result = "crecimiento del montón de Mono entre fotogramas sin recolección (aproximado, por defecto)";
			}
			int num = Mathf.Min(list.Count, samples.Count);
			for (int i = 0; i < num; i++)
			{
				Sample value = samples[i];
				value.allocKb = list[i];
				samples[i] = value;
				if (value.phase >= 0 && value.phase < phases.Count)
				{
					phases[value.phase].allocKb.Add(list[i]);
				}
			}
			return result;
		}

		private void WriteReport(string dir, float boot)
		{
			string value = ResolveAllocSource();
			string text = GraphicsProfiles.Names[GraphicsProfiles.Current];
			string text2 = text.ToLowerInvariant();
			SettingsData data = SettingsStore.Data;
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("PERFIL DE RENDIMIENTO POR FASES · IRON FIGHTERS\n\n");
			stringBuilder.Append($"CPU: {SystemInfo.processorType} ({SystemInfo.processorCount} hilos) · RAM {SystemInfo.systemMemorySize} MB\n");
			stringBuilder.Append($"GPU: {SystemInfo.graphicsDeviceName} · {SystemInfo.graphicsDeviceVersion} · {SystemInfo.graphicsMemorySize} MB\n");
			stringBuilder.Append($"Resolución: {Screen.width}x{Screen.height} · perfil {text} · render {GraphicsProfiles.RenderPercent:0.#} % " + $"(perfil {GraphicsProfiles.ResolutionPercent[GraphicsProfiles.Current]:0.#} % × escala {data.escalaRender:0.00}) · " + $"vSync {QualitySettings.vSyncCount} · límite {Application.targetFrameRate} · " + $"refresco {Screen.currentResolution.refreshRateRatio.value:0.#} Hz · escala dinámica {DynamicResolutionHandler.instance?.GetCurrentScale() ?? 1f:0.00}\n");
			stringBuilder.Append("Compilación: " + (Debug.isDebugBuild ? "desarrollo" : "final") + " · GC incremental " + (GarbageCollector.isIncremental ? "sí" : "no") + "\n\n");
			stringBuilder.Append($"Arranque hasta el primer fotograma del menú: {boot:0.00} s\n\n");
			stringBuilder.Append("fase | carga s | fotogramas | media ms | p50 | p95 | p99 | máx | >16,7 ms | >33 ms | CPU p95 | GPU p95\n");
			foreach (Phase phase in phases)
			{
				if (phase.ms.Count == 0)
				{
					if (phase.load >= 0f && phase.name != "Arranque")
					{
						stringBuilder.Append($"{phase.name} | {phase.load:0.00} | (sin medida)\n");
					}
					continue;
				}
				float num = phase.ms.Average();
				int num2 = phase.ms.Count((float x) => x > 16.9f);
				int num3 = phase.ms.Count((float x) => x > 33.4f);
				stringBuilder.Append(string.Format("{0} | {1} | {2} | {3:0.00} ({4:0.0} FPS) | {5:0.00} | {6:0.00} | ", phase.name, (phase.load >= 0f) ? phase.load.ToString("0.00") : "-", phase.ms.Count, num, 1000f / num, Pct(phase.ms, 0.5f), Pct(phase.ms, 0.95f)) + $"{Pct(phase.ms, 0.99f):0.00} | {phase.ms.Max():0.00} | {num2} ({100f * (float)num2 / (float)phase.ms.Count:0.0} %) | {num3} | " + ((phase.cpu.Count > 0) ? Pct(phase.cpu, 0.95f).ToString("0.00") : "-") + " | " + ((phase.gpu.Count > 0) ? Pct(phase.gpu, 0.95f).ToString("0.00") : "-") + "\n");
				foreach (string note in phase.notes)
				{
					stringBuilder.Append("    · ").Append(note).Append('\n');
				}
			}
			stringBuilder.Append("\nMemoria y GC por fase (memoria al cerrar la fase; asignación por fotograma: ").Append(value).Append("):\n");
			stringBuilder.Append("fase | GC KB/fotograma media | p95 | máx | fotogramas con asignación | recolecciones | mono usado MB | montón mono MB | total asignado MB | total reservado MB | sistema MB | gráficos MB\n");
			foreach (Phase phase2 in phases)
			{
				if ((phase2.ms.Count != 0 || phase2.hasMem) && !(phase2.name == "Arranque"))
				{
					List<float> allocKb = phase2.allocKb;
					string text3 = ((allocKb.Count > 0) ? $"{allocKb.Average():0.00} | {Pct(allocKb, 0.95f):0.00} | {allocKb.Max():0.0} | {allocKb.Count((float x) => x > 0.01f)} de {allocKb.Count}" : "- | - | - | -");
					string text4 = (phase2.hasMem ? string.Format("{0:0.0} | {1:0.0} | {2:0.0} | {3:0.0} | {4} | {5:0.0}", MB(phase2.monoUsed), MB(phase2.monoHeap), MB(phase2.totalAlloc), MB(phase2.totalReserved), (phase2.systemUsed > 0) ? MB(phase2.systemUsed).ToString("0.0") : "-", MB(phase2.gfx)) : "- | - | - | - | - | -");
					stringBuilder.Append($"{phase2.name} | {text3} | {phase2.gcCollections} | {text4}\n");
				}
			}
			stringBuilder.Append("\nPrimer uso de cada súper (fotograma más lento en la ventana inicial):\n");
			foreach (KeyValuePair<string, float> item in firstSuperSpike)
			{
				stringBuilder.Append($"  {item.Key}: {item.Value:0.00} ms\n");
			}
			stringBuilder.Append("\nFotogramas más lentos (>25 ms; t · fase · ms · súper · recolección en ese fotograma · KB asignados · CPU/GPU de los 3 siguientes):\n");
			List<int> list = (from i in (from i in Enumerable.Range(0, samples.Count)
					where samples[i].ms > 25f
					orderby samples[i].ms descending
					select i).Take(12)
				orderby i
				select i).ToList();
			if (list.Count == 0)
			{
				stringBuilder.Append("  ninguno\n");
			}
			foreach (int item2 in list)
			{
				Sample sample = samples[item2];
				StringBuilder stringBuilder2 = new StringBuilder();
				for (int num4 = 1; num4 <= 3 && item2 + num4 < samples.Count; num4++)
				{
					stringBuilder2.Append((num4 > 1) ? ", " : "").Append(samples[item2 + num4].cpu.ToString("0.0")).Append('/')
						.Append(samples[item2 + num4].gpu.ToString("0.0"));
				}
				string text5 = ((sample.phase >= 0 && sample.phase < phases.Count) ? phases[sample.phase].name : "?");
				stringBuilder.Append(string.Format("  {0:0.000} s · {1} · {2:0.00} ms · súper {3} · GC {4} · {5:0.0} KB · {6}\n", sample.t, text5, sample.ms, sample.super ? "sí" : "no", sample.gc ? "sí" : "no", sample.allocKb, stringBuilder2));
			}
			stringBuilder.Append("\nRevanchas (tras cada revancha + 1,5 s quieto + GC):\n");
			foreach (string leakLine in leakLines)
			{
				stringBuilder.Append("  ").Append(leakLine).Append('\n');
			}
			stringBuilder.Append("\nCarga de CPU y GPU por fase, en ms (FrameTimingManager; hilo principal sin la espera de presentación; solo cuentan los fotogramas con dato mayor que 0; «-» = no disponible):\n");
			stringBuilder.Append("fase | principal media | principal p95 | render media | render p95 | GPU media | GPU p95 | fotogramas con dato (principal/render/GPU de total)\n");
			foreach (Phase p in phases)
			{
				if (p.ms.Count != 0)
				{
					List<float> list2 = (from x in samples
						where x.phase == p.index && x.mainThread > 0f
						select x.mainThread).ToList();
					List<float> list3 = (from x in samples
						where x.phase == p.index && x.renderThread > 0f
						select x.renderThread).ToList();
					stringBuilder.Append($"{p.name} | {AvgP95(list2)} | {AvgP95(list3)} | {AvgP95(p.gpu)} | {list2.Count}/{list3.Count}/{p.gpu.Count} de {p.ms.Count}\n");
				}
			}
			stringBuilder.Append("\nObjetivo: 60 FPS estables (16,7 ms) a 1080p con el perfil Medio.\n");
			StringBuilder stringBuilder3 = new StringBuilder(samples.Count * 48 + 64);
			stringBuilder3.Append("fase;t_s;frame_ms;cpu_ms;gpu_ms;super;gc_kb;gc_recoleccion\n");
			CultureInfo invariantCulture = CultureInfo.InvariantCulture;
			foreach (Sample sample2 in samples)
			{
				string value2 = ((sample2.phase >= 0 && sample2.phase < phases.Count) ? phases[sample2.phase].name : "?");
				stringBuilder3.Append(value2).Append(';').Append(sample2.t.ToString("0.000", invariantCulture))
					.Append(';')
					.Append(sample2.ms.ToString("0.00", invariantCulture))
					.Append(';')
					.Append(sample2.cpu.ToString("0.00", invariantCulture))
					.Append(';')
					.Append(sample2.gpu.ToString("0.00", invariantCulture))
					.Append(';')
					.Append(sample2.super ? 1 : 0)
					.Append(';')
					.Append(sample2.allocKb.ToString("0.00", invariantCulture))
					.Append(';')
					.Append(sample2.gc ? 1 : 0)
					.Append('\n');
			}
			File.WriteAllText(Path.Combine(dir, "rendimiento_" + text2 + ".txt"), stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			File.WriteAllText(Path.Combine(dir, "rendimiento_" + text2 + ".csv"), stringBuilder3.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			Debug.Log(stringBuilder.ToString());
		}
	}
}
