using System;
using System.Collections.Generic;
using Nox.CCK.Language;
using Nox.CCK.Utils;
using UnityEngine.Events;

namespace Nox.Camera.Runtime {
	internal static class CameraFilterRegistry {
		private static readonly List<ICameraFilter> _filters = new();

		private static readonly HashSet<string> _defaults = new(StringComparer.OrdinalIgnoreCase);

		private static readonly Dictionary<string, HashSet<string>> _enabled = new(StringComparer.OrdinalIgnoreCase);

		public static readonly UnityEvent OnChanged = new();

		public static readonly UnityEvent OnOptionsChanged = new();

		public static IReadOnlyList<ICameraFilter> All
			=> _filters;

		public static bool Register(ICameraFilter filter) {
			if (filter == null || string.IsNullOrWhiteSpace(filter.Id))
				return false;

			if (_filters.Exists(other => string.Equals(other.Id, filter.Id, StringComparison.OrdinalIgnoreCase))) {
				Logger.LogWarning($"[Camera] filter '{filter.Id}' is already registered");
				return false;
			}

			var index = _filters.FindIndex(other => Compare(filter, other) < 0);

			if (index < 0)
				index = _filters.Count;

			_filters.Insert(index, filter);

			OnChanged.Invoke();
			return true;
		}

		public static bool Unregister(ICameraFilter filter) {
			if (filter == null || !_filters.Remove(filter))
				return false;

			OnChanged.Invoke();
			return true;
		}

		public static void Clear() {
			if (_filters.Count == 0)
				return;

			_filters.Clear();

			OnChanged.Invoke();
		}

		public static IEnumerable<string> Cameras
			=> _enabled.Keys;

		public static string[] EnabledOf(string cameraId)
			=> _enabled.TryGetValue(cameraId, out var state)
				? new List<string>(state).ToArray()
				: Array.Empty<string>();

		public static void Restore(
			string cameraId,
			IEnumerable<string> ids,
			IDictionary<string, Dictionary<string, object>> options
		) {
			if (string.IsNullOrWhiteSpace(cameraId))
				return;

			var state = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

			if (ids != null)
				foreach (var id in ids)
					if (!string.IsNullOrWhiteSpace(id))
						state.Add(id);

			_enabled[cameraId] = state;

			if (options == null)
				return;

			foreach (var entry in options)
				if (Find(entry.Key) is CameraEffectFilter filter)
					filter.Settings.Restore(cameraId, entry.Value);
		}

		public static ICameraFilter Find(string id)
			=> _filters.Find(filter => string.Equals(filter.Id, id, StringComparison.OrdinalIgnoreCase));

		public static bool HasOptions(ICameraFilter filter)
			=> filter is ICameraFilterOptions options && options.Options(null).Count > 0;

		public static bool IsAdjustable(string id)
			=> HasOptions(Find(id));

		public static IReadOnlyList<ICameraFilterOption> OptionsOf(ICameraFilter filter, ICamera camera)
			=> filter is ICameraFilterOptions options
				? options.Options(camera)
				: Array.Empty<ICameraFilterOption>();

		public static void SetOption(ICamera camera, string id, string option, object value) {
			if (camera == null || string.IsNullOrEmpty(camera.Id))
				return;

			if (Find(id) is not CameraEffectFilter filter)
				return;

			if (filter.Settings.Find(camera.Id, option) is not { } declared)
				return;

			declared.Value = value;

			filter.Apply(camera, IsEnabled(camera.Id, id));

			OnOptionsChanged.Invoke();
		}

		public static void ResetOptions(ICamera camera, string id) {
			if (camera == null || string.IsNullOrEmpty(camera.Id))
				return;

			if (Find(id) is not CameraEffectFilter filter)
				return;

			filter.Settings.Reset(camera.Id);

			filter.Apply(camera, IsEnabled(camera.Id, id));

			OnOptionsChanged.Invoke();
		}

		public static Dictionary<string, Dictionary<string, object>> OptionsOf(string cameraId) {
			var options = new Dictionary<string, Dictionary<string, object>>(StringComparer.OrdinalIgnoreCase);

			if (string.IsNullOrEmpty(cameraId))
				return options;

			foreach (var filter in _filters)
				if (filter is CameraEffectFilter effect && effect.Settings.Count > 0)
					options[filter.Id] = effect.Settings.Snapshot(cameraId);

			return options;
		}

		public static void EnableByDefault(string id) {
			if (string.IsNullOrWhiteSpace(id))
				return;

			_defaults.Add(id);
		}

		public static bool IsEnabled(string cameraId, string id)
			=> For(cameraId)?.Contains(id) ?? false;

		public static bool IsAvailable(string cameraId, string id) {
			var filter = Find(id);

			if (filter == null)
				return false;

			foreach (var other in _filters) {
				if (ReferenceEquals(other, filter) || !IsEnabled(cameraId, other.Id))
					continue;

				if (!filter.Compatible(other) || !other.Compatible(filter))
					return false;
			}

			return true;
		}

		public static bool SetEnabled(string cameraId, string id, bool enabled) {
			var state = For(cameraId);

			if (state == null || Find(id) == null)
				return false;

			var changed = enabled
				? state.Add(id)
				: state.Remove(id);

			if (changed)
				OnChanged.Invoke();

			return changed;
		}

		public static void Apply(ICamera camera) {
			if (camera?.Camera == null)
				return;

			foreach (var filter in _filters)
				filter.Apply(camera, IsEnabled(camera.Id, filter.Id));
		}

		private static HashSet<string> For(string cameraId) {
			if (string.IsNullOrWhiteSpace(cameraId))
				return null;

			if (_enabled.TryGetValue(cameraId, out var state))
				return state;

			_enabled[cameraId] = state = new HashSet<string>(_defaults, StringComparer.OrdinalIgnoreCase);

			return state;
		}

		public static string Label(ICameraFilter filter)
			=> CameraText.Label($"camera.filter.{filter.Id}");

		public static string Icon(ICameraFilter filter)
			=> $"ui:icons/camera/{filter.Id}.png";

		public static string OptionLabel(ICameraFilter filter, ICameraFilterOption option)
			=> CameraText.Label($"camera.filter.{filter.Id}.{option.Id}");

		private static int Compare(ICameraFilter left, ICameraFilter right) {
			if (ReferenceEquals(left, right))
				return 0;

			var order = left.Compare(right);

			return order != 0
				? order
				: string.Compare(left.Id, right.Id, StringComparison.OrdinalIgnoreCase);
		}
	}
}
