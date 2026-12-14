#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TurnoDeNoche.EditorTools
{
	/// <summary>
	/// Pasa el proyecto al render integrado (Built-in) al abrir el editor: los shaders de HDRP del export están vacíos.
	/// Solo actúa si todavía hay un render pipeline asignado. Menú: Tools/Iron Fighters/Usar render integrado.
	/// </summary>
	[InitializeOnLoad]
	internal static class TDN_RenderIntegrado
	{
		static TDN_RenderIntegrado()
		{
			EditorApplication.delayCall += () => Apply(false);
		}

		[MenuItem("Tools/Iron Fighters/Usar render integrado")]
		private static void ApplyMenu()
		{
			Apply(true);
		}

		private static void Apply(bool force)
		{
			bool any = GraphicsSettings.defaultRenderPipeline != null;
			int levels = QualitySettings.names.Length;
			for (int i = 0; i < levels; i++)
			{
				if (QualitySettings.GetRenderPipelineAssetAt(i) != null)
				{
					any = true;
				}
			}
			if (!any && !force)
			{
				return;
			}
			int current = QualitySettings.GetQualityLevel();
			GraphicsSettings.defaultRenderPipeline = null;
			for (int i = 0; i < levels; i++)
			{
				QualitySettings.SetQualityLevel(i, false);
				QualitySettings.renderPipeline = null;
				QualitySettings.pixelLightCount = 8;
				QualitySettings.shadowDistance = 40f;
			}
			QualitySettings.SetQualityLevel(current, true);
			AssetDatabase.SaveAssets();
			Debug.Log("Iron Fighters: proyecto en render integrado (HDRP desactivado).");
		}
	}
}
#endif
