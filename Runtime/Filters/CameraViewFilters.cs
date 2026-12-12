using System;

namespace Nox.Camera.Runtime {
	internal sealed class InvertFilter : CameraEffectFilter {
		public override string Id
			=> "invert";

		protected override CameraEffect Effect
			=> CameraEffect.Invert;
	}

	internal sealed class FlipHorizontalFilter : CameraEffectFilter {
		public override string Id
			=> "flip-horizontal";

		protected override CameraEffect Effect
			=> CameraEffect.Horizontal;

		protected override ICameraFilterOption[] DeclareOptions()
			=> Array.Empty<ICameraFilterOption>();
	}

	internal sealed class FlipVerticalFilter : CameraEffectFilter {
		public override string Id
			=> "flip-vertical";

		protected override CameraEffect Effect
			=> CameraEffect.Vertical;

		protected override ICameraFilterOption[] DeclareOptions()
			=> Array.Empty<ICameraFilterOption>();
	}
}
