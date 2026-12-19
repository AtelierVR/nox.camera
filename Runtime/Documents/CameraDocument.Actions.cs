using System;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Utils;
using Nox.UI.Audio;
using UnityEngine;
using static Nox.Camera.Runtime.CameraViewSettings;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.Camera.Runtime {
	public sealed partial class CameraDocument {
		private const float COUNT_STEP = 0.1f;

		private const float SHUTTER_PULSE = 0.12f;

		private const float FLASH_DURATION = 0.24f;

		private const float FLASH_STEP_MAX = 0.05f;

		private const float FLASH_ALPHA = 0.35f;

		private const float FPS_MIN = 0f;

		private const float FPS_MAX = 120f;

		private static void Spawn() {
			var id = PortableCameraSpawner.NextId();

			PortableCameraSpawner.Spawn(id);
			PortableCameraSpawner.SetCurrent(id);
		}

		private static void DespawnCurrent()
			=> PortableCameraSpawner.Despawn(PortableCameraSpawner.CurrentId);

		private void CycleProfile(ICameraProfile profile) {
			var profiles = profile.Profiles;

			if (profiles == null || profiles.Length == 0)
				return;

			var index = Array.FindIndex(
				profiles,
				value => string.Equals(value, profile.CurrentProfile, StringComparison.OrdinalIgnoreCase)
			);

			profile.CurrentProfile = profiles[(index + 1) % profiles.Length];
			RefreshOverlay();
		}

		private static void ToggleFoldout()
			=> Expanded = !Expanded;

		private static void ToggleGrid()
			=> CameraViewSettings.Grid = !CameraViewSettings.Grid;

		/// <summary>
		/// Destination of a stream: what the page typed, or the default URL of this camera, named after its id
		/// (<c>spout://0</c> on Windows, <c>syphon://0</c> on macOS, <c>pipewire://0</c> on Linux). A destination is only
		/// a string, the backend opens it.
		/// </summary>
		internal static string StreamDestination(ICamera camera) {
			var typed = CameraViewSettings.StreamTarget;

			if (!string.IsNullOrWhiteSpace(typed))
				return typed.Contains("://", StringComparison.Ordinal)
					? typed.Trim()
					: CameraRecord.Stream + typed.Trim();

			return CameraRecord.Stream + camera?.Id;
		}

		/// <summary>
		/// Starts or stops a capture: the same take for a record and for a stream, only the destination differs (a
		/// record leaves it empty, so the recorder names a file in the screenshots folder).
		/// </summary>
		private void ToggleCapture(ICamera camera, string target) {
			var recording = CameraRecord.IsRecording(camera.Id);

			if (!CameraRecord.Toggle(camera, target)) {
				Logger.LogWarning(
					$"Camera '{camera.Id}': the capture '{(string.IsNullOrEmpty(target) ? "record" : target)}' could not start.",
					tag: nameof(CameraDocument)
				);
				return;
			}

			if (Context?.Tab?.Menu is IAudioMenu audio)
				audio.Play(recording ? MenuSound.RecordingStop : MenuSound.RecordingStart);
		}

		private void SetStreamTarget(string target) {
			SetStreamTargetSilent(target);
			RefreshOverlay();
		}

		private static void SetTimer(float delay)
			=> SetDelaySilent(Mathf.Round(delay));

		private void PickResolution(int resolution) {
			var previous = CameraViewSettings.Resolution;

			CameraViewSettings.Resolution = resolution;

			if (previous != resolution)
				ApplySize();
		}

		private void ApplySize() {
			if (_camera is not ICameraResolution camera)
				return;

			var size = Size;

			camera.SetResolution(size.x, size.y);
		}

		private static void ToggleMask(int mask)
			=> Mask = (Mask & mask) == mask
				? Mask & ~mask
				: Mask | mask;

		private void ToggleFilter(string id) {
			var camera = _camera;

			if (camera == null)
				return;

			CameraFilterRegistry.SetEnabled(
				camera.Id,
				id,
				!CameraFilterRegistry.IsEnabled(camera.Id, id)
			);
		}

		private void ResetFilter(string id) {
			var camera = _camera;

			if (camera == null)
				return;

			CameraFilterRegistry.ResetOptions(camera, id);

			RefreshOverlay();
		}

		internal static void ApplyView(ICamera camera) {
			var view = camera?.Camera;

			if (view == null)
				return;

			view.cullingMask = Mask;

			ApplyBackground(view);

			CameraFilterRegistry.Apply(camera);
		}

		private void CycleMode() {
			var count = Enum.GetValues(typeof(CameraCaptureMode)).Length;
			var mode = Mode;

			for (var step = 0; step < count; step++) {
				mode = (CameraCaptureMode)(((int)mode + 1) % count);

				if (Available(mode))
					break;
			}

			Mode = mode;
			ApplyMode(mode);

			RefreshOverlay();
		}

		private bool Available(CameraCaptureMode mode)
			=> mode != CameraCaptureMode.Stream
				|| _camera != null
				&& CameraRecord.Supports(StreamDestination(_camera));

		private void ApplyMode(CameraCaptureMode mode) {
			CameraViewSettings.Resolution = mode switch {
				CameraCaptureMode.Photo => 3,
				CameraCaptureMode.Video => 1,
				_ => 0
			};

			ApplySize();
		}

		private static string ModeIcon(CameraCaptureMode mode)
			=> mode switch {
				CameraCaptureMode.Video => "ui:icons/mode/record.png",
				CameraCaptureMode.Stream => "ui:icons/mode/stream.png",
				_ => "ui:icons/mode/photo.png"
			};

		private static string ModeText(CameraCaptureMode mode)
			=> mode switch {
				CameraCaptureMode.Video => CameraText.Label("camera.mode.record"),
				CameraCaptureMode.Stream => CameraText.Label("camera.mode.stream"),
				_ => CameraText.Label("camera.mode.photo")
			};

		private static string SizeIcon(int resolution)
			=> resolution switch {
				0 => "ui:icons/resolution/sd.png",
				1 => "ui:icons/resolution/hd.png",
				2 => "ui:icons/resolution/hq.png",
				_ => "ui:icons/resolution/4k.png"
			};

		private static string ShapeIcon(CameraPhotoShape shape)
			=> shape switch {
				CameraPhotoShape.Panorama => "ui:icons/shape/panorama.png",
				CameraPhotoShape.Parallax => "ui:icons/shape/parallax.png",
				_ => "ui:icons/shape/flat.png"
			};

		private static string ShapeText(CameraPhotoShape shape)
			=> CameraText.Label($"camera.shape.{shape.ToString().ToLowerInvariant()}");

		private static string FpsIcon(int fps)
			=> fps <= 0
				? "ui:icons/fps/auto.png"
				: fps >= 48
					? "ui:icons/fps/60.png"
					: fps >= 27
						? "ui:icons/fps/30.png"
						: "ui:icons/fps/24.png";

		private static string FpsText(int fps)
			=> fps <= 0
				? CameraText.Label("camera.fps.auto")
				: Units.FormatNumber(fps, 0) + " fps";

		private static string RatioIcon(string id)
			=> string.IsNullOrEmpty(id)
				? "ui:icons/ratio/auto.png"
				: $"ui:icons/ratio/{id.Replace(':', '_')}.png";

		private static string RatioText(string id)
			=> string.IsNullOrEmpty(id)
				? CameraText.Label("camera.ratio.auto")
				: CameraText.Label($"camera.ratio.{id.Replace(':', '-')}");

		private void PickShape(CameraPhotoShape shape) {
			Shape = shape;
			ApplySize();
		}

		private void PickRatio(int ratio)
			=> Ratio = ratio;

		private static string TimerIcon(float delay)
			=> delay <= 0f
				? "ui:icons/timer/off.png"
				: delay < 4f
					? "ui:icons/timer/3.png"
					: delay < 6f
						? "ui:icons/timer/5.png"
						: "ui:icons/timer/10.png";

		private static string DelayText(float delay)
			=> delay <= 0f
				? CameraText.Label("camera.timer.off")
				: CameraText.Label("camera.timer.on", Mathf.RoundToInt(delay));

		private static void OpenScreenshots() {
			var folder = ScreenshotFolder;

			Directory.CreateDirectory(folder);
			Application.OpenURL(new Uri(folder).AbsoluteUri);
		}

		private static string ScreenshotFolder
			=> CameraOutputSettings.FolderPath;

		/// <summary>
		/// Takes a picture, whatever the mode: the screenshot action stays available while a record or a stream runs.
		/// </summary>
		private void Screenshot() {
			if (_camera == null)
				return;

			var delay = Delay;

			if (delay <= 0f) {
				Save();
				return;
			}

			_capture?.Cancel();
			_capture?.Dispose();
			_capture = new CancellationTokenSource();

			CaptureLater(delay, _capture.Token).Forget();
		}

		private async UniTaskVoid CaptureLater(float delay, CancellationToken token) {
			_remaining = delay;
			_counting = true;

			RefreshOverlay();

			var shown = Mathf.CeilToInt(delay);

			while (true) {
				await UniTask.Delay(
					TimeSpan.FromSeconds(COUNT_STEP),
					DelayType.UnscaledDeltaTime,
					PlayerLoopTiming.Update,
					token
				).SuppressCancellationThrow();

				if (token.IsCancellationRequested)
					break;

				_remaining = Mathf.Max(0f, _remaining - COUNT_STEP);

				var seconds = Mathf.CeilToInt(_remaining);

				if (seconds != shown) {
					shown = seconds;
					RefreshOverlay();

					if (_remaining > 0f)
						Play(CameraSounds.Tick);
				}

				if (_remaining > 0f)
					continue;

				StopCountdown();
				Save();
				PulseShutter().Forget();
				return;
			}

			StopCountdown();
		}

		private async UniTaskVoid PulseShutter() {
			_shutterPress = true;

			RefreshOverlay();

			await UniTask.Delay(
				TimeSpan.FromSeconds(SHUTTER_PULSE),
				DelayType.UnscaledDeltaTime,
				PlayerLoopTiming.Update
			);

			_shutterPress = false;

			RefreshOverlay();
		}

		private void StartFlash() {
			_flashAnim?.Cancel();
			_flashAnim?.Dispose();
			_flashAnim = new CancellationTokenSource();

			Flash(_flashAnim.Token).Forget();
		}

		private async UniTaskVoid Flash(CancellationToken token) {
			_flashAlpha = 1f;
			RefreshFlash();

			var elapsed = 0f;

			while (!token.IsCancellationRequested) {
				await UniTask.Yield(PlayerLoopTiming.Update, token).SuppressCancellationThrow();

				if (token.IsCancellationRequested)
					break;

				elapsed += Mathf.Min(Time.unscaledDeltaTime, FLASH_STEP_MAX);
				_flashAlpha = Mathf.Clamp01(1f - elapsed / FLASH_DURATION);

				RefreshFlash();

				if (_flashAlpha > 0f)
					continue;

				break;
			}

			_flashAlpha = 0f;
			RefreshFlash();
		}

		private void Cancel() {
			_capture?.Cancel();
			_capture?.Dispose();
			_capture = null;

			StopCountdown();
		}

		private void StopCountdown() {
			_counting = false;
			_remaining = 0f;
			_shutterHover = false;

			RefreshOverlay();
		}

		private void ShutterPress() {
			if (_counting) {
				Cancel();
				return;
			}

			var camera = _camera;

			if (camera == null)
				return;

			if (Mode == CameraCaptureMode.Stream) {
				ToggleCapture(camera, StreamDestination(camera));
				RefreshOverlay();

				return;
			}

			if (Mode == CameraCaptureMode.Video) {
				ToggleCapture(camera, null);
				RefreshOverlay();

				return;
			}

			Screenshot();
		}

		private void ShutterEnter() {
			if (_shutterHover)
				return;

			_shutterHover = true;

			if (_counting)
				RefreshOverlay();
		}

		private void ShutterExit() {
			if (!_shutterHover)
				return;

			_shutterHover = false;

			if (_counting)
				RefreshOverlay();
		}

		private void Save() {
			var camera = _camera;

			if (camera == null)
				return;

			var texture = Capture(camera);

			if (texture == null)
				return;

			try {
				File.WriteAllBytes(
					CameraOutputSettings.PhotoPath(camera.Id),
					CameraOutputSettings.Encode(
						texture,
						CameraOutputSettings.Photo,
						CameraCaptureMetadata.Build(camera, texture, CameraOutputSettings.Photo, "photo")
					)
				);
			} finally {
				texture.Destroy();
			}

			Play(CameraSounds.Shutter);

			StartFlash();
			CameraNetwork.EmitShot(camera);
		}

		private static Texture2D Capture(ICamera camera) {
			var size = PhotoSize;

			return Shape != CameraPhotoShape.Flat
				? CameraPhoto.Capture(camera, size)
				: CaptureView(camera, size);
		}

		private void Play(AudioClip clip) {
			if (clip == null)
				return;

			if (Context?.Tab?.Menu is IAudioMenu audio)
				audio.Play(clip);
		}

		private static Texture2D CaptureView(ICamera camera, Vector2Int size) {
			var view = camera.Camera;

			if (view == null)
				return null;

			var width = Mathf.Max(1, size.x);
			var height = Mathf.Max(1, size.y);
			var previousActive  = RenderTexture.active;
			var previousTarget  = view.targetTexture;
			var previousEnabled = view.enabled;
			var target = RenderTexture.GetTemporary(
				width,
				height,
				24,
				RenderTextureFormat.ARGB32,
				RenderTextureReadWrite.sRGB
			);

			try {
				view.enabled       = true;
				view.targetTexture = target;
				view.Render();

				CameraEffects.Apply(camera, target);

				RenderTexture.active = target;

				var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
				texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
				texture.Apply();

				return texture;
			} finally {
				view.targetTexture   = previousTarget;
				view.enabled         = previousEnabled;
				RenderTexture.active = previousActive;
				RenderTexture.ReleaseTemporary(target);
			}
		}
	}
}
