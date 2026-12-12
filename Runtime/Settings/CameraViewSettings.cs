using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Nox.Camera.Runtime {
	public enum CameraCaptureMode {
		Photo,
		Video,
		Stream
	}

	public enum CameraPhotoShape {
		Flat,
		Panorama,
		Cube,
		Parallax
	}

	public readonly struct CameraPhotoRatio {
		public readonly string Id;
		public readonly float Value;

		public CameraPhotoRatio(string id, float value) {
			Id    = id;
			Value = value;
		}
	}

	public static class CameraViewSettings {
		public static readonly UnityEvent OnChanged = new();

		public const float MAX_EYE_SEPARATION = 0.065f;

		public static readonly Vector2Int[] Sizes = {
			new(1280, 720),
			new(1920, 1080),
			new(2560, 1440),
			new(3840, 2160),
			new(7680, 4320)
		};

		public static readonly CameraPhotoRatio[] Ratios = {
			new(string.Empty, 0f),
			new("16:9", 16f / 9f),
			new("21:9", 21f / 9f),
			new("9:16", 9f / 16f),
			new("9:21", 9f / 21f),
			new("4:3", 4f / 3f),
			new("1:1", 1f)
		};

		private static bool _expanded;
		private static bool _grid;
		private static CameraCaptureMode _mode = CameraCaptureMode.Photo;
		private static float _delay;
		private static int _fps;
		private static int _resolution = 3;
		private static CameraPhotoShape _shape = CameraPhotoShape.Flat;
		private static float _parallax = 1f;
		private static int _ratio;
		private static int _mask = ~0;
		private static bool _maskSeeded;
		private static string _streamTarget = string.Empty;

		public static bool Expanded {
			get => _expanded;
			set => Set(ref _expanded, value);
		}

		public static bool Grid {
			get => _grid;
			set => Set(ref _grid, value);
		}

		public static CameraCaptureMode Mode {
			get => _mode;
			set => Set(ref _mode, value);
		}

		public static float Delay {
			get => _delay;
			set => Set(ref _delay, value);
		}

		/// <summary>
		/// Timer set by a slider: the page refreshes when the slider closes, never on every step of the drag.
		/// </summary>
		public static void SetDelaySilent(float delay)
			=> _delay = Mathf.Max(0f, delay);

		public static int Resolution {
			get => _resolution;
			set => Set(ref _resolution, Mathf.Clamp(value, 0, Sizes.Length - 1));
		}

		/// <summary>Capture rate of a video or a stream; zero follows the frame rate of the game.</summary>
		public static int Fps {
			get => _fps;
			set => Set(ref _fps, Mathf.Clamp(value, 0, 240));
		}

		/// <summary>
		/// Where a stream goes: a URL the native backend opens (<c>rtmp://host/app/key</c>, <c>srt://host:port</c>,
		/// <c>spout://name</c> on Windows, <c>syphon://name</c> on macOS, <c>pipewire://name</c> on Linux), or empty to
		/// use the default URL of the camera.
		/// </summary>
		public static string StreamTarget {
			get => _streamTarget;
			set => Set(ref _streamTarget, value ?? string.Empty);
		}

		/// <summary>Destination typed in a field: the page refreshes when the field is submitted, not on every key.</summary>
		public static void SetStreamTargetSilent(string target)
			=> _streamTarget = target?.Trim() ?? string.Empty;

		/// <summary>Rate set by a slider: the page refreshes when the slider closes, never on every step of the drag.</summary>
		public static void SetFpsSilent(int fps)
			=> _fps = Mathf.Clamp(fps, 0, 240);

		public static Vector2Int Size
			=> Sizes[Resolution];

		public static CameraPhotoShape Shape {
			get => _shape;
			set => Set(ref _shape, value);
		}

		/// <summary>
		/// Eye separation of a parallax photo, as a fraction of <see cref="MAX_EYE_SEPARATION"/>: the menu animates
		/// it to move the point of view of the picture.
		/// </summary>
		public static float Parallax {
			get => _parallax;
			set => Set(ref _parallax, Mathf.Clamp01(value));
		}

		/// <summary>Separation set by a slider: the page refreshes when the slider closes, never on every step.</summary>
		public static void SetParallaxSilent(float value)
			=> _parallax = Mathf.Clamp01(value);

		public static float EyeSeparation
			=> MAX_EYE_SEPARATION * _parallax;

		public static int Ratio {
			get => _ratio;
			set => Set(ref _ratio, Mathf.Clamp(value, 0, Ratios.Length - 1));
		}

		public static CameraPhotoRatio PhotoRatio
			=> Ratios[Ratio];

		/// <summary>Image a photo produces: the height of the resolution, and the width the shape and ratio ask for.</summary>
		public static Vector2Int PhotoSize {
			get {
				var size = Size;

				if (Shape != CameraPhotoShape.Flat)
					return CameraPhoto.OutputSize(size);

				var ratio = PhotoRatio.Value;

				return ratio <= 0f
					? size
					: new Vector2Int(Mathf.RoundToInt(size.y * ratio), size.y);
			}
		}

		public static int Mask {
			get => _mask;
			set => Set(ref _mask, value);
		}

		/// <summary>Takes the mask of the first camera a page shows, so it starts with what that camera renders.</summary>
		public static void SeedMask(int mask) {
			if (_maskSeeded)
				return;

			_maskSeeded = true;
			_mask       = mask;
		}

		private static CameraClearFlags _clearFlags = CameraClearFlags.Skybox;
		private static Color _background = Color.black;
		private static bool _clearSeeded;

		/// <summary>Whether the world is out of the mask: the picture is then drawn over a transparent background.</summary>
		public static bool Transparent
			=> (Mask & CameraMaskGroup.MaskOf(CameraMaskGroup.World)) == 0;

		/// <summary>
		/// Clears the view the way the page asks: the background of the camera it was created with, or transparent
		/// black once the world is hidden. The format of every target keeps the alpha, so a photo, a video and a
		/// stream share the same result.
		/// </summary>
		public static void ApplyBackground(UnityEngine.Camera view) {
			if (view == null)
				return;

			if (!_clearSeeded) {
				_clearSeeded = true;
				_clearFlags  = view.clearFlags;
				_background  = view.backgroundColor;
			}

			view.clearFlags      = Transparent
				? CameraClearFlags.SolidColor
				: _clearFlags;
			view.backgroundColor = Transparent
				? new Color(0f, 0f, 0f, 0f)
				: _background;
		}

		private static void Set<T>(ref T field, T value) {
			if (EqualityComparer<T>.Default.Equals(field, value))
				return;

			field = value;
			OnChanged.Invoke();
		}
	}
}
