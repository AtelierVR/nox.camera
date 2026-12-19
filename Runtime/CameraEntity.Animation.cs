using UnityEngine;

namespace Nox.Camera.Runtime {
	public sealed partial class CameraEntity {
		private static readonly int ModeParameter = Animator.StringToHash("Mode");

		private static readonly int LiveParameter = Animator.StringToHash("Live");

		[SerializeField] private Animator animator;

		private bool _live;

		private Animator IndicatorAnimator
			=> animator != null ? animator : animator = GetComponent<Animator>();

		private string CameraId
			=> camera != null ? camera.Id : key;

		private void ApplyIndicator() {
			if (IndicatorAnimator == null)
				return;

			IndicatorAnimator.SetInteger(ModeParameter, _mode);
		}

		private void UpdateIndicator() {
			if (IndicatorAnimator == null)
				return;

			var live = !string.IsNullOrEmpty(CameraId) && CameraRecord.IsRecording(CameraId);

			if (live == _live)
				return;

			_live = live;
			IndicatorAnimator.SetBool(LiveParameter, live);
		}
	}
}
