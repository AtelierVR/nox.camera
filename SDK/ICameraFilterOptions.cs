using System.Collections.Generic;

namespace Nox.Camera {
	/// <summary>
	/// Settings a filter exposes, per camera: the instances handed over carry the value the camera holds.
	/// </summary>
	public interface ICameraFilterOptions {
		IReadOnlyList<ICameraFilterOption> Options(ICamera camera);
	}
}
