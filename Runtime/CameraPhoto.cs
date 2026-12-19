using Nox.CCK.Utils;
using UnityEngine;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.Camera.Runtime {
	/// <summary>
	/// Photos that are not a plain view of the camera: a 360 panorama resampled into an equirectangular image,
	/// and the two eyes of a parallax pair. Both keep the height of the resolution.
	/// </summary>
	internal static class CameraPhoto {
		private const string SHADER = "shaders/equirect.shader";
		private const int FACE_MIN = 64;
		private const int FACE_MAX = 4096;
		private const int DEPTH = 24;

		/// <summary>
		/// Size a frame of that height takes once the shape is applied: two heights wide for a panorama,
		/// twice as wide for a parallax pair. Any other shape keeps the size it is given.
		/// </summary>
		public static Vector2Int OutputSize(Vector2Int size) {
			var height = Mathf.Max(1, size.y);

			switch (CameraViewSettings.Shape) {
				case CameraPhotoShape.Panorama:
					return new Vector2Int(height * 2, height);

				case CameraPhotoShape.Parallax:
					return new Vector2Int(Mathf.Max(1, size.x) * 2, height);

				default:
					return size;
			}
		}

		public static Texture2D Capture(ICamera camera, Vector2Int size) {
			var view = camera?.Camera;

			if (view == null || CameraViewSettings.Shape == CameraPhotoShape.Flat)
				return null;

			var target = CreateTarget(size.x, size.y);

			try {
				return Render(camera, target)
					? Read(target)
					: null;
			} finally {
				Release(target);
			}
		}

		/// <summary>
		/// Draws the shape of the camera into <paramref name="target"/>: a panorama and the two eyes of a parallax pair
		/// with the effects applied. Returns false when the shape is flat or the panorama shader is missing, so the
		/// caller can fall back to a plain render.
		/// </summary>
		public static bool Render(ICamera camera, RenderTexture target) {
			var view  = camera?.Camera;
			var shape = CameraViewSettings.Shape;

			if (view == null || target == null || shape == CameraPhotoShape.Flat)
				return false;

			var previous       = view.enabled;
			var previousTarget = view.targetTexture;

			view.enabled       = true;
			view.targetTexture = null;

			try {
				if (shape == CameraPhotoShape.Panorama) {
					var material = Material;

					if (material == null)
						return false;

					var panorama = CreateCube(Face(target.height / 2));

					try {
						view.RenderToCubemap(panorama);
						Graphics.Blit(panorama, target, material);
					} finally {
						Release(panorama);
					}

					CameraEffects.Apply(camera, target);
				} else {
					var eyeWidth = Mathf.Max(1, target.width / 2);

					RenderEye(camera, target, eyeWidth, target.height, -0.5f, 0);
					RenderEye(camera, target, eyeWidth, target.height, 0.5f, eyeWidth);
				}

				return true;
			} finally {
				view.targetTexture = previousTarget;
				view.enabled       = previous;
			}
		}

		/// <summary>
		/// Draws one eye of a parallax photo: the view from <paramref name="side"/> of the interpupillary distance,
		/// written into the <paramref name="x"/> half of the target with the effects of the camera applied.
		/// </summary>
		private static void RenderEye(ICamera camera, RenderTexture target, int width, int height, float side, int x) {
			var view = camera?.Camera;

			if (view == null || target == null || width <= 0 || height <= 0)
				return;

			var eye      = RenderTexture.GetTemporary(width, height, DEPTH, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
			var origin   = view.transform;
			var position = origin.position;

			try {
				eye.name = "NoxCameraEye";

				origin.position = position + origin.right * (CameraViewSettings.EyeSeparation * side);

				view.targetTexture = eye;
				view.Render();

				CameraEffects.Apply(camera, eye);

				Graphics.CopyTexture(eye, 0, 0, 0, 0, width, height, target, 0, 0, x, 0);
			} finally {
				origin.position    = position;
				view.targetTexture = null;
				RenderTexture.ReleaseTemporary(eye);
			}
		}

		private static int Face(int size)
			=> Mathf.Clamp(size, FACE_MIN, FACE_MAX);
		private static RenderTexture CreateCube(int size)
			=> new(size, size, DEPTH, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) {
				name      = "NoxCameraCubemap",
				dimension = UnityEngine.Rendering.TextureDimension.Cube
			};

		private static RenderTexture CreateTarget(int width, int height)
			=> new(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) {
				name = "NoxCameraPhoto"
			};

		private static void Release(RenderTexture texture) {
			if (!texture)
				return;

			texture.Release();
			texture.Destroy();
		}

		private static Texture2D Read(RenderTexture target) {
			var previous = RenderTexture.active;
			var width    = target.width;
			var height   = target.height;

			try {
				RenderTexture.active = target;

				var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
				texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
				texture.Apply();

				return texture;
			} finally {
				RenderTexture.active = previous;
			}
		}

		private static Material _material;

		private static Material Material {
			get {
				if (_material != null)
					return _material;

				var shader = Client.GetAsset<Shader>(SHADER);

				if (shader == null) {
					Logger.LogWarning($"Camera panorama shader '{SHADER}' is missing", tag: nameof(CameraPhoto));
					return null;
				}

				_material = new Material(shader) {
					name = "NoxCameraPanorama"
				};

				return _material;
			}
		}
	}
}
