using System.Collections.Generic;

namespace Nox.Camera.Runtime {
	internal abstract class CameraEffectFilter : ICameraFilter, ICameraFilterOptions {
		public const string AMOUNT = "amount";

		private CameraFilterOptions _options;

		public abstract string Id { get; }

		protected abstract CameraEffect Effect { get; }

		/// <summary>Value written when the filter is off, so the shader goes back to a neutral pass.</summary>
		protected virtual float Neutral
			=> 0f;

		public CameraFilterOptions Settings
			=> _options ??= new CameraFilterOptions(DeclareOptions());

		public IReadOnlyList<ICameraFilterOption> Options(ICamera camera)
			=> Settings.Options(camera);

		protected virtual ICameraFilterOption[] DeclareOptions()
			=> new[] { CameraFilterOption.Range(AMOUNT, 0f, 1f, 1f) };

		public virtual int Compare(ICameraFilter other)
			=> other is WorldPostFilter
				? 1
				: 0;

		public virtual bool Compatible(ICameraFilter other)
			=> true;

		public float Amount(ICamera camera)
			=> Settings.Number(camera?.Id, AMOUNT, 1f);

		public virtual void Apply(ICamera camera, bool enabled) {
			var id = camera?.Id;

			if (string.IsNullOrEmpty(id))
				return;

			CameraEffects.SetValue(
				id,
				Effect,
				enabled
					? On(camera)
					: Neutral
			);
		}

		protected float On(ICamera camera)
			=> Settings.Count > 0
				? Amount(camera)
				: 1f;
	}
}
