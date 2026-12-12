using System;
using System.IO;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json;
using Nox.CCK.Utils;

namespace Nox.Camera.Runtime {
	internal static class CameraConfigStore {
		private const string FILE = "cameras.json";

		private const float SAVE_DELAY = 1f;

		private static string _folder;
		private static bool _dirty;

		public static void Load(string folder) {
			if (string.IsNullOrWhiteSpace(folder) || _folder != null)
				return;

			_folder = folder;

			Read();

			CameraFilterRegistry.OnChanged.AddListener(Save);
			CameraFilterRegistry.OnOptionsChanged.AddListener(RequestSave);
		}

		public static void Release() {
			if (_folder == null)
				return;

			CameraFilterRegistry.OnChanged.RemoveListener(Save);
			CameraFilterRegistry.OnOptionsChanged.RemoveListener(RequestSave);

			if (_dirty)
				Save();

			_folder = null;
		}

		public static void RequestSave() {
			if (_dirty || _folder == null)
				return;

			_dirty = true;

			Flush().Forget();
		}

		private static async UniTaskVoid Flush() {
			await UniTask.Delay(TimeSpan.FromSeconds(SAVE_DELAY), DelayType.UnscaledDeltaTime);

			if (!_dirty)
				return;

			_dirty = false;

			Save();
		}

		private static void Read() {
			var path = Path.Combine(_folder, FILE);

			if (!File.Exists(path))
				return;

			try {
				var configs = JsonConvert.DeserializeObject<CameraConfigs>(File.ReadAllText(path));

				if (configs == null)
					return;

				CameraOutputSettings.Apply(configs.Output);

				if (configs.Cameras == null)
					return;

				foreach (var entry in configs.Cameras)
					CameraFilterRegistry.Restore(entry.Key, entry.Value?.Filters, entry.Value?.Options);
			} catch (Exception error) {
				Logger.LogWarning($"Could not read '{path}': {error.Message}", tag: nameof(CameraConfigStore));
			}
		}

		private static void Save() {
			if (string.IsNullOrWhiteSpace(_folder))
				return;

			var configs = new CameraConfigs { Output = CameraOutputSettings.Config };

			foreach (var camera in CameraFilterRegistry.Cameras)
				configs.Cameras[camera] = new CameraConfig {
					Filters = CameraFilterRegistry.EnabledOf(camera),
					Options = CameraFilterRegistry.OptionsOf(camera)
				};

			try {
				Directory.CreateDirectory(_folder);
				File.WriteAllText(
					Path.Combine(_folder, FILE),
					JsonConvert.SerializeObject(configs, Formatting.Indented)
				);
			} catch (Exception error) {
				Logger.LogWarning($"Could not write '{FILE}': {error.Message}", tag: nameof(CameraConfigStore));
			}
		}
	}
}
