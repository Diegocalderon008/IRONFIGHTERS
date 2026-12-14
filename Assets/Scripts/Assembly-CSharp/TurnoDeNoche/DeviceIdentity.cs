using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

namespace TurnoDeNoche
{
	public struct DeviceIdentity
	{
		public int deviceId;

		public string layout;

		public string serial;

		public string product;

		public string manufacturer;

		public string iface;

		public string capabilities;

		public static DeviceIdentity Of(InputDevice d)
		{
			if (d == null)
			{
				return default;
			}
			InputDeviceDescription description = d.description;
			return new DeviceIdentity
			{
				deviceId = d.deviceId,
				layout = d.layout,
				serial = description.serial,
				product = description.product,
				manufacturer = description.manufacturer,
				iface = description.interfaceName,
				capabilities = description.capabilities
			};
		}

		public int Score(InputDevice d, InputDevice lost)
		{
			if (d == null || string.IsNullOrEmpty(layout))
			{
				return 0;
			}
			if (lost != null && d == lost)
			{
				return 4;
			}
			if (d.deviceId == deviceId)
			{
				return 3;
			}
			InputDeviceDescription description = d.description;
			if (!string.IsNullOrEmpty(serial) && serial == description.serial)
			{
				return 2;
			}
			if ((!string.IsNullOrEmpty(product) || !string.IsNullOrEmpty(iface)) && d.layout == layout && product == description.product && iface == description.interfaceName && manufacturer == description.manufacturer && (string.IsNullOrEmpty(serial) || string.IsNullOrEmpty(description.serial)))
			{
				return 1;
			}
			return 0;
		}
	}
}
