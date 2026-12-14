using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TurnoDeNoche
{
	public sealed class CaptureRunner : MonoBehaviour
	{
		private const int Fps = 60;

		private readonly List<float> samples = new List<float>(2112000);

		private int channels = 2;

		private bool audioOk;

		private IEnumerator Start()
		{
			string dir = Path.Combine(GameRoot.OutputDir, "captura");
			string frames = Path.Combine(dir, "fotogramas");
			if (Directory.Exists(frames))
			{
				Directory.Delete(frames, recursive: true);
			}
			Directory.CreateDirectory(frames);
			Session.Mode = MatchMode.Demo;
			Session.Robots = new string[2] { "vertice", "remache" };
			Session.Configured = true;
			Session.ShowIntro = false;
			string id = GameRoot.Arg("-arena") ?? "astillero";
			ArenaDef arenaDef = GameCatalog.I.Arena(id);
			SceneManager.LoadScene((arenaDef != null) ? arenaDef.escena : "Astillero");
			while (MatchSetup.Current == null || MatchSetup.Current.Demo == null)
			{
				yield return null;
			}
			MatchSetup m = MatchSetup.Current;
			while (m.Director.Phase != RoundPhase.Combate)
			{
				yield return null;
			}
			Time.captureFramerate = 60;
			channels = ((AudioSettings.speakerMode == AudioSpeakerMode.Mono) ? 1 : 2);
			audioOk = AudioRenderer.Start();
			DemoDirector demo = m.Demo;
			int frame = 0;
			StringBuilder log = new StringBuilder();
			demo.Event += (string e) =>
			{
				log.Append($"{frame,5}  {demo.T:00.00} s  {e}\n");
			};
			while (!demo.Finished)
			{
				yield return new WaitForEndOfFrame();
				Texture2D texture2D = ScreenCapture.CaptureScreenshotAsTexture();
				File.WriteAllBytes(Path.Combine(frames, $"f{frame:00000}.jpg"), texture2D.EncodeToJPG(93));
				Object.Destroy(texture2D);
				if (audioOk)
				{
					int sampleCountForCaptureFrame = AudioRenderer.GetSampleCountForCaptureFrame();
					NativeArray<float> buffer = new NativeArray<float>(sampleCountForCaptureFrame * channels, Allocator.Temp);
					AudioRenderer.Render(buffer);
					for (int num = 0; num < buffer.Length; num++)
					{
						samples.Add(buffer[num]);
					}
					buffer.Dispose();
				}
				frame++;
			}
			if (audioOk)
			{
				AudioRenderer.Stop();
			}
			Time.captureFramerate = 0;
			WriteWav(Path.Combine(dir, "audio.wav"), samples, channels, AudioSettings.outputSampleRate);
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.Append("Captura del intercambio de demostración\n");
			stringBuilder.Append($"Fotogramas: {frame} a {60} fps ({(float)frame / 60f:0.00} s)\n");
			stringBuilder.Append($"Resolución: {Screen.width}x{Screen.height} · perfil {GraphicsProfiles.Names[GraphicsProfiles.Current]}\n");
			stringBuilder.Append("Audio: " + (audioOk ? ("AudioRenderer " + AudioSettings.outputSampleRate + " Hz, " + channels + " canales") : "no disponible") + "\n\n");
			stringBuilder.Append("Eventos (fotograma · tiempo · suceso):\n").Append(log).Append('\n');
			stringBuilder.Append(demo.Report());
			File.WriteAllText(Path.Combine(dir, "captura_eventos.txt"), stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			Debug.Log("[Captura] Terminada: " + frame + " fotogramas en " + dir);
			Application.Quit();
		}

		public static void WriteWav(string path, List<float> samples, int channels, int rate)
		{
			using FileStream output = new FileStream(path, FileMode.Create);
			using BinaryWriter binaryWriter = new BinaryWriter(output);
			int num = samples.Count * 2;
			binaryWriter.Write(Encoding.ASCII.GetBytes("RIFF"));
			binaryWriter.Write(36 + num);
			binaryWriter.Write(Encoding.ASCII.GetBytes("WAVE"));
			binaryWriter.Write(Encoding.ASCII.GetBytes("fmt "));
			binaryWriter.Write(16);
			binaryWriter.Write((short)1);
			binaryWriter.Write((short)channels);
			binaryWriter.Write(rate);
			binaryWriter.Write(rate * channels * 2);
			binaryWriter.Write((short)(channels * 2));
			binaryWriter.Write((short)16);
			binaryWriter.Write(Encoding.ASCII.GetBytes("data"));
			binaryWriter.Write(num);
			foreach (float sample in samples)
			{
				binaryWriter.Write((short)Mathf.Clamp(Mathf.RoundToInt(sample * 32767f), -32768, 32767));
			}
		}
	}
}
