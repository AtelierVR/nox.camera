using System.Collections.Generic;
using UnityEngine.Events;

namespace Nox.Camera.Runtime {
	public partial class Main {
		public IReadOnlyList<ICameraFilter> Filters
			=> CameraFilterRegistry.All;

		public UnityEvent OnChanged
			=> CameraFilterRegistry.OnChanged;

		public bool Register(ICameraFilter filter)
			=> CameraFilterRegistry.Register(filter);

		public bool Unregister(ICameraFilter filter)
			=> CameraFilterRegistry.Unregister(filter);

		public bool IsEnabled(ICamera camera, string id)
			=> CameraFilterRegistry.IsEnabled(camera?.Id, id);

		public bool IsAvailable(ICamera camera, string id)
			=> CameraFilterRegistry.IsAvailable(camera?.Id, id);

		public bool SetEnabled(ICamera camera, string id, bool enabled)
			=> CameraFilterRegistry.SetEnabled(camera?.Id, id, enabled);

		private static void RegisterFilters() {
			CameraFilterRegistry.Register(new WorldPostFilter());
			CameraFilterRegistry.Register(new InvertFilter());
			CameraFilterRegistry.Register(new FlipHorizontalFilter());
			CameraFilterRegistry.Register(new FlipVerticalFilter());
			CameraFilterRegistry.Register(new GrayscaleFilter());
			CameraFilterRegistry.Register(new SepiaFilter());
			CameraFilterRegistry.Register(new ContrastFilter());
			CameraFilterRegistry.Register(new SaturationFilter());
			CameraFilterRegistry.Register(new VignetteFilter());
			CameraFilterRegistry.Register(new PixelateFilter());
			CameraFilterRegistry.Register(new WarmFilter());

			CameraFilterRegistry.EnableByDefault("world");
		}

		private static void UnregisterFilters()
			=> CameraFilterRegistry.Clear();
	}
}
