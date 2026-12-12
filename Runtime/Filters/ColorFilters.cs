namespace Nox.Camera.Runtime {
	internal sealed class GrayscaleFilter : CameraEffectFilter {
		public override string Id
			=> "grayscale";

		protected override CameraEffect Effect
			=> CameraEffect.Grayscale;

		public override bool Compatible(ICameraFilter other)
			=> other is not SepiaFilter;
	}

	internal sealed class SepiaFilter : CameraEffectFilter {
		public override string Id
			=> "sepia";

		protected override CameraEffect Effect
			=> CameraEffect.Sepia;

		public override bool Compatible(ICameraFilter other)
			=> other is not GrayscaleFilter;
	}

	internal sealed class ContrastFilter : CameraEffectFilter {
		public override string Id
			=> "contrast";

		protected override CameraEffect Effect
			=> CameraEffect.Contrast;

		protected override float Neutral
			=> 1f;

		protected override ICameraFilterOption[] DeclareOptions()
			=> new[] { CameraFilterOption.Range(AMOUNT, 0.4f, 2.2f, 1.4f, 0.05f) };
	}

	internal sealed class SaturationFilter : CameraEffectFilter {
		public override string Id
			=> "saturation";

		protected override CameraEffect Effect
			=> CameraEffect.Saturation;

		protected override float Neutral
			=> 1f;

		protected override ICameraFilterOption[] DeclareOptions()
			=> new[] { CameraFilterOption.Range(AMOUNT, 0f, 2.4f, 1.6f, 0.1f) };
	}

	internal sealed class VignetteFilter : CameraEffectFilter {
		public const string SHAPE = "shape";

		public override string Id
			=> "vignette";

		protected override CameraEffect Effect
			=> CameraEffect.Vignette;

		protected override ICameraFilterOption[] DeclareOptions()
			=> new[] {
				CameraFilterOption.Range(AMOUNT, 0f, 1f, 0.85f, 0.05f),
				CameraFilterOption.Toggle(SHAPE, false)
			};

		public override void Apply(ICamera camera, bool enabled) {
			base.Apply(camera, enabled);

			var id = camera?.Id;

			if (string.IsNullOrEmpty(id))
				return;

			CameraEffects.SetValue(
				id,
				CameraEffect.VignetteShape,
				enabled && Settings.Flag(id, SHAPE) ? 1f : 0f
			);
		}
	}

	internal sealed class PixelateFilter : CameraEffectFilter {
		public override string Id
			=> "pixelate";

		protected override CameraEffect Effect
			=> CameraEffect.Pixelate;

		protected override float Neutral
			=> 1f;

		protected override ICameraFilterOption[] DeclareOptions()
			=> new[] { CameraFilterOption.Range(AMOUNT, 4f, 256f, 90f, 1f) };
	}

	internal sealed class WarmFilter : CameraEffectFilter {
		public const string TONE = "tone";

		public const string COOL = "cool";

		public override string Id
			=> "warm";

		protected override CameraEffect Effect
			=> CameraEffect.Tint;

		protected override ICameraFilterOption[] DeclareOptions()
			=> new[] {
				CameraFilterOption.Range(AMOUNT, 0f, 1f, 1f),
				CameraFilterOption.Choice(TONE, "warm", "cool")
			};

		public override void Apply(ICamera camera, bool enabled) {
			base.Apply(camera, enabled);

			var id = camera?.Id;

			if (string.IsNullOrEmpty(id))
				return;

			CameraEffects.SetValue(
				id,
				CameraEffect.TintTone,
				Settings.Choice(id, TONE) == COOL ? 1f : 0f
			);
		}
	}
}
