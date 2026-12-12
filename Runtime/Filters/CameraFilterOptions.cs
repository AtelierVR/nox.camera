using System;
using System.Collections.Generic;

namespace Nox.Camera.Runtime {
	internal sealed class CameraFilterOptions : ICameraFilterOptions {
		private readonly ICameraFilterOption[] _prototypes;

		private readonly Dictionary<string, ICameraFilterOption[]> _cameras = new(StringComparer.OrdinalIgnoreCase);

		public CameraFilterOptions(params ICameraFilterOption[] options)
			=> _prototypes = options ?? Array.Empty<ICameraFilterOption>();

		public int Count
			=> _prototypes.Length;

		public IReadOnlyList<ICameraFilterOption> Options(ICamera camera)
			=> string.IsNullOrEmpty(camera?.Id)
				? _prototypes
				: For(camera.Id);

		public ICameraFilterOption Find(string cameraId, string option)
			=> string.IsNullOrEmpty(option)
				? null
				: Array.Find(
					string.IsNullOrEmpty(cameraId)
						? _prototypes
						: For(cameraId),
					declared => string.Equals(
						declared.Id,
						option,
						StringComparison.OrdinalIgnoreCase
					)
				);

		public float Number(string cameraId, string option, float fallback)
			=> Find(cameraId, option) is CameraRangeOption range
				? range.Number
				: fallback;

		public bool Flag(string cameraId, string option)
			=> Find(cameraId, option) is CameraToggleOption toggle
				&& toggle.Checked;

		public string Choice(string cameraId, string option)
			=> Find(cameraId, option) is CameraChoiceOption choice
				? choice.Choice
				: null;

		public Dictionary<string, object> Snapshot(string cameraId) {
			var snapshot = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

			foreach (var option in For(cameraId))
				snapshot[option.Id] = option.Value;

			return snapshot;
		}

		public void Restore(string cameraId, IDictionary<string, object> values) {
			if (values == null || string.IsNullOrEmpty(cameraId))
				return;

			foreach (var entry in values)
				if (Find(cameraId, entry.Key) is { } option)
					option.Value = entry.Value;
		}

		public void Reset(string cameraId) {
			if (string.IsNullOrEmpty(cameraId))
				return;

			_cameras.Remove(cameraId);

			For(cameraId);
		}

		private ICameraFilterOption[] For(string cameraId) {
			if (_cameras.TryGetValue(cameraId, out var options))
				return options;

			options = new ICameraFilterOption[_prototypes.Length];

			for (var index = 0; index < options.Length; index++)
				options[index] = _prototypes[index].Clone();

			_cameras[cameraId] = options;

			return options;
		}
	}
}
