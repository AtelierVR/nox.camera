using UnityEngine;

namespace Nox.Camera.Runtime {
	internal static class CameraSounds {
		private const string TICK = "audio/tick.wav";

		private const string SHUTTER = "audio/shutter.wav";

		private static AudioClip _tick;

		private static AudioClip _shutter;

		public static AudioClip Tick {
			get {
				if (_tick == null)
					_tick = Client.GetAsset<AudioClip>(TICK);

				return _tick;
			}
		}

		public static AudioClip Shutter {
			get {
				if (_shutter == null)
					_shutter = Client.GetAsset<AudioClip>(SHUTTER);

				return _shutter;
			}
		}

		public static void Preload() {
			if (_tick == null)
				_tick = Client.GetAsset<AudioClip>(TICK);

			if (_shutter == null)
				_shutter = Client.GetAsset<AudioClip>(SHUTTER);
		}

		public static void Release() {
			if (_tick != null) {
				Resources.UnloadAsset(_tick);
				_tick = null;
			}

			if (_shutter != null) {
				Resources.UnloadAsset(_shutter);
				_shutter = null;
			}
		}
	}
}

