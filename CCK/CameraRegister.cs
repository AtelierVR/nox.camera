using Nox.Camera;
using Nox.CCK.Events;

namespace Nox.CCK.Camera {
	public static class CameraRegister {
		public static readonly NoxEvent<ICamera> OnRegister = new();

		public static readonly NoxEvent<ICamera> OnUnRegister = new();

		public static void Register(ICamera camera) {
			if (camera == null)
				return;

			OnRegister.Invoke(camera);
		}

		public static void UnRegister(ICamera camera) {
			if (camera == null)
				return;

			OnUnRegister.Invoke(camera);
		}
	}
}
