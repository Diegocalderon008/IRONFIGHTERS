using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace TurnoDeNoche
{
	public sealed class PerfilArena : MonoBehaviour
	{
		[Tooltip("Luces con sombra en todos los perfiles (la luz principal).")]
		public Light[] sombraSiempre = Array.Empty<Light>();

		[Tooltip("Luces con sombra en Medio, Alto y Ultra.")]
		public Light[] sombraMedio = Array.Empty<Light>();

		[Tooltip("Luces con sombra en Alto y Ultra.")]
		public Light[] sombraAlto = Array.Empty<Light>();

		[Tooltip("Luces con sombra solo en Ultra (focos del ring: sombras propias más ricas en los robots).")]
		public Light[] sombraUltra = Array.Empty<Light>();

		[Tooltip("Luces de decorado que solo afectan a la niebla volumétrica en Ultra.")]
		public Light[] volumetricasUltra = Array.Empty<Light>();

		[Tooltip("Volumen con los efectos caros (niebla volumétrica); activo en Alto y Ultra.")]
		public Volume volumenAlto;

		[Tooltip("Sonda de reflejos en tiempo real que se captura bajo demanda.")]
		public HDAdditionalReflectionData sonda;

		private HDAdditionalLightData[] volumetricData;

		private void OnEnable()
		{
			GraphicsProfiles.ProfileChanged += Aplicar;
			Aplicar(GraphicsProfiles.Current);
		}

		private void Start()
		{
			Capturar();
		}

		private void OnDisable()
		{
			GraphicsProfiles.ProfileChanged -= Aplicar;
		}

		public void Aplicar(int perfil)
		{
			Sombras(sombraSiempre, on: true);
			Sombras(sombraMedio, perfil >= 1);
			Sombras(sombraAlto, perfil >= 2);
			Sombras(sombraUltra, perfil >= 3);
			Volumetricas(perfil >= 3);
			bool flag = perfil >= 2;
			if (volumenAlto != null && volumenAlto.enabled != flag)
			{
				volumenAlto.enabled = flag;
			}
			Capturar();
		}

		private void Capturar()
		{
			if (sonda != null)
			{
				sonda.RequestRenderNextUpdate();
			}
		}

		private void Volumetricas(bool on)
		{
			if (volumetricasUltra == null || volumetricasUltra.Length == 0)
			{
				return;
			}
			if (volumetricData == null || volumetricData.Length != volumetricasUltra.Length)
			{
				volumetricData = new HDAdditionalLightData[volumetricasUltra.Length];
				for (int i = 0; i < volumetricasUltra.Length; i++)
				{
					if (volumetricasUltra[i] != null)
					{
						volumetricData[i] = volumetricasUltra[i].GetComponent<HDAdditionalLightData>();
					}
				}
			}
			for (int j = 0; j < volumetricData.Length; j++)
			{
				HDAdditionalLightData hDAdditionalLightData = volumetricData[j];
				if (hDAdditionalLightData != null && hDAdditionalLightData.affectsVolumetric != on)
				{
					hDAdditionalLightData.affectsVolumetric = on;
				}
			}
		}

		private static void Sombras(Light[] luces, bool on)
		{
			if (luces == null)
			{
				return;
			}
			LightShadows lightShadows = (on ? LightShadows.Soft : LightShadows.None);
			foreach (Light light in luces)
			{
				if (light != null && light.shadows != lightShadows)
				{
					light.shadows = lightShadows;
				}
			}
		}
	}
}
