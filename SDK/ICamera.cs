using UnityEngine;
using UnityEngine.Events;

namespace Nox.Camera {
	public interface ICamera {
		string Id { get; }

		UnityEngine.Camera Camera { get; }

		RenderTexture Texture { get; }

		bool Enabled { get; set; }

		UnityEvent<RenderTexture> TextureChanged { get; }

		UnityEvent<RenderTexture> TextureRendered { get; }

		UnityEvent<bool> EnabledChanged { get; }
	}
}
