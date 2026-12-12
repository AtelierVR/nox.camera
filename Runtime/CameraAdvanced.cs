using UnityEngine;
using UnityEngine.Events;
using static UnityEngine.Camera;

namespace Nox.Camera.Runtime {
	/// <summary>
	/// Advanced settings of a camera, read and written through <see cref="ICameraLens"/> when the camera owns
	/// them (a portable camera keeps its settings and reapplies them), on the
	/// <see cref="UnityEngine.Camera"/> it renders through otherwise.
	/// </summary>
	internal static class CameraAdvanced {
		public static float FieldOfView(ICamera camera)
			=> camera is ICameraLens lens
				? lens.FieldOfView
				: view(camera)?.fieldOfView ?? 0f;

		public static bool Physical(ICamera camera)
			=> camera is ICameraLens lens
				? lens.Physical
				: view(camera)?.usePhysicalProperties ?? false;

		public static float Iso(ICamera camera)
			=> camera is ICameraLens lens
				? lens.Iso
				: view(camera)?.iso ?? 0f;

		public static float Aperture(ICamera camera)
			=> camera is ICameraLens lens
				? lens.Aperture
				: view(camera)?.aperture ?? 0f;

		public static float Shutter(ICamera camera)
			=> camera is ICameraLens lens
				? lens.Shutter
				: view(camera)?.shutterSpeed ?? 0f;

		public static float Focus(ICamera camera)
			=> camera is ICameraLens lens
				? lens.Focus
				: view(camera)?.focusDistance ?? 0f;

		public static float Focal(ICamera camera)
			=> camera is ICameraLens lens
				? lens.Focal
				: view(camera)?.focalLength ?? 0f;

		public static float Near(ICamera camera)
			=> camera is ICameraLens lens
				? lens.Near
				: view(camera)?.nearClipPlane ?? 0f;

		public static float Far(ICamera camera)
			=> camera is ICameraLens lens
				? lens.Far
				: view(camera)?.farClipPlane ?? 0f;

		public static float SensorWidth(ICamera camera)
			=> camera is ICameraLens lens
				? lens.SensorWidth
				: view(camera)?.sensorSize.x ?? 0f;

		public static float SensorHeight(ICamera camera)
			=> camera is ICameraLens lens
				? lens.SensorHeight
				: view(camera)?.sensorSize.y ?? 0f;

		public static readonly UnityEvent Changed = new();

		public static void SetFieldOfView(ICamera camera, float value) {
			if (camera is ICameraLens lens)
				lens.FieldOfView = value;
			else if (view(camera) is { } target)
				target.fieldOfView = Mathf.Clamp(value, 1f, 179f);

			Notify();
		}

		public static void SetPhysical(ICamera camera, bool value) {
			if (value != Physical(camera)) {
				var target = view(camera);
				var sensor = SensorHeight(camera);

				if (value && target && target.gateFit != GateFitMode.Vertical)
					target.gateFit = GateFitMode.Vertical;

				if (sensor > 0f) {
					if (value && FieldOfView(camera) > 0f)
						SetFocal(
							camera,
							sensor / (2f * Mathf.Tan(FieldOfView(camera) * 0.5f * Mathf.Deg2Rad))
						);
					else if (!value && Focal(camera) > 0f)
						SetFieldOfView(
							camera,
							2f * Mathf.Atan(sensor / (2f * Focal(camera))) * Mathf.Rad2Deg
						);
				}
			}

			ApplyPhysicalFlag(camera, value);
			Notify();
		}

		private static void ApplyPhysicalFlag(ICamera camera, bool value) {
			if (camera is ICameraLens lens)
				lens.Physical = value;
			else if (view(camera) is { } target)
				target.usePhysicalProperties = value;
		}

		public static void SetIso(ICamera camera, float value) {
			if (camera is ICameraLens lens)
				lens.Iso = value;
			else if (view(camera) is { } target)
				target.iso = Mathf.Max(1, Mathf.RoundToInt(value));

			Notify();
		}

		public static void SetAperture(ICamera camera, float value) {
			if (camera is ICameraLens lens)
				lens.Aperture = value;
			else if (view(camera) is { } target)
				target.aperture = Mathf.Clamp(value, 0.1f, 64f);

			Notify();
		}

		public static void SetShutter(ICamera camera, float value) {
			if (camera is ICameraLens lens)
				lens.Shutter = value;
			else if (view(camera) is { } target)
				target.shutterSpeed = Mathf.Clamp(value, 0.0001f, 10f);

			Notify();
		}

		public static void SetFocus(ICamera camera, float value) {
			if (camera is ICameraLens lens)
				lens.Focus = value;
			else if (view(camera) is { } target)
				target.focusDistance = Mathf.Max(0.1f, value);

			Notify();
		}

		public static void SetFocal(ICamera camera, float value) {
			if (camera is ICameraLens lens)
				lens.Focal = value;
			else if (view(camera) is { } target)
				target.focalLength = Mathf.Clamp(value, 1f, 1000f);

			Notify();
		}

		public static void SetNear(ICamera camera, float value) {
			if (camera is ICameraLens lens)
				lens.Near = value;
			else if (view(camera) is { } target)
				target.nearClipPlane = value;

			Notify();
		}

		public static void SetFar(ICamera camera, float value) {
			if (camera is ICameraLens lens)
				lens.Far = value;
			else if (view(camera) is { } target)
				target.farClipPlane = value;

			Notify();
		}

		public static void SetSensorWidth(ICamera camera, float value) {
			if (camera is ICameraLens lens)
				lens.SensorWidth = value;
			else if (view(camera) is { } target)
				target.sensorSize = new Vector2(
					Mathf.Clamp(value, 0.1f, 1000f),
					target.sensorSize.y
				);

			Notify();
		}

		public static void SetSensorHeight(ICamera camera, float value) {
			if (camera is ICameraLens lens)
				lens.SensorHeight = value;
			else if (view(camera) is { } target)
				target.sensorSize = new Vector2(
					target.sensorSize.x,
					Mathf.Clamp(value, 0.1f, 1000f)
				);

			Notify();
		}

		public static void Reset(ICamera camera) {
			var defaults = new CameraSettings();

			SetPhysical(camera, defaults.usePhysicalProperties);
			SetFieldOfView(camera, defaults.fieldOfView);
			SetIso(camera, defaults.iso);
			SetAperture(camera, defaults.aperture);
			SetShutter(camera, defaults.shutterSpeed);
			SetFocus(camera, defaults.focusDistance);
			SetFocal(camera, defaults.focalLength);
			SetNear(camera, defaults.nearClipPlane);
			SetFar(camera, defaults.farClipPlane);
			SetSensorWidth(camera, defaults.sensorSize.x);
			SetSensorHeight(camera, defaults.sensorSize.y);
		}

		private static void Notify()
			=> Changed.Invoke();

		private static UnityEngine.Camera view(ICamera camera)
			=> camera?.Camera;
	}
}
