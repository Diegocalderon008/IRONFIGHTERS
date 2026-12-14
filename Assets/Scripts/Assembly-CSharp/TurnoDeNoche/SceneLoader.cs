using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TurnoDeNoche
{
	public sealed class SceneLoader : MonoBehaviour
	{
		private static SceneLoader instance;

		private CanvasGroup group;

		private Text label;

		public static bool Busy { get; private set; }

		public static void Load(string scene)
		{
			if (instance == null)
			{
				GameObject obj = new GameObject("Cargador");
				Object.DontDestroyOnLoad(obj);
				instance = obj.AddComponent<SceneLoader>();
				instance.Build();
			}
			if (!Busy)
			{
				instance.StartCoroutine(instance.Run(scene));
			}
		}

		private void Build()
		{
			Canvas canvas = UIKit.MakeCanvas("Fundido", 100, base.transform);
			Image image = UIKit.Img(canvas.transform, "Negro", Color.black);
			UIKit.Fill(image.rectTransform);
			image.raycastTarget = true;
			label = UIKit.Txt(canvas.transform, "Texto", "CARGANDO…", 32, UIKit.Dim, TextAnchor.LowerRight, heading: true);
			UIKit.Place(label.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-60f, 50f), new Vector2(800f, 50f));
			group = canvas.gameObject.AddComponent<CanvasGroup>();
			group.alpha = 0f;
			group.blocksRaycasts = false;
		}

		private IEnumerator Run(string scene)
		{
			Busy = true;
			Time.timeScale = 1f;
			AudioListener.pause = false;
			InputHub.I.StopAllRumble();
			bool fromMenu = MenuFlow.Current != null;
			for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
			{
				group.alpha = t;
				yield return null;
			}
			group.alpha = 1f;
			if (!fromMenu && AudioHub.Exists)
			{
				AudioHub.I.StopAllEffects();
			}
			Fx.I.ClearAll();
			AsyncOperation op = SceneManager.LoadSceneAsync(scene);
			while (op != null && !op.isDone)
			{
				yield return null;
			}
			yield return null;
			for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.35f)
			{
				group.alpha = t;
				yield return null;
			}
			group.alpha = 0f;
			Busy = false;
		}
	}
}
