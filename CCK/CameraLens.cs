using UnityEngine;

namespace Nox.CCK.Camera {
	/// <summary>
	/// Advanced settings read and written on a <see cref="UnityEngine.Camera"/>, with the bounds Unity expects.
	/// Shared by the cameras that render a menu view.
	/// </summary>
	public static class CameraLens {
		public static float FieldOfView(UnityEngine.Camera view)
			=> view ? view.fieldOfView : 0f;

		public static void SetFieldOfView(UnityEngine.Camera view, float value) {
			if (view)
				view.fieldOfView = Mathf.Clamp(value, 1f, 179f);
		}

		public static bool Physical(UnityEngine.Camera view)
			=> view && view.usePhysicalProperties;

		public static void SetPhysical(UnityEngine.Camera view, bool value) {
			if (view)
				view.usePhysicalProperties = value;
		}

		public static float Iso(UnityEngine.Camera view)
			=> view ? view.iso : 0f;

		public static void SetIso(UnityEngine.Camera view, float value) {
			if (view)
				view.iso = Mathf.Max(1, Mathf.RoundToInt(value));
		}

		public static float Aperture(UnityEngine.Camera view)
			=> view ? view.aperture : 0f;

		public static void SetAperture(UnityEngine.Camera view, float value) {
			if (view)
				view.aperture = Mathf.Clamp(value, 0.1f, 64f);
		}

		public static float Shutter(UnityEngine.Camera view)
			=> view ? view.shutterSpeed : 0f;

		public static void SetShutter(UnityEngine.Camera view, float value) {
			if (view)
				view.shutterSpeed = Mathf.Clamp(value, 0.0001f, 10f);
		}

		public static float Focus(UnityEngine.Camera view)
			=> view ? view.focusDistance : 0f;

		public static void SetFocus(UnityEngine.Camera view, float value) {
			if (view)
				view.focusDistance = Mathf.Max(0.1f, value);
		}

		public static float Focal(UnityEngine.Camera view)
			=> view ? view.focalLength : 0f;

		public static void SetFocal(UnityEngine.Camera view, float value) {
			if (view)
				view.focalLength = Mathf.Clamp(value, 1f, 1000f);
		}

		public static float Near(UnityEngine.Camera view)
			=> view ? view.nearClipPlane : 0f;

		public static void SetNear(UnityEngine.Camera view, float value) {
			if (view)
				view.nearClipPlane = value;
		}

		public static float Far(UnityEngine.Camera view)
			=> view ? view.farClipPlane : 0f;

		public static void SetFar(UnityEngine.Camera view, float value) {
			if (view)
				view.farClipPlane = value;
		}

		public static float SensorWidth(UnityEngine.Camera view)
			=> view ? view.sensorSize.x : 0f;

		public static void SetSensorWidth(UnityEngine.Camera view, float value) {
			if (view)
				view.sensorSize = new Vector2(Mathf.Clamp(value, 0.1f, 1000f), view.sensorSize.y);
		}

		public static float SensorHeight(UnityEngine.Camera view)
			=> view ? view.sensorSize.y : 0f;

		public static void SetSensorHeight(UnityEngine.Camera view, float value) {
			if (view)
				view.sensorSize = new Vector2(view.sensorSize.x, Mathf.Clamp(value, 0.1f, 1000f));
		}
	}
}
