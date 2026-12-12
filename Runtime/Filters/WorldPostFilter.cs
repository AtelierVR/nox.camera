using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Nox.Camera.Runtime {
	internal sealed class WorldPostFilter : ICameraFilter {
		public string Id
			=> "world";

		public int Compare(ICameraFilter other)
			=> other is WorldPostFilter
				? 0
				: -1;

		public bool Compatible(ICameraFilter other)
			=> true;

		public void Apply(ICamera camera, bool enabled) {
			var view = camera?.Camera;

			if (view != null && view.TryGetComponent(out UniversalAdditionalCameraData data))
				data.renderPostProcessing = enabled;
		}
	}
}
