using Nox.CCK.Interactions;
using Nox.Interactions;
using UnityEngine;

namespace Nox.Camera.Runtime {
	[AddComponentMenu("Nox/Camera/Camera Preview Button")]
	public class CameraPreviewButton : InteractTarget {
		public PortableCamera Camera;

		public override void OnRelease(ICursor cursor, in RaycastHit contact) {
			base.OnRelease(cursor, contact);

			if (Camera != null)
				PortableCameraMenu.Open(Camera.Id);
		}
	}
}
