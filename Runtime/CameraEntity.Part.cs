using System;
using Nox.CCK.Entities;
using Nox.CCK.Utils;
using Nox.Entities;
using UnityEngine;

namespace Nox.Camera.Runtime {
	public sealed partial class CameraEntity {
		ushort IPart.Id
			=> (ushort)EntityRig.Base;

		public bool IsDirty {
			get => false;
			set { }
		}

		public DateTime Updated
			=> _updated;

		public Vector3 Position {
			get => transform.position;
			set => _targetPosition = value;
		}

		public Quaternion Rotation {
			get => transform.rotation;
			set => _targetRotation = value;
		}

		public Vector3 Scale {
			get => transform.localScale;
			set { }
		}

		public Vector3 Velocity {
			get => _body && !_body.isKinematic ? _body.linearVelocity : Vector3.zero;
			set { }
		}

		public Vector3 Angular {
			get => _body && !_body.isKinematic ? _body.angularVelocity : Vector3.zero;
			set { }
		}

		public TransformFlags Kind
			=> TransformFlags.Position | TransformFlags.Rotation;

		private DateTime _updated = DateTime.UtcNow;
	}
}
