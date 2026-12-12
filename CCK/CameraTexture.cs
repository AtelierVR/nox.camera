using Nox.CCK.Utils;
using UnityEngine;
using UnityEngine.Events;

namespace Nox.CCK.Camera {
	public class CameraTexture {
		public readonly UnityEvent<RenderTexture> Changed = new();

		public readonly UnityEvent<RenderTexture> Rendered = new();

		private RenderTexture _texture;

		public RenderTexture Texture
			=> _texture;

		public bool Ensure(int width, int height) {
			if (_texture != null && _texture.width == width && _texture.height == height)
				return false;

			Release();

			_texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);

			Changed.Invoke(_texture);

			return true;
		}

		public void Render(UnityEngine.Camera camera) {
			if (camera == null || _texture == null)
				return;

			var target = camera.targetTexture;

			camera.targetTexture = _texture;
			camera.Render();
			camera.targetTexture = target;

			Rendered.Invoke(_texture);
		}

		public void Release() {
			if (_texture == null)
				return;

			_texture.Release();
			_texture.Destroy();

			_texture = null;
		}
	}
}
