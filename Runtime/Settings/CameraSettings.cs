using System;
using UnityEngine;

namespace Nox.Camera.Runtime {
	[Serializable]
	public class CameraSettings {
		public string id = PortableCameraSpawner.DefaultId;

		public int width = 1280;

		public int height = 720;

		public float fieldOfView = 60f;

		public float nearClipPlane = 0.05f;

		public float farClipPlane = 1000f;

		public bool rendererEnabled = true;

		public bool streamEnabled = false;

		public string streamUrl;

		public bool usePhysicalProperties = false;

		public float focalLength = 35f;

		public Vector2 sensorSize = new Vector2(36f, 24f);

		public Vector2 lensShift = Vector2.zero;

		public float aperture = 16f;

		public float shutterSpeed = 0.005f;

		public int iso = 200;

		public int gateFit = 0;

		public float focusDistance = 10f;

		public float barrelClipping = 0.25f;

		public float anamorphism = 1f;

		public CameraSettings Clone()
			=> (CameraSettings)MemberwiseClone();
	}
}
