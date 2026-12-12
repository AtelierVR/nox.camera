using Nox.CCK.Language;
using Nox.CCK.Sources;
using UnityEngine.Events;

namespace Nox.Camera {
	/// <summary>
	/// A camera that names and draws itself in the pages: the name a language resolves, and the icon it is
	/// listed with, given either already loaded or as the resource that holds it.
	/// </summary>
	public interface ICameraDetails : ICamera {
		Language Name { get; }

		ResourceTextureSource Icon { get; }

		/// <summary>Raised when <see cref="Name"/> or <see cref="Icon"/> changes.</summary>
		UnityEvent<ICameraDetails> OnDetailsChanged { get; }
	}
}
