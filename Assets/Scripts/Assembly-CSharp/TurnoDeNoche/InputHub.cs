using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

namespace TurnoDeNoche
{
	public sealed class InputHub : MonoBehaviour
	{
		public sealed class Slot
		{
			public int index;

			public InputActionAsset actions;

			public InputActionMap combat;

			public InputActionMap menu;

			public InputDevice device;

			public string scheme;

			public bool exclusive;

			public InputDevice lastUsed;

			public PlayerCommandSource source;

			public float rumbleUntil;

			public Vector2 lastNav;

			public float navRepeat;

			public bool waiting;

			public InputDevice lostDevice;

			public DeviceIdentity lostIdentity;

			public string lostScheme;

			internal InputAction navegar;

			internal InputAction pausa;

			internal readonly Dictionary<string, InputAction> lookup = new Dictionary<string, InputAction>();

			internal readonly Dictionary<string, string>[] labels = new Dictionary<string, string>[2]
			{
				new Dictionary<string, string>(),
				new Dictionary<string, string>()
			};

			internal readonly InputDevice[] labelDevice = new InputDevice[2];

			public InputAction Get(string name)
			{
				if (string.IsNullOrEmpty(name))
				{
					return null;
				}
				if (lookup.TryGetValue(name, out var value))
				{
					return value;
				}
				value = menu.FindAction(name) ?? combat.FindAction(name);
				lookup[name] = value;
				return value;
			}

			internal InputAction GetCombatFirst(string name)
			{
				return combat.FindAction(name) ?? Get(name);
			}

			internal void ClearLabels()
			{
				labels[0].Clear();
				labels[1].Clear();
				labelDevice[0] = (labelDevice[1] = null);
			}
		}

		[Serializable]
		private sealed class OverrideEntry
		{
			public string action;

			public string id;

			public string path;

			public string interactions;

			public string processors;

			public int indice = -1;
		}

		[Serializable]
		private sealed class OverrideList
		{
			public List<OverrideEntry> bindings = new List<OverrideEntry>();
		}

		private static InputHub instance;

		public static Func<Vector3> CameraForwardOverride;

		private readonly Dictionary<int, int> padNumbers = new Dictionary<int, int>();

		public static InputHub I
		{
			get
			{
				if (instance == null)
				{
					instance = new GameObject("Entrada").AddComponent<InputHub>();
					instance.Build();
				}
				return instance;
			}
		}

		public static InputHub Existing => instance;

		public InputActionAsset BaseAsset { get; private set; }

		public Slot[] Slots { get; } = new Slot[2];

		public bool VersusMode { get; private set; }

		public bool AnyWaiting
		{
			get
			{
				if (VersusMode)
				{
					if (!Slots[0].waiting)
					{
						return Slots[1].waiting;
					}
					return true;
				}
				return false;
			}
		}

		public event Action<int, InputDevice, bool> SlotDeviceChanged;

		private void Build()
		{
			UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
			BaseAsset = Resources.Load<InputActionAsset>("Controles");
			if (BaseAsset == null || !IsCurrent(BaseAsset))
			{
				if (BaseAsset != null)
				{
					Debug.LogWarning("Resources/Controles está desfasado (falta la acción Súper); se usan los controles por defecto.");
				}
				BaseAsset = ControlsDefinition.Build();
			}
			for (int i = 0; i < 2; i++)
			{
				InputActionAsset inputActionAsset = UnityEngine.Object.Instantiate(BaseAsset);
				inputActionAsset.name = "Controles_J" + (i + 1);
				Slot slot = new Slot
				{
					index = i,
					actions = inputActionAsset,
					combat = inputActionAsset.FindActionMap("Combate", throwIfNotFound: true),
					menu = inputActionAsset.FindActionMap("Menu", throwIfNotFound: true)
				};
				slot.navegar = slot.menu.FindAction("Navegar", throwIfNotFound: true);
				slot.pausa = slot.combat.FindAction("Pausa", throwIfNotFound: true);
				slot.source = new PlayerCommandSource(slot);
				Slots[i] = slot;
			}
			LoadOverrides();
			SetupSingle();
			foreach (Gamepad item in Gamepad.all)
			{
				PadNumber(item);
			}
			InputSystem.onDeviceChange += OnDeviceChange;
			base.gameObject.AddComponent<VersusDeviceNotice>();
		}

		private static bool IsCurrent(InputActionAsset asset)
		{
			InputActionMap inputActionMap = asset.FindActionMap("Combate");
			InputActionMap inputActionMap2 = asset.FindActionMap("Menu");
			if (inputActionMap != null && inputActionMap2 != null && inputActionMap.FindAction("Super") != null && inputActionMap.FindAction("Mover") != null && inputActionMap2.FindAction("Navegar") != null && inputActionMap2.FindAction("Aceptar") != null)
			{
				return inputActionMap2.FindAction("Volver") != null;
			}
			return false;
		}

		private void OnDestroy()
		{
			InputSystem.onDeviceChange -= OnDeviceChange;
			if (instance == this)
			{
				instance = null;
			}
			StopAllRumble();
		}

		private void OnApplicationQuit()
		{
			StopAllRumble();
		}

		public void LoadOverrides()
		{
			SettingsData data = SettingsStore.Data;
			Apply(Slots[0], data.controlesJugador1);
			Apply(Slots[1], data.controlesJugador2);
		}

		private static void Apply(Slot s, string json)
		{
			s.actions.RemoveAllBindingOverrides();
			s.ClearLabels();
			if (string.IsNullOrEmpty(json))
			{
				return;
			}
			OverrideList overrideList;
			try
			{
				overrideList = JsonUtility.FromJson<OverrideList>(json);
			}
			catch (Exception ex)
			{
				Debug.LogWarning("Asignaciones no válidas: " + ex.Message);
				return;
			}
			if (overrideList == null || overrideList.bindings == null)
			{
				return;
			}
			foreach (OverrideEntry binding in overrideList.bindings)
			{
				if (binding == null || string.IsNullOrEmpty(binding.action))
				{
					continue;
				}
				InputAction inputAction = s.actions.FindAction(binding.action);
				if (inputAction == null)
				{
					continue;
				}
				int num = -1;
				ReadOnlyArray<InputBinding> bindings = inputAction.bindings;
				if (!string.IsNullOrEmpty(binding.id))
				{
					for (int i = 0; i < bindings.Count; i++)
					{
						if (bindings[i].id.ToString() == binding.id)
						{
							num = i;
							break;
						}
					}
				}
				if (num < 0 && binding.indice >= 0 && binding.indice < bindings.Count && !bindings[binding.indice].isComposite)
				{
					num = binding.indice;
				}
				if (num >= 0)
				{
					InputBinding bindingOverride = bindings[num];
					bindingOverride.overridePath = (string.IsNullOrEmpty(binding.path) ? null : binding.path);
					bindingOverride.overrideInteractions = (string.IsNullOrEmpty(binding.interactions) ? null : binding.interactions);
					bindingOverride.overrideProcessors = (string.IsNullOrEmpty(binding.processors) ? null : binding.processors);
					inputAction.ApplyBindingOverride(num, bindingOverride);
				}
			}
		}

		private static string Serialize(Slot s)
		{
			OverrideList overrideList = new OverrideList();
			ReadOnlyArray<InputActionMap> actionMaps = s.actions.actionMaps;
			for (int i = 0; i < actionMaps.Count; i++)
			{
				ReadOnlyArray<InputAction> actions = actionMaps[i].actions;
				for (int j = 0; j < actions.Count; j++)
				{
					InputAction inputAction = actions[j];
					ReadOnlyArray<InputBinding> bindings = inputAction.bindings;
					for (int k = 0; k < bindings.Count; k++)
					{
						InputBinding inputBinding = bindings[k];
						if (inputBinding.overridePath != null || inputBinding.overrideInteractions != null || inputBinding.overrideProcessors != null)
						{
							overrideList.bindings.Add(new OverrideEntry
							{
								action = actionMaps[i].name + "/" + inputAction.name,
								id = inputBinding.id.ToString(),
								path = inputBinding.overridePath,
								interactions = inputBinding.overrideInteractions,
								processors = inputBinding.overrideProcessors,
								indice = k
							});
						}
					}
				}
			}
			if (overrideList.bindings.Count <= 0)
			{
				return "";
			}
			return JsonUtility.ToJson(overrideList);
		}

		public void SaveOverrides()
		{
			SettingsStore.Data.controlesJugador1 = Serialize(Slots[0]);
			SettingsStore.Data.controlesJugador2 = Serialize(Slots[1]);
			InvalidateLabels();
			SettingsStore.Save();
		}

		public void InvalidateLabels()
		{
			for (int i = 0; i < 2; i++)
			{
				Slots[i]?.ClearLabels();
			}
		}

		public void SetupSingle()
		{
			VersusMode = false;
			Slot obj = Slots[0];
			obj.device = null;
			obj.scheme = null;
			obj.exclusive = false;
			obj.actions.devices = null;
			obj.actions.bindingMask = null;
			obj.actions.Enable();
			obj.source.ResetSource();
			Slots[1].actions.Disable();
			Slots[1].device = null;
			Slots[1].exclusive = false;
			Slots[1].source.ResetSource();
			for (int i = 0; i < 2; i++)
			{
				ClearWaiting(Slots[i]);
			}
			InvalidateLabels();
		}

		public void SetupVersus(InputDevice d0, InputDevice d1)
		{
			bool versusMode = VersusMode;
			VersusMode = true;
			InputDevice inputDevice = (versusMode ? Slots[0].device : null);
			InputDevice inputDevice2 = (versusMode ? Slots[1].device : null);
			bool flag = d0 == null;
			bool flag2 = d1 == null;
			if (d0 != null && !Usable(d0))
			{
				d0 = ((Usable(inputDevice) && inputDevice != d1) ? inputDevice : null);
			}
			if (d1 != null && !Usable(d1))
			{
				d1 = ((Usable(inputDevice2) && inputDevice2 != d0) ? inputDevice2 : null);
			}
			if (d0 != null && d0 == d1)
			{
				d1 = null;
				flag2 = true;
			}
			if ((flag && d0 == null) || (flag2 && d1 == null))
			{
				InputDevice d2 = (flag ? d0 : (d0 ?? inputDevice));
				InputDevice d3 = (flag2 ? d1 : (d1 ?? inputDevice2));
				AutoPair(ref d2, ref d3);
				if (flag)
				{
					d0 = d2;
				}
				if (flag2)
				{
					d1 = d3;
				}
			}
			if (!versusMode)
			{
				for (int i = 0; i < 2; i++)
				{
					ClearWaiting(Slots[i]);
				}
			}
			Assign(Slots[0], d0);
			Assign(Slots[1], d1);
			for (int j = 0; j < 2; j++)
			{
				Slot slot = Slots[j];
				if (slot.device != null)
				{
					ClearWaiting(slot);
					continue;
				}
				slot.waiting = true;
				if (slot.lostScheme == null)
				{
					slot.lostScheme = "Mando";
				}
			}
			InvalidateLabels();
		}

		private static bool Usable(InputDevice d)
		{
			if (d != null && d.added)
			{
				if (!(d is Gamepad))
				{
					return d is Keyboard;
				}
				return true;
			}
			return false;
		}

		public static void AutoPair(ref InputDevice d0, ref InputDevice d1)
		{
			List<Gamepad> list = PadsInOrder();
			if (d0 == null && d1 == null)
			{
				if (list.Count >= 2)
				{
					d0 = list[0];
					d1 = list[1];
				}
				else if (list.Count == 1)
				{
					d0 = Keyboard.current;
					d1 = list[0];
				}
				else
				{
					d0 = Keyboard.current;
				}
				return;
			}
			InputDevice inputDevice = d0 ?? d1;
			InputDevice inputDevice2 = null;
			foreach (Gamepad item in list)
			{
				if (item != inputDevice)
				{
					inputDevice2 = item;
					break;
				}
			}
			if (inputDevice2 == null && !(inputDevice is Keyboard))
			{
				inputDevice2 = Keyboard.current;
			}
			if (d0 == null)
			{
				d0 = inputDevice2;
			}
			else
			{
				d1 = inputDevice2;
			}
		}

		public static List<Gamepad> PadsInOrder()
		{
			List<Gamepad> list = new List<Gamepad>();
			foreach (Gamepad item in Gamepad.all)
			{
				if (item != null && item.added)
				{
					list.Add(item);
				}
			}
			list.Sort((Gamepad a, Gamepad b) => a.deviceId.CompareTo(b.deviceId));
			return list;
		}

		private static void Assign(Slot s, InputDevice d)
		{
			s.device = d;
			s.exclusive = d != null;
			s.scheme = ((d is Keyboard) ? "Teclado" : "Mando");
			s.lastUsed = d;
			if (d != null)
			{
				List<InputDevice> list = new List<InputDevice> { d };
				if (d is Keyboard && Mouse.current != null)
				{
					list.Add(Mouse.current);
				}
				s.actions.devices = list.ToArray();
				s.actions.bindingMask = InputBinding.MaskByGroup(s.scheme);
				s.actions.Enable();
			}
			else
			{
				s.actions.Disable();
				s.actions.devices = new InputDevice[0];
				s.actions.bindingMask = InputBinding.MaskByGroup("Mando");
			}
			s.source.ResetSource();
			s.navRepeat = 0f;
			s.lastNav = Vector2.zero;
			s.ClearLabels();
		}

		private static void ClearWaiting(Slot s)
		{
			s.waiting = false;
			s.lostDevice = null;
			s.lostIdentity = default;
			s.lostScheme = null;
		}

		public void EnableSlot(int slot, bool on)
		{
			Slot slot2 = Slots[slot];
			if (!on || !VersusMode || slot2.device != null)
			{
				if (on)
				{
					slot2.actions.Enable();
				}
				else
				{
					slot2.actions.Disable();
				}
			}
		}

		public bool IsWaiting(int slot)
		{
			if (VersusMode)
			{
				return Slots[slot].waiting;
			}
			return false;
		}

		public int SlotOf(InputDevice d)
		{
			if (d == null || !VersusMode)
			{
				return -1;
			}
			for (int i = 0; i < 2; i++)
			{
				if (Slots[i].device == d)
				{
					return i;
				}
			}
			return -1;
		}

		public int PadNumber(InputDevice d)
		{
			if (!(d is Gamepad))
			{
				return 0;
			}
			if (padNumbers.TryGetValue(d.deviceId, out var value))
			{
				return value;
			}
			for (value = 1; padNumbers.ContainsValue(value); value++)
			{
			}
			padNumbers[d.deviceId] = value;
			return value;
		}

		private void OnDeviceChange(InputDevice device, InputDeviceChange change)
		{
			if (device != null)
			{
				switch (change)
				{
				case InputDeviceChange.Removed:
				case InputDeviceChange.Disconnected:
					padNumbers.Remove(device.deviceId);
					DeviceLost(device);
					break;
				case InputDeviceChange.Added:
				case InputDeviceChange.Reconnected:
					PadNumber(device);
					DeviceArrived(device);
					break;
				}
			}
		}

		private void DeviceLost(InputDevice device)
		{
			if (!VersusMode)
			{
				return;
			}
			for (int i = 0; i < 2; i++)
			{
				Slot slot = Slots[i];
				if (slot.device == device)
				{
					slot.actions.Disable();
					slot.actions.devices = new InputDevice[0];
					slot.waiting = true;
					slot.lostDevice = device;
					slot.lostIdentity = DeviceIdentity.Of(device);
					slot.lostScheme = slot.scheme;
					slot.device = null;
					slot.lastUsed = null;
					slot.rumbleUntil = 0f;
					slot.source.ResetSource();
					slot.ClearLabels();
					Debug.Log($"[Entrada] J{i + 1} pierde {device.name} (id {device.deviceId}); la plaza espera reconexión.");
					SlotDeviceChanged?.Invoke(i, device, arg3: false);
				}
			}
		}

		private void DeviceArrived(InputDevice device)
		{
			if (!VersusMode || (!(device is Gamepad) && !(device is Keyboard)) || SlotOf(device) >= 0)
			{
				return;
			}
			int num = -1;
			int num2 = 0;
			for (int i = 0; i < 2; i++)
			{
				Slot slot = Slots[i];
				if (slot.waiting)
				{
					int num3 = slot.lostIdentity.Score(device, slot.lostDevice);
					if (num3 > num2)
					{
						num = i;
						num2 = num3;
					}
				}
			}
			if (num < 0)
			{
				string text = ((device is Keyboard) ? "Teclado" : "Mando");
				for (int j = 0; j < 2; j++)
				{
					if (num >= 0)
					{
						break;
					}
					if (Slots[j].waiting && Slots[j].lostScheme == text)
					{
						num = j;
					}
				}
			}
			if (num >= 0)
			{
				Reclaim(num, device);
			}
		}

		public void Reclaim(int slot, InputDevice device)
		{
			Slot s = Slots[slot];
			if (VersusMode && device != null && device.added && SlotOf(device) < 0)
			{
				ClearWaiting(s);
				Assign(s, device);
				Debug.Log($"[Entrada] J{slot + 1} recupera el control con {device.name} (id {device.deviceId}).");
				SlotDeviceChanged?.Invoke(slot, device, arg3: true);
			}
		}

		private void PollWaitingClaims()
		{
			if (!AnyWaiting)
			{
				return;
			}
			ReadOnlyArray<Gamepad> all = Gamepad.all;
			for (int i = 0; i < all.Count; i++)
			{
				Gamepad gamepad = all[i];
				if (gamepad == null || !gamepad.added || SlotOf(gamepad) >= 0 || !AnyButtonPressed(gamepad))
				{
					continue;
				}
				for (int j = 0; j < 2; j++)
				{
					if (Slots[j].waiting && !(Slots[j].lostScheme != "Mando"))
					{
						Reclaim(j, gamepad);
						break;
					}
				}
				if (!AnyWaiting)
				{
					break;
				}
			}
		}

		private static bool AnyButtonPressed(Gamepad g)
		{
			if (!g.buttonSouth.wasPressedThisFrame && !g.buttonEast.wasPressedThisFrame && !g.buttonWest.wasPressedThisFrame && !g.buttonNorth.wasPressedThisFrame && !g.startButton.wasPressedThisFrame && !g.leftShoulder.wasPressedThisFrame)
			{
				return g.rightShoulder.wasPressedThisFrame;
			}
			return true;
		}

		private void Update()
		{
			PollWaitingClaims();
			for (int i = 0; i < 2; i++)
			{
				Slot slot = Slots[i];
				if (!slot.actions.enabled)
				{
					continue;
				}
				slot.source.Poll();
				ReadOnlyArray<InputAction> actions = slot.combat.actions;
				for (int j = 0; j < actions.Count; j++)
				{
					InputControl activeControl = actions[j].activeControl;
					if (activeControl != null)
					{
						slot.lastUsed = activeControl.device;
						break;
					}
				}
				if (slot.rumbleUntil > 0f && Time.unscaledTime >= slot.rumbleUntil)
				{
					slot.rumbleUntil = 0f;
					StopRumble(slot);
				}
			}
		}

		public string SchemeFor(int slot)
		{
			Slot slot2 = Slots[slot];
			if (slot2.exclusive)
			{
				return slot2.scheme;
			}
			if (slot2.lastUsed is Gamepad)
			{
				return "Mando";
			}
			if (slot2.lastUsed is Keyboard || slot2.lastUsed is Mouse)
			{
				return "Teclado";
			}
			if (Gamepad.current == null || Keyboard.current != null)
			{
				return "Teclado";
			}
			return "Mando";
		}

		public InputDevice DeviceFor(int slot)
		{
			Slot slot2 = Slots[slot];
			if (slot2.device != null)
			{
				return slot2.device;
			}
			if (SchemeFor(slot) == "Mando")
			{
				return (slot2.lastUsed as Gamepad) ?? Gamepad.current;
			}
			return Keyboard.current;
		}

		public string Label(int slot, string action)
		{
			string scheme = SchemeFor(slot);
			return CachedLabel(slot, action, scheme, DeviceFor(slot));
		}

		public string Label(int slot, string action, string scheme)
		{
			Slot slot2 = Slots[slot];
			InputDevice dev = ((scheme == "Mando") ? ((InputDevice)((slot2.device as Gamepad) ?? Gamepad.current)) : ((InputDevice)Keyboard.current));
			return CachedLabel(slot, action, scheme, dev);
		}

		private string CachedLabel(int slot, string action, string scheme, InputDevice dev)
		{
			Slot slot2 = Slots[slot];
			int num = ((scheme == "Mando") ? 1 : 0);
			if (slot2.labelDevice[num] != dev)
			{
				slot2.labels[num].Clear();
				slot2.labelDevice[num] = dev;
			}
			if (action == null)
			{
				return "?";
			}
			if (slot2.labels[num].TryGetValue(action, out var value))
			{
				return value;
			}
			string text = BindingLabels.For(slot2.GetCombatFirst(action), scheme, dev);
			slot2.labels[num][action] = text;
			return text;
		}

		public bool WasPressed(int slot, string action)
		{
			Slot slot2 = Slots[slot];
			if (!slot2.actions.enabled)
			{
				return false;
			}
			return slot2.Get(action)?.WasPressedThisFrame() ?? false;
		}

		public bool IsHeld(int slot, string action)
		{
			Slot slot2 = Slots[slot];
			if (!slot2.actions.enabled)
			{
				return false;
			}
			return slot2.Get(action)?.IsPressed() ?? false;
		}

		public bool AnyPausePressed(out int slot)
		{
			slot = -1;
			for (int i = 0; i < 2; i++)
			{
				Slot slot2 = Slots[i];
				if (slot2.actions.enabled && slot2.pausa.WasPressedThisFrame())
				{
					slot = i;
					return true;
				}
			}
			return false;
		}

		public Vector2Int NavStep(int slot)
		{
			Slot slot2 = Slots[slot];
			if (!slot2.actions.enabled)
			{
				return Vector2Int.zero;
			}
			Vector2 lastNav = slot2.navegar.ReadValue<Vector2>();
			Vector2Int result = Vector2Int.zero;
			if (lastNav.magnitude > 0.5f)
			{
				bool flag = slot2.lastNav.magnitude <= 0.5f;
				slot2.navRepeat -= Time.unscaledDeltaTime;
				if (flag || slot2.navRepeat <= 0f)
				{
					result = ((Mathf.Abs(lastNav.x) > Mathf.Abs(lastNav.y)) ? new Vector2Int((int)Mathf.Sign(lastNav.x), 0) : new Vector2Int(0, (int)Mathf.Sign(lastNav.y)));
					slot2.navRepeat = (flag ? 0.38f : 0.14f);
				}
			}
			slot2.lastNav = lastNav;
			return result;
		}

		public void Rumble(int slot, float low, float high, float seconds)
		{
			if (SettingsStore.Data.vibracion)
			{
				Slot slot2 = Slots[slot];
				Gamepad gamepad = (slot2.device as Gamepad) ?? ((!slot2.exclusive) ? (slot2.lastUsed as Gamepad) : null);
				if (gamepad != null)
				{
					gamepad.SetMotorSpeeds(Mathf.Clamp01(low), Mathf.Clamp01(high));
					slot2.rumbleUntil = Time.unscaledTime + seconds;
				}
			}
		}

		private static void StopRumble(Slot s)
		{
			Gamepad gamepad = (s.device as Gamepad) ?? (s.lastUsed as Gamepad);
			if (gamepad != null && gamepad.added)
			{
				gamepad.SetMotorSpeeds(0f, 0f);
			}
		}

		public void StopAllRumble()
		{
			Slot[] slots = Slots;
			foreach (Slot slot in slots)
			{
				if (slot != null)
				{
					StopRumble(slot);
				}
			}
			foreach (Gamepad item in Gamepad.all)
			{
				item.SetMotorSpeeds(0f, 0f);
			}
		}
	}
}
