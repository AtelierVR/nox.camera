using UnityEngine;

namespace Nox.Camera {
	public interface ICameraMenu : ICamera, ICameraProfile {
		Transform Frame { get; }
	}
}
