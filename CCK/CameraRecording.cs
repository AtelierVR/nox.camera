using System.Collections.Generic;

namespace Nox.CCK.Camera {
	/// <summary>
	/// Cameras currently being recorded or streamed, by <see cref="ICamera.Id"/>. The recorder publishes
	/// here and any camera page reads it to keep the view alive (following the player, rendering frames)
	/// while a take runs, without knowing the recorder itself.
	/// </summary>
	public static class CameraRecording {
		private static readonly HashSet<string> _active = new();

		public static bool IsRecording(string id)
			=> !string.IsNullOrEmpty(id) && _active.Contains(id);

		/// <summary>Whether any camera is being recorded or streamed right now.</summary>
		public static bool Any
			=> _active.Count > 0;

		/// <summary>Called by the recorder when a take starts or stops.</summary>
		public static void Set(string id, bool recording) {
			if (string.IsNullOrEmpty(id))
				return;

			if (recording)
				_active.Add(id);
			else
				_active.Remove(id);
		}

		/// <summary>Forgets every take, when the recorder is released.</summary>
		public static void Clear()
			=> _active.Clear();
	}
}
