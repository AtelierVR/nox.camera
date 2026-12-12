using System.Collections.Generic;
using UnityEngine.Events;

namespace Nox.Camera {
	public interface ICameraFilterAPI {
		IReadOnlyList<ICameraFilter> Filters { get; }

		UnityEvent OnChanged { get; }

		bool Register(ICameraFilter filter);

		bool Unregister(ICameraFilter filter);

		bool IsEnabled(ICamera camera, string id);

		bool IsAvailable(ICamera camera, string id);

		bool SetEnabled(ICamera camera, string id, bool enabled);
	}
}
