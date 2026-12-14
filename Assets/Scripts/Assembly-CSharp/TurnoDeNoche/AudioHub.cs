using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TurnoDeNoche
{
	public sealed class AudioHub : MonoBehaviour
	{
		public readonly struct VoiceRef
		{
			public readonly AudioSource source;

			public readonly int serial;

			public bool IsValid
			{
				get
				{
					if (serial != 0)
					{
						return (object)source != null;
					}
					return false;
				}
			}

			public VoiceRef(AudioSource source, int serial)
			{
				this.source = source;
				this.serial = serial;
			}
		}

		private sealed class Group
		{
			public string name;

			public AudioClip[] clips;

			public int last = -1;

			public int maxVoices = 4;

			public float lastTime = -10f;

			public Vector3 lastPos;

			public bool robot;
		}

		private sealed class Voice
		{
			public AudioSource src;

			public SoundCat cat;

			public float baseVolume;

			public float started;

			public int startFrame;

			public int priority;

			public Transform follow;

			public bool following;

			public Group group;

			public int serial;

			public float endAt = -1f;

			public float endFade;

			public float gain = 1f;

			public float fadeSpeed;
		}

		public sealed class LoopHandle
		{
			public AudioSource src;

			public SoundCat cat;

			public float volume = 1f;

			public float pitch = 1f;

			public bool persistent;

			internal Transform follow;

			internal bool following;

			internal float gain = 1f;

			internal bool stopping;

			internal int startFrame;

			public void Set(float vol, float pit)
			{
				volume = vol;
				pitch = pit;
			}
		}

		private struct Delayed
		{
			public float at;

			public string group;

			public Vector3 pos;

			public float volume;

			public float pitch;

			public float spatial;

			public SoundCat cat;

			public int priority;

			public bool used;
		}

		private static AudioHub instance;

		public const int PrioSuper = 1;

		public const int PrioHeavyHit = 2;

		public const int PrioHit = 6;

		public const int PrioBlock = 8;

		public const int PrioLayer = 30;

		public const int PrioRobotAction = 70;

		public const int PrioStep = 100;

		public const int PrioServo = 130;

		public const int PrioAmbient = 170;

		private readonly Dictionary<string, Group> groups = new Dictionary<string, Group>();

		private readonly Dictionary<AudioClip, Group> clipGroups = new Dictionary<AudioClip, Group>();

		private readonly List<Voice> voices = new List<Voice>(48);

		private readonly Dictionary<AudioSource, Voice> voiceBySource = new Dictionary<AudioSource, Voice>(48);

		private readonly List<LoopHandle> loops = new List<LoopHandle>();

		private readonly List<AudioSource> freeLoopSources = new List<AudioSource>();

		private readonly Delayed[] delayed = new Delayed[32];

		private AudioSource musicA;

		private AudioSource musicB;

		private bool musicOnA = true;

		private string currentMusic;

		private float musicFade = 1f;

		private float musicFadeSpeed = 1f;

		private float duck = 1f;

		private float duckDepth = 1f;

		private float duckUntil;

		private float pauseGain = 1f;

		private System.Random rng = new System.Random(7);

		private int serialCounter;

		private AudioLimiter limiter;

		private float limiterCheckAt;

		private const int PoolSize = 48;

		private const int SoftCap = 36;

		private const int TargetDspBuffer = 256;

		private const int RealVoices = 64;

		private const int DefaultGroupVoices = 4;

		private const int MaxDelayed = 32;

		private const float DuplicateWindow = 0.03f;

		private const float DuplicateRadiusSq = 0.09f;

		private const float LoopFade = 0.08f;

		private const float StopFade = 0.04f;

		private const float StealFade = 0.025f;

		private const int MaxFreeLoopSources = 12;

		private const float MusicBus = 0.8f;

		private static readonly string[] RobotSuffixes = new string[17]
		{
			"_Paso", "_Contrapeso", "_ServoCorto", "_ServoBucle", "_Motor", "_Brazo", "_Arranque", "_Frenado", "_Giro", "_Guardia",
			"_Levantada", "_Esquiva", "_Desequilibrio", "_Hidraulica", "_Aterriza", "_Estabiliza", "_Victoria"
		};

		private readonly HashSet<string> missingLogged = new HashSet<string>();

		private VoiceRef stinger;

		public static AudioHub I
		{
			get
			{
				if (instance == null)
				{
					instance = new GameObject("Audio").AddComponent<AudioHub>();
					instance.Build();
				}
				return instance;
			}
		}

		public static bool Exists => instance != null;

		public float LimiterReductionDb
		{
			get
			{
				if (!(limiter != null))
				{
					return 0f;
				}
				return limiter.GainReductionDb;
			}
		}

		public static event Action<string, float> VoiceStarted;

		private void Build()
		{
			ConfigureOutput();
			UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
			LoadGroups();
			for (int i = 0; i < 48; i++)
			{
				GameObject obj = new GameObject("Voz" + i);
				obj.transform.SetParent(base.transform, worldPositionStays: false);
				AudioSource audioSource = obj.AddComponent<AudioSource>();
				audioSource.playOnAwake = false;
				audioSource.dopplerLevel = 0f;
				audioSource.rolloffMode = AudioRolloffMode.Linear;
				audioSource.minDistance = 5f;
				audioSource.maxDistance = 45f;
				audioSource.spread = 50f;
				Voice voice = new Voice
				{
					src = audioSource
				};
				voices.Add(voice);
				voiceBySource[audioSource] = voice;
			}
			musicA = MakeMusicSource("MusicaA");
			musicB = MakeMusicSource("MusicaB");
			SettingsStore.Changed += Refresh;
			SceneManager.sceneUnloaded += OnSceneUnloaded;
			SceneManager.sceneLoaded += OnSceneLoaded;
			AudioSettings.OnAudioConfigurationChanged += OnAudioConfigurationChanged;
			EnsureLimiter();
		}

		private void OnSceneUnloaded(Scene s)
		{
			StopAllEffects(includeAmbient: true);
			limiterCheckAt = 0f;
		}

		private void OnSceneLoaded(Scene s, LoadSceneMode m)
		{
			limiterCheckAt = 0f;
		}

		private void OnAudioConfigurationChanged(bool deviceWasChanged)
		{
			AudioSource audioSource = (musicOnA ? musicA : musicB);
			if (audioSource != null && audioSource.clip != null && !string.IsNullOrEmpty(currentMusic) && !audioSource.isPlaying)
			{
				audioSource.Play();
			}
			for (int i = 0; i < loops.Count; i++)
			{
				LoopHandle loopHandle = loops[i];
				if (loopHandle.src != null && !loopHandle.stopping && loopHandle.src.clip != null && !loopHandle.src.isPlaying)
				{
					loopHandle.src.Play();
				}
			}
			if (limiter != null)
			{
				limiter.ResetState();
			}
		}

		private static void ConfigureOutput()
		{
			try
			{
				AudioConfiguration configuration = AudioSettings.GetConfiguration();
				bool flag = false;
				if (configuration.dspBufferSize <= 0 || configuration.dspBufferSize > 256)
				{
					configuration.dspBufferSize = 256;
					flag = true;
				}
				if (configuration.numRealVoices < 64)
				{
					configuration.numRealVoices = 64;
					flag = true;
				}
				if (configuration.numVirtualVoices < configuration.numRealVoices * 2)
				{
					configuration.numVirtualVoices = Mathf.Max(512, configuration.numRealVoices * 2);
					flag = true;
				}
				if (flag && !AudioSettings.Reset(configuration))
				{
					Debug.LogWarning("[Audio] No se pudo aplicar el búfer DSP de baja latencia; se mantiene la configuración del proyecto.");
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[Audio] Configuración de salida no disponible: " + ex.Message);
			}
		}

		private void EnsureLimiter()
		{
			if (limiter != null && limiter.isActiveAndEnabled)
			{
				return;
			}
			AudioListener audioListener = UnityEngine.Object.FindAnyObjectByType<AudioListener>();
			if (!(audioListener == null))
			{
				limiter = audioListener.GetComponent<AudioLimiter>();
				if (limiter == null)
				{
					limiter = audioListener.gameObject.AddComponent<AudioLimiter>();
				}
			}
		}

		private void LoadGroups()
		{
			AudioClip[] array = Resources.LoadAll<AudioClip>("Audio");
			Dictionary<string, List<AudioClip>> dictionary = new Dictionary<string, List<AudioClip>>();
			AudioClip[] array2 = array;
			foreach (AudioClip audioClip in array2)
			{
				if (!(audioClip == null))
				{
					string key = GroupName(audioClip.name);
					if (!dictionary.TryGetValue(key, out var value))
					{
						value = (dictionary[key] = new List<AudioClip>(4));
					}
					value.Add(audioClip);
				}
			}
			foreach (KeyValuePair<string, List<AudioClip>> item in dictionary)
			{
				item.Value.Sort((AudioClip a, AudioClip b) => string.CompareOrdinal(a.name, b.name));
				Group obj = new Group
				{
					name = item.Key,
					clips = item.Value.ToArray(),
					maxVoices = VoiceLimitFor(item.Key),
					robot = IsRobotGroup(item.Key)
				};
				groups[item.Key] = obj;
				array2 = obj.clips;
				foreach (AudioClip key2 in array2)
				{
					clipGroups[key2] = obj;
				}
			}
		}

		public static bool IsRobotGroup(string g)
		{
			if (g == "Raspado" || g == "Arrastre")
			{
				return true;
			}
			if (!g.StartsWith("Remache_", StringComparison.Ordinal) && !g.StartsWith("Vertice_", StringComparison.Ordinal) && !ExpansionRoster.IsExpansionSoundGroup(g))
			{
				return false;
			}
			if (g.Contains("Super"))
			{
				return false;
			}
			for (int i = 0; i < RobotSuffixes.Length; i++)
			{
				if (g.EndsWith(RobotSuffixes[i], StringComparison.Ordinal))
				{
					return true;
				}
			}
			return false;
		}

		private static int VoiceLimitFor(string g)
		{
			if (g.StartsWith("UI_", StringComparison.Ordinal))
			{
				return 2;
			}
			if (g.StartsWith("Publico_", StringComparison.Ordinal) || g.EndsWith("Alarma", StringComparison.Ordinal) || g.EndsWith("AlarmaCritica", StringComparison.Ordinal) || g.StartsWith("Musica_", StringComparison.Ordinal))
			{
				return 1;
			}
			switch (g)
			{
			case "Bloqueo":
			case "Bloqueo_Grave":
			case "Bloqueo_Chispa":
			case "Resonancia":
			case "Rotura_Guardia":
			case "KO_Apagado":
				return 2;
			default:
				if (!g.StartsWith("Cuerpo_", StringComparison.Ordinal))
				{
					switch (g)
					{
					case "Cascotes":
					case "Dano_Chispazo":
					case "Golpe_Combo":
					case "Golpe_Contra":
						break;
					default:
						if (g.StartsWith("Caida_", StringComparison.Ordinal) || g.StartsWith("Amb_", StringComparison.Ordinal))
						{
							return 2;
						}
						if (g.StartsWith("Golpe_", StringComparison.Ordinal) || g.StartsWith("Aire_", StringComparison.Ordinal))
						{
							return 3;
						}
						if (g.Contains("Super"))
						{
							return 2;
						}
						if (g.EndsWith("_Paso", StringComparison.Ordinal))
						{
							return 3;
						}
						if (g.EndsWith("_Contrapeso", StringComparison.Ordinal) || g.EndsWith("_ServoCorto", StringComparison.Ordinal))
						{
							return 3;
						}
						return 4;
					}
				}
				return 2;
			}
		}

		private AudioSource MakeMusicSource(string n)
		{
			GameObject obj = new GameObject(n);
			obj.transform.SetParent(base.transform, worldPositionStays: false);
			AudioSource audioSource = obj.AddComponent<AudioSource>();
			audioSource.playOnAwake = false;
			audioSource.loop = true;
			audioSource.spatialBlend = 0f;
			audioSource.ignoreListenerPause = true;
			audioSource.priority = 10;
			return audioSource;
		}

		private void OnDestroy()
		{
			SettingsStore.Changed -= Refresh;
			SceneManager.sceneUnloaded -= OnSceneUnloaded;
			SceneManager.sceneLoaded -= OnSceneLoaded;
			AudioSettings.OnAudioConfigurationChanged -= OnAudioConfigurationChanged;
			if (instance == this)
			{
				instance = null;
			}
		}

		public static string GroupName(string clipName)
		{
			int num = clipName.Length - 1;
			while (num >= 0 && char.IsDigit(clipName[num]))
			{
				num--;
			}
			if (num < clipName.Length - 1 && num >= 0 && clipName[num] == '_')
			{
				return clipName.Substring(0, num);
			}
			return clipName;
		}

		private bool Find(string group, out Group g)
		{
			if (groups.TryGetValue(group, out g))
			{
				return true;
			}
			if (missingLogged.Add(group))
			{
				Debug.LogWarning("[Audio] Grupo sin sonido: " + group);
			}
			return false;
		}

		public bool Has(string group)
		{
			if (!string.IsNullOrEmpty(group))
			{
				return groups.ContainsKey(group);
			}
			return false;
		}

		public int Count(string group)
		{
			if (string.IsNullOrEmpty(group) || !groups.TryGetValue(group, out var value))
			{
				return 0;
			}
			return value.clips.Length;
		}

		public AudioClip Pick(string group)
		{
			if (string.IsNullOrEmpty(group) || !Find(group, out var g))
			{
				return null;
			}
			return PickFrom(g);
		}

		private AudioClip PickFrom(Group g)
		{
			AudioClip[] clips = g.clips;
			if (clips == null || clips.Length == 0)
			{
				return null;
			}
			if (clips.Length == 1)
			{
				return clips[0];
			}
			int num;
			if (g.last < 0 || g.last >= clips.Length)
			{
				num = rng.Next(clips.Length);
			}
			else
			{
				num = rng.Next(clips.Length - 1);
				if (num >= g.last)
				{
					num++;
				}
			}
			g.last = num;
			return clips[num];
		}

		public static float CatVolume(SoundCat c)
		{
			SettingsData data = SettingsStore.Data;
			if (data.silencio)
			{
				return 0f;
			}
			float value = c switch
			{
				SoundCat.Ambiente => data.volAmbiente, 
				SoundCat.Musica => data.volMusica, 
				SoundCat.Interfaz => data.volInterfaz, 
				SoundCat.Robots => data.volRobots, 
				_ => data.volEfectos, 
			};
			return Mathf.Clamp01(data.volGeneral) * Mathf.Clamp01(value);
		}

		private float Ducked(SoundCat c)
		{
			return c switch
			{
				SoundCat.Ambiente => Mathf.Lerp(1f, duck, 0.5f), 
				SoundCat.Musica => duck * pauseGain, 
				_ => 1f, 
			};
		}

		private static SoundCat Route(Group g, SoundCat cat)
		{
			if (g == null || !g.robot || cat != SoundCat.Efectos)
			{
				return cat;
			}
			return SoundCat.Robots;
		}

		public AudioSource Play(string group, Vector3 pos, float volume = 1f, float pitch = 1f, SoundCat cat = SoundCat.Efectos, float spatial = 0.7f, int priority = 128, float pitchJitter = 0.03f)
		{
			if (string.IsNullOrEmpty(group) || !Find(group, out var g))
			{
				return null;
			}
			if (IsDuplicate(g, pos))
			{
				return null;
			}
			return StartVoice(PickFrom(g), g, pos, volume, pitch * (1f + RandomRange(0f - pitchJitter, pitchJitter)), cat, spatial, priority)?.src;
		}

		public AudioSource Play2D(string group, float volume = 1f, float pitch = 1f, SoundCat cat = SoundCat.Interfaz)
		{
			if (string.IsNullOrEmpty(group) || !Find(group, out var g))
			{
				return null;
			}
			if (cat != SoundCat.Interfaz && IsDuplicate(g, Vector3.zero))
			{
				return null;
			}
			Voice voice = StartVoice(PickFrom(g), g, Vector3.zero, volume, pitch, cat, 0f, (cat == SoundCat.Interfaz) ? 64 : 12);
			if (voice != null && AudioListener.pause)
			{
				voice.src.ignoreListenerPause = true;
			}
			return voice?.src;
		}

		public AudioSource PlayClip(AudioClip clip, Vector3 pos, float volume, float pitch, SoundCat cat, float spatial, int priority)
		{
			if (clip == null)
			{
				return null;
			}
			clipGroups.TryGetValue(clip, out var value);
			if (value != null && IsDuplicate(value, pos))
			{
				return null;
			}
			return StartVoice(clip, value, pos, volume, pitch, cat, spatial, priority)?.src;
		}

		public void PlayDelayed(float delay, string group, Vector3 pos, float volume, float pitch, SoundCat cat, float spatial, int priority)
		{
			if (string.IsNullOrEmpty(group) || !groups.ContainsKey(group))
			{
				return;
			}
			int num = -1;
			for (int i = 0; i < delayed.Length; i++)
			{
				if (!delayed[i].used)
				{
					num = i;
					break;
				}
			}
			if (num >= 0)
			{
				delayed[num] = new Delayed
				{
					at = Time.time + Mathf.Max(0f, delay),
					group = group,
					pos = pos,
					volume = volume,
					pitch = pitch,
					cat = cat,
					spatial = spatial,
					priority = priority,
					used = true
				};
			}
		}

		public VoiceRef PlayTracked(string group, Vector3 pos, float volume, float pitch, SoundCat cat, float spatial, int priority, Transform follow = null, float duration = 0f, float fadeOut = 0.08f, float startTime = 0f, float pitchJitter = 0.03f)
		{
			if (string.IsNullOrEmpty(group) || !Find(group, out var g))
			{
				return default;
			}
			if (IsDuplicate(g, pos))
			{
				return default;
			}
			AudioClip audioClip = PickFrom(g);
			if (audioClip == null)
			{
				return default;
			}
			float num = Mathf.Clamp(pitch * (1f + RandomRange(0f - pitchJitter, pitchJitter)), 0.3f, 3f);
			float num2 = audioClip.length / num;
			if (startTime > 0f && startTime >= audioClip.length - 0.03f)
			{
				return default;
			}
			Voice voice = StartVoice(audioClip, g, pos, volume, num, cat, spatial, priority);
			if (voice == null)
			{
				return default;
			}
			AudioSource src = voice.src;
			if (startTime > 0f)
			{
				src.time = startTime;
				num2 -= startTime / num;
			}
			if (follow != null)
			{
				voice.follow = follow;
				voice.following = true;
				src.transform.position = follow.position;
			}
			if (duration > 0.01f)
			{
				float num3 = Mathf.Clamp(fadeOut, 0.01f, duration * 0.4f);
				if (num2 < duration - 0.02f)
				{
					src.loop = true;
					voice.endAt = Time.time + duration - num3;
					voice.endFade = num3;
				}
				else if (num2 > duration + 0.03f)
				{
					voice.endAt = Time.time + duration - num3;
					voice.endFade = num3;
				}
			}
			return new VoiceRef(src, voice.serial);
		}

		public bool IsPlaying(VoiceRef r)
		{
			Voice voice = Resolve(r);
			if (voice != null && voice.fadeSpeed <= 0f)
			{
				return voice.src.isPlaying;
			}
			return false;
		}

		public void Stop(VoiceRef r, float fadeSeconds = 0.05f)
		{
			Voice voice = Resolve(r);
			if (voice != null && voice.src.isPlaying)
			{
				if (AudioListener.pause && !voice.src.ignoreListenerPause)
				{
					StopNow(voice);
				}
				else
				{
					BeginFade(voice, fadeSeconds);
				}
			}
		}

		private Voice Resolve(VoiceRef r)
		{
			if (!r.IsValid || r.source == null)
			{
				return null;
			}
			if (!voiceBySource.TryGetValue(r.source, out var value) || value.serial != r.serial)
			{
				return null;
			}
			return value;
		}

		private bool IsDuplicate(Group g, Vector3 pos)
		{
			if (Time.unscaledTime - g.lastTime < 0.03f)
			{
				return (pos - g.lastPos).sqrMagnitude < 0.09f;
			}
			return false;
		}

		private Voice StartVoice(AudioClip clip, Group g, Vector3 pos, float volume, float pitch, SoundCat cat, float spatial, int priority)
		{
			if (clip == null)
			{
				return null;
			}
			cat = Route(g, cat);
			if (g != null && g.maxVoices > 0)
			{
				int num = 0;
				Voice voice = null;
				for (int i = 0; i < voices.Count; i++)
				{
					Voice voice2 = voices[i];
					if (voice2.group == g && voice2.src.isPlaying && !(voice2.fadeSpeed > 0f))
					{
						num++;
						if (voice == null || voice2.started < voice.started)
						{
							voice = voice2;
						}
					}
				}
				if (num >= g.maxVoices && voice != null)
				{
					BeginFade(voice, 0.025f);
				}
			}
			Voice voice3 = FreeVoice(priority);
			if (voice3 == null)
			{
				return null;
			}
			AudioSource src = voice3.src;
			src.Stop();
			src.clip = clip;
			src.loop = false;
			src.timeSamples = 0;
			src.transform.position = pos;
			src.spatialBlend = spatial;
			src.spread = ((spatial > 0.01f) ? 50f : 0f);
			src.pitch = Mathf.Clamp(pitch, 0.3f, 3f);
			src.priority = Mathf.Clamp(priority, 0, 256);
			src.ignoreListenerPause = cat == SoundCat.Interfaz || cat == SoundCat.Musica;
			voice3.cat = cat;
			voice3.baseVolume = volume;
			voice3.started = Time.unscaledTime;
			voice3.startFrame = Time.frameCount;
			voice3.priority = priority;
			voice3.follow = null;
			voice3.following = false;
			voice3.group = g;
			voice3.serial = ++serialCounter;
			if (serialCounter == int.MaxValue)
			{
				serialCounter = 0;
			}
			voice3.endAt = -1f;
			voice3.endFade = 0f;
			voice3.gain = 1f;
			voice3.fadeSpeed = 0f;
			src.volume = volume * CatVolume(cat) * Ducked(cat);
			src.Play();
			if (g != null)
			{
				g.lastTime = Time.unscaledTime;
				g.lastPos = pos;
				VoiceStarted?.Invoke(g.name, volume);
			}
			if (cat == SoundCat.Efectos && priority <= 2 && volume > 0.5f)
			{
				Duck(0.6f, 0.25f);
			}
			return voice3;
		}

		private Voice FreeVoice(int priority)
		{
			Voice voice = null;
			for (int i = 0; i < voices.Count; i++)
			{
				Voice voice2 = voices[i];
				if (!voice2.src.isPlaying)
				{
					return voice2;
				}
				if (voice2.priority < priority)
				{
					continue;
				}
				if (voice == null)
				{
					voice = voice2;
					continue;
				}
				bool flag = voice2.fadeSpeed > 0f;
				bool flag2 = voice.fadeSpeed > 0f;
				if (flag != flag2)
				{
					if (flag)
					{
						voice = voice2;
					}
				}
				else if (voice2.priority > voice.priority || (voice2.priority == voice.priority && voice2.started < voice.started))
				{
					voice = voice2;
				}
			}
			return voice;
		}

		private static void BeginFade(Voice v, float seconds)
		{
			float num = 1f / Mathf.Max(0.005f, seconds);
			if (v.fadeSpeed <= 0f || num > v.fadeSpeed)
			{
				v.fadeSpeed = num;
			}
			v.endAt = -1f;
		}

		private static void StopNow(Voice v)
		{
			v.src.Stop();
			v.src.loop = false;
			v.gain = 1f;
			v.fadeSpeed = 0f;
			v.endAt = -1f;
			v.following = false;
			v.follow = null;
		}

		public void Follow(AudioSource s, Transform t)
		{
			if (!(s == null) && voiceBySource.TryGetValue(s, out var value))
			{
				value.follow = t;
				value.following = t != null;
			}
		}

		public LoopHandle StartLoop(string group, Transform parent, float volume, float pitch, SoundCat cat, float spatial, bool randomStart = true)
		{
			if (string.IsNullOrEmpty(group) || !Find(group, out var g))
			{
				return null;
			}
			AudioClip audioClip = PickFrom(g);
			if (audioClip == null)
			{
				return null;
			}
			cat = Route(g, cat);
			AudioSource audioSource = TakeLoopSource();
			audioSource.clip = audioClip;
			audioSource.loop = true;
			audioSource.spatialBlend = spatial;
			audioSource.spread = ((spatial > 0.01f) ? 60f : 0f);
			audioSource.priority = ((cat == SoundCat.Ambiente) ? 170 : 40);
			audioSource.ignoreListenerPause = cat == SoundCat.Interfaz || cat == SoundCat.Musica;
			audioSource.transform.position = ((parent != null) ? parent.position : base.transform.position);
			LoopHandle loopHandle = new LoopHandle
			{
				src = audioSource,
				cat = cat,
				volume = volume,
				pitch = pitch,
				follow = parent,
				following = (parent != null),
				startFrame = Time.frameCount
			};
			loopHandle.gain = 0f;
			audioSource.volume = 0f;
			audioSource.pitch = pitch;
			audioSource.Play();
			if (randomStart && audioClip.length > 0.5f)
			{
				audioSource.time = (float)rng.NextDouble() * audioClip.length * 0.9f;
			}
			loops.Add(loopHandle);
			return loopHandle;
		}

		public void StopLoop(LoopHandle h)
		{
			if (h != null && !h.stopping)
			{
				if (h.src == null)
				{
					loops.Remove(h);
				}
				else
				{
					h.stopping = true;
				}
			}
		}

		private AudioSource TakeLoopSource()
		{
			for (int num = freeLoopSources.Count - 1; num >= 0; num--)
			{
				AudioSource audioSource = freeLoopSources[num];
				freeLoopSources.RemoveAt(num);
				if (audioSource != null)
				{
					return audioSource;
				}
			}
			GameObject obj = new GameObject("Bucle");
			obj.transform.SetParent(base.transform, worldPositionStays: false);
			AudioSource audioSource2 = obj.AddComponent<AudioSource>();
			audioSource2.playOnAwake = false;
			audioSource2.dopplerLevel = 0f;
			audioSource2.rolloffMode = AudioRolloffMode.Linear;
			audioSource2.minDistance = 6f;
			audioSource2.maxDistance = 60f;
			return audioSource2;
		}

		private void ReleaseLoopSource(AudioSource s)
		{
			if (!(s == null))
			{
				s.Stop();
				s.clip = null;
				if (freeLoopSources.Count < 12)
				{
					freeLoopSources.Add(s);
				}
				else
				{
					UnityEngine.Object.Destroy(s.gameObject);
				}
			}
		}

		public void PlayMusic(string group, float fadeSeconds = 1.5f)
		{
			if (!(currentMusic == group))
			{
				Stop(stinger, 0.3f);
				stinger = default;
				currentMusic = group;
				AudioClip audioClip = Pick(group);
				AudioSource audioSource = (musicOnA ? musicB : musicA);
				musicOnA = !musicOnA;
				if (audioClip != null)
				{
					audioSource.clip = audioClip;
					audioSource.volume = 0f;
					audioSource.Play();
				}
				musicFade = ((musicFade < 1f) ? (1f - musicFade) : 0f);
				musicFadeSpeed = 1f / Mathf.Max(0.05f, fadeSeconds);
			}
		}

		public void StopMusic(float fadeSeconds = 1f)
		{
			if (currentMusic != null)
			{
				currentMusic = null;
				musicOnA = !musicOnA;
				AudioSource obj = (musicOnA ? musicA : musicB);
				obj.Stop();
				obj.clip = null;
				musicFade = 0f;
				musicFadeSpeed = 1f / Mathf.Max(0.05f, fadeSeconds);
			}
		}

		public void PlayStinger(string group, float volume = 1f)
		{
			if (!Has(group))
			{
				return;
			}
			StopMusic(0.4f);
			if (Find(group, out var g))
			{
				Voice voice = StartVoice(PickFrom(g), g, Vector3.zero, volume * 0.8f, 1f, SoundCat.Musica, 0f, 4);
				if (voice != null)
				{
					voice.src.ignoreListenerPause = true;
					stinger = new VoiceRef(voice.src, voice.serial);
				}
			}
		}

		public void StopAllEffects()
		{
			StopAllEffects(includeAmbient: false);
		}

		public void StopAllEffects(bool includeAmbient)
		{
			int frameCount = Time.frameCount;
			bool pause = AudioListener.pause;
			for (int i = 0; i < voices.Count; i++)
			{
				Voice voice = voices[i];
				bool flag = voice.group != null && voice.src.clip != null && voice.src.clip.name.StartsWith("Publico_", StringComparison.Ordinal);
				if ((voice.cat == SoundCat.Efectos || voice.cat == SoundCat.Robots || flag || (includeAmbient && voice.cat == SoundCat.Ambiente)) && voice.startFrame != frameCount && voice.src.isPlaying)
				{
					if (pause && !voice.src.ignoreListenerPause)
					{
						StopNow(voice);
					}
					else
					{
						BeginFade(voice, 0.04f);
					}
				}
			}
			for (int j = 0; j < loops.Count; j++)
			{
				LoopHandle loopHandle = loops[j];
				if ((loopHandle.cat == SoundCat.Efectos || loopHandle.cat == SoundCat.Robots) && !loopHandle.persistent && loopHandle.startFrame != frameCount)
				{
					loopHandle.stopping = true;
				}
			}
			for (int k = 0; k < delayed.Length; k++)
			{
				delayed[k].used = false;
			}
			foreach (Group value in groups.Values)
			{
				value.lastTime = -10f;
			}
		}

		public void Duck(float depth, float seconds)
		{
			duckDepth = Mathf.Min(duckDepth, Mathf.Clamp01(depth));
			duckUntil = Mathf.Max(duckUntil, Time.unscaledTime + seconds);
		}

		private void Refresh()
		{
			for (int i = 0; i < voices.Count; i++)
			{
				Voice voice = voices[i];
				if (voice.src.isPlaying)
				{
					voice.src.volume = voice.baseVolume * CatVolume(voice.cat) * Ducked(voice.cat) * voice.gain;
				}
			}
			for (int j = 0; j < loops.Count; j++)
			{
				LoopHandle loopHandle = loops[j];
				if (loopHandle.src != null)
				{
					loopHandle.src.volume = loopHandle.volume * CatVolume(loopHandle.cat) * Ducked(loopHandle.cat) * loopHandle.gain;
				}
			}
		}

		private void Update()
		{
			float unscaledDeltaTime = Time.unscaledDeltaTime;
			float time = Time.time;
			if (Time.unscaledTime > duckUntil)
			{
				duckDepth = Mathf.MoveTowards(duckDepth, 1f, unscaledDeltaTime * 1.2f);
			}
			duck = Mathf.MoveTowards(duck, duckDepth, unscaledDeltaTime * ((duck > duckDepth) ? 8f : 1.5f));
			pauseGain = Mathf.MoveTowards(pauseGain, AudioListener.pause ? 0.5f : 1f, unscaledDeltaTime * 3f);
			if (Time.unscaledTime >= limiterCheckAt)
			{
				limiterCheckAt = Time.unscaledTime + 1f;
				EnsureLimiter();
			}
			for (int i = 0; i < this.delayed.Length; i++)
			{
				if (this.delayed[i].used && !(time < this.delayed[i].at))
				{
					Delayed delayed = this.delayed[i];
					this.delayed[i].used = false;
					Play(delayed.group, delayed.pos, delayed.volume, delayed.pitch, delayed.cat, delayed.spatial, delayed.priority, 0.04f);
				}
			}
			bool pause = AudioListener.pause;
			int num = 0;
			for (int j = 0; j < voices.Count; j++)
			{
				Voice voice = voices[j];
				AudioSource src = voice.src;
				if (pause && !src.ignoreListenerPause)
				{
					continue;
				}
				if (!src.isPlaying)
				{
					if (voice.fadeSpeed > 0f || voice.endAt >= 0f || src.loop)
					{
						voice.fadeSpeed = 0f;
						voice.endAt = -1f;
						voice.gain = 1f;
						src.loop = false;
					}
					continue;
				}
				if (voice.following)
				{
					if (voice.follow != null)
					{
						src.transform.position = voice.follow.position;
					}
					else
					{
						voice.following = false;
					}
				}
				bool flag = voice.cat == SoundCat.Musica || voice.cat == SoundCat.Ambiente;
				if (voice.endAt >= 0f && time >= voice.endAt)
				{
					BeginFade(voice, voice.endFade);
				}
				if (voice.fadeSpeed > 0f)
				{
					voice.gain -= voice.fadeSpeed * unscaledDeltaTime;
					if (voice.gain <= 0f)
					{
						StopNow(voice);
						continue;
					}
					flag = true;
				}
				else
				{
					num++;
				}
				if (flag)
				{
					src.volume = voice.baseVolume * CatVolume(voice.cat) * Ducked(voice.cat) * voice.gain;
				}
			}
			if (num > 36)
			{
				FadeLeastImportant();
			}
			for (int num2 = loops.Count - 1; num2 >= 0; num2--)
			{
				LoopHandle loopHandle = loops[num2];
				AudioSource src2 = loopHandle.src;
				if (src2 == null)
				{
					loops.RemoveAt(num2);
					continue;
				}
				if (loopHandle.following)
				{
					if (loopHandle.follow == null)
					{
						loopHandle.stopping = true;
					}
					else
					{
						src2.transform.position = loopHandle.follow.position;
					}
				}
				if (loopHandle.stopping)
				{
					loopHandle.gain -= unscaledDeltaTime / 0.08f;
					if (loopHandle.gain <= 0f)
					{
						loopHandle.gain = 0f;
						loops.RemoveAt(num2);
						ReleaseLoopSource(src2);
						loopHandle.src = null;
						continue;
					}
				}
				else if (loopHandle.gain < 1f)
				{
					loopHandle.gain = Mathf.Min(1f, loopHandle.gain + unscaledDeltaTime / 0.08f);
				}
				src2.volume = loopHandle.volume * CatVolume(loopHandle.cat) * Ducked(loopHandle.cat) * loopHandle.gain;
				src2.pitch = loopHandle.pitch;
			}
			musicFade = Mathf.MoveTowards(musicFade, 1f, unscaledDeltaTime * musicFadeSpeed);
			AudioSource obj = (musicOnA ? musicA : musicB);
			AudioSource audioSource = (musicOnA ? musicB : musicA);
			float num3 = CatVolume(SoundCat.Musica) * duck * pauseGain * 0.8f;
			obj.volume = num3 * musicFade;
			audioSource.volume = num3 * (1f - musicFade);
			if (musicFade >= 1f && audioSource.isPlaying)
			{
				audioSource.Stop();
			}
		}

		private void FadeLeastImportant()
		{
			Voice voice = null;
			for (int i = 0; i < voices.Count; i++)
			{
				Voice voice2 = voices[i];
				if (voice2.src.isPlaying && !(voice2.fadeSpeed > 0f) && voice2.cat != SoundCat.Musica && voice2.cat != SoundCat.Interfaz && (voice == null || voice2.priority > voice.priority || (voice2.priority == voice.priority && voice2.started < voice.started)))
				{
					voice = voice2;
				}
			}
			if (voice != null && voice.priority > 2)
			{
				BeginFade(voice, 0.04f);
			}
		}

		private float RandomRange(float a, float b)
		{
			return a + (float)rng.NextDouble() * (b - a);
		}
	}
}
