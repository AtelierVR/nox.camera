using Nox.CCK.Utils;
using UnityEngine;
using UnityEngine.Events;

namespace Nox.Camera.Runtime {
	public sealed class CameraSource {
		private RenderTexture _texture;
		private int _width;
		private int _height;

		public RenderTexture Texture
			=> _texture;

		public int Width
			=> _width;

		public int Height
			=> _height;

		public readonly UnityEvent<RenderTexture> TextureChanged = new();

		public readonly UnityEvent<RenderTexture> Rendered = new();

		public bool Ensure(int width, int height) {
			width  = Mathf.Max(1, width);
			height = Mathf.Max(1, height);

			if (_texture != null && _width == width && _height == height)
				return false;

			Release();

			_width  = width;
			_height = height;
			_texture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) {
				name = "NoxCameraSource"
			};
			_texture.Create();

			TextureChanged.Invoke(_texture);
			return true;
		}

		public void Render(ICamera camera) {
			var view = camera?.Camera;

			if (view == null || _texture == null)
				return;

			var previousTarget  = view.targetTexture;
			var previousEnabled = view.enabled;

			try {
				view.enabled = true;

				if (CameraViewSettings.Mode == CameraCaptureMode.Photo || !CameraPhoto.Render(camera, _texture)) {
					view.targetTexture = _texture;
					view.Render();

					CameraEffects.Apply(camera, _texture);
				}
			} finally {
				view.targetTexture = previousTarget;
				view.enabled       = previousEnabled;
			}

			Rendered.Invoke(_texture);
		}

		public void Release() {
			if (_texture == null)
				return;

			_texture.Release();
			_texture.Destroy();
			_texture = null;
			_width   = 0;
			_height  = 0;

			TextureChanged.Invoke(null);
		}
	}
}
