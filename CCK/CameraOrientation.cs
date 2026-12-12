using System;

namespace Nox.CCK.Camera {
	[Serializable]
	public readonly struct CameraOrientation : IEquatable<CameraOrientation> {
		public static readonly CameraOrientation Front = new("front");

		public static readonly CameraOrientation Behind = new("behind");

		public readonly string Value;

		public CameraOrientation(string value)
			=> Value = value;

		public bool Equals(CameraOrientation other)
			=> string.Equals(Value, other.Value, StringComparison.OrdinalIgnoreCase);

		public override bool Equals(object obj)
			=> obj is CameraOrientation other && Equals(other);

		public override int GetHashCode()
			=> Value == null ? 0 : StringComparer.OrdinalIgnoreCase.GetHashCode(Value);

		public override string ToString()
			=> Value;

		public static implicit operator string(CameraOrientation orientation)
			=> orientation.Value;

		public static bool operator ==(CameraOrientation left, CameraOrientation right)
			=> left.Equals(right);

		public static bool operator !=(CameraOrientation left, CameraOrientation right)
			=> !left.Equals(right);
	}
}
