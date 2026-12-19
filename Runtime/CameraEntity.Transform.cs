using System;
using Nox.CCK.Utils;
using UnityEngine;

namespace Nox.Camera.Runtime {
	public sealed partial class CameraEntity {
		private const float LERP_TAU = 0.08f;

		private const float TELEPORT_DISTANCE = 3f;

		private Rigidbody _body;
		private Vector3 _targetPosition;
		private Quaternion _targetRotation;
		private bool _hasTarget;

		public void Apply(TransformObject transformObject, uint time = 0) {
			if (transformObject == null)
				return;

			if (transformObject.Flags.HasFlag(TransformFlags.Position)) {
				_targetPosition = transformObject.GetPosition();

				if (!_hasTarget)
					transform.position = _targetPosition;
			}

			if (transformObject.Flags.HasFlag(TransformFlags.Rotation)) {
				_targetRotation = transformObject.GetRotation();

				if (!_hasTarget)
					transform.rotation = _targetRotation;
			}

			_hasTarget = true;
			_updated   = DateTime.UtcNow;
		}

		private void FollowTarget() {
			if (IsOwner || !_hasTarget)
				return;

			var deltaTime = Time.deltaTime;

			if (deltaTime <= 0f)
				return;

			var factor = 1f - Mathf.Exp(-deltaTime / LERP_TAU);

			if (Vector3.Distance(transform.position, _targetPosition) > TELEPORT_DISTANCE)
				transform.position = _targetPosition;
			else
				transform.position = Vector3.Lerp(
					transform.position,
					_targetPosition,
					factor
				);

			transform.rotation = Quaternion.Slerp(
				transform.rotation,
				_targetRotation,
				factor
			);
		}
	}
}
