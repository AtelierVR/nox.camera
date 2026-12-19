using System;
using System.Collections.Generic;
using System.Diagnostics;
using Cysharp.Threading.Tasks;
using Nox.CCK.Camera;
using Nox.CCK.Utils;
using Nox.Flux;
using UnityEngine;
using UnityEngine.Events;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.Camera.Runtime {
	/// <summary>
	/// Records or streams any <see cref="ICamera"/> through nox.flux: the camera pushes the texture it renders
	/// (<see cref="ICamera.TextureRendered"/>), so a portable camera, the menu camera or a mod camera all
	/// record the same way, and a panorama or a parallax records as it is displayed.
	/// </summary>
	internal static class CameraRecord {
		/// <summary>Time the recorder spends counting the frames the camera really delivers.</summary>
		private const double PROBE_SECONDS = 0.5;

		private static readonly double TicksToSeconds = 1.0 / Stopwatch.Frequency;

		private sealed class Take {
			public ICamera Camera;
			public FluxOutput Output;
			public string Target;
			public UnityAction<RenderTexture> Rendered;
			public IFluxOutput Sink;
			public RenderTexture Shaped;

			public long ProbeStarted;
			public int Frames;
			public bool Measured;
			public int Fps;
		}

		private static readonly Dictionary<string, Take> _takes = new();

		private static FluxNative _flux;
		private static bool _unavailable;

		/// <summary>
		/// Default destination of a stream: the picture is published as a shared texture, under the protocol of the
		/// platform (Spout on Windows, Syphon on macOS, PipeWire on Linux).
		/// </summary>
		public static string Stream {
			get {
				var platform = PlatformExtensions.RuntimePlatform;
				return platform switch {
					_ when platform == Platform.MacOS => "syphon://",
					_ when platform == Platform.Linux => "pipewire://",
					_ => "spout://"
				};
			}
		}

		public static bool IsRecording(string id)
			=> !string.IsNullOrEmpty(id) && _takes.ContainsKey(id);

		internal static FluxFormat[] Formats
			=> Client.API == null
				? Array.Empty<FluxFormat>()
				: Flux()?.Formats ?? Array.Empty<FluxFormat>();

		/// <summary>
		/// Whether the backend can open that destination: the native binary reads the URL itself (protocol, and for
		/// a file its extension and write permission), nothing about a destination is decided here.
		/// </summary>
		public static bool Supports(string target) {
			var flux = Flux();

			return flux != null && flux.Supports(target);
		}

		public static bool Toggle(ICamera camera, string target = null)
			=> camera == null
				? false
				: IsRecording(camera.Id)
					? Stop(camera.Id)
					: Start(camera, target);

		/// <summary>
		/// Opens a take on <paramref name="camera"/>: the picture goes to the destination URL given, or to a file in
		/// the screenshots folder when none is (a record is the same take with a <c>file://</c> destination). The
		/// encoder is opened on the first rendered frame, with the size that frame really has, so any camera records
		/// at its own resolution.
		/// </summary>
		public static bool Start(ICamera camera, string target = null) {
			var id = camera?.Id;

			if (string.IsNullOrEmpty(id) || _takes.ContainsKey(id))
				return false;

			var destination = string.IsNullOrWhiteSpace(target)
				? CameraOutputSettings.OutputPath(id)
				: target.Trim();

			if (!Supports(destination)) {
				Logger.LogWarning(
					$"Camera '{id}': the destination '{destination}' cannot be opened ({Flux()?.LastError()}).",
					tag: nameof(CameraRecord)
				);

				return false;
			}

			if (Flux() == null) {
				Logger.LogError($"Camera '{id}': recording needs the flux backend.", tag: nameof(CameraRecord));

				return false;
			}

			var take = new Take {
				Camera   = camera,
				Output   = destination.Contains("://", StringComparison.Ordinal)
					? FluxOutput.Network
					: FluxOutput.File,
				Target   = destination,
				Rendered = texture => OnRendered(id, texture),
			};

			_takes[id] = take;
			camera.TextureRendered.AddListener(take.Rendered);
			CameraRecording.Set(id, true);
			return true;
		}

		public static bool Stop(string id) {
			if (string.IsNullOrEmpty(id) || !_takes.TryGetValue(id, out var take))
				return false;

			_takes.Remove(id);
			take.Camera.TextureRendered.RemoveListener(take.Rendered);
			CameraRecording.Set(id, false);
			CloseAsync(take).Forget();

			return true;
		}

		private static async UniTaskVoid CloseAsync(Take take) {
			await UniTask.RunOnThreadPool(() => {
				take.Sink?.Close();
				take.Sink?.Dispose();
			});

			ReleaseShaped(take);
		}

		public static void Release() {
			foreach (var take in _takes.Values) {
				take.Camera.TextureRendered.RemoveListener(take.Rendered);
				take.Sink?.Close();
				take.Sink?.Dispose();
				ReleaseShaped(take);
			}

			_takes.Clear();
			CameraRecording.Clear();
			FluxAudio.Detach();

			_flux?.Dispose();
			_flux = null;
		}

		/// <summary>
		/// Pushes a rendered frame. The first half second only <b>counts</b> frames: the rate of the file is the
		/// rate the camera really delivers, not the one the page asked for, so the video plays at its real speed
		/// whatever the menu and the GPU manage to produce.
		/// </summary>
		private static void OnRendered(string id, RenderTexture texture) {
			if (texture == null || !_takes.TryGetValue(id, out var take))
				return;

			var frame = Frame(take, texture);

			if (take.Sink == null && !Measure(id, take, frame))
				return;

			take.Sink.Push(frame);
		}

		/// <summary>
		/// Frame to push: the camera texture itself when the shape is flat, otherwise the shape drawn for this take
		/// from the camera.
		/// </summary>
		private static RenderTexture Frame(Take take, RenderTexture texture) {
			if (CameraViewSettings.Shape == CameraPhotoShape.Flat)
				return texture;

			var size = CameraPhoto.OutputSize(new Vector2Int(texture.width, texture.height));

			if (take.Shaped == null || take.Shaped.width != size.x || take.Shaped.height != size.y) {
				ReleaseShaped(take);

				take.Shaped = new RenderTexture(
					size.x,
					size.y,
					24,
					RenderTextureFormat.ARGB32,
					RenderTextureReadWrite.sRGB
				) {
					name = "NoxCameraTake"
				};
				take.Shaped.Create();
			}

			return CameraPhoto.Render(take.Camera, take.Shaped)
				? take.Shaped
				: texture;
		}

		private static void ReleaseShaped(Take take) {
			if (take.Shaped == null)
				return;

			take.Shaped.Release();
			take.Shaped.Destroy();
			take.Shaped = null;
		}

		/// <summary>Counts frames until the probe window closes, then opens the sink at the measured rate.</summary>
		private static bool Measure(string id, Take take, RenderTexture texture) {
			if (take.Measured)
				return Open(id, take, texture);

			if (take.Frames == 0)
				take.ProbeStarted = Stopwatch.GetTimestamp();

			take.Frames++;

			var seconds = (Stopwatch.GetTimestamp() - take.ProbeStarted) * TicksToSeconds;

			if (seconds < PROBE_SECONDS)
				return false;

			take.Fps      = Rate(Mathf.RoundToInt(take.Frames / (float)seconds));
			take.Measured = true;

			return Open(id, take, texture);
		}

		private static bool Open(string id, Take take, RenderTexture texture) {
			var fps    = take.Fps;
			var source = new Vector2Int(
				Mathf.Max(1, texture.width),
				Mathf.Max(1, texture.height)
			);
			var size     = OutputSize(source);
			var bitrate  = Bitrate(size, fps);
			var settings = new FluxSettings(
				size.x,
				size.y,
				fps,
				bitrate,
				video: CameraOutputSettings.VideoCodec,
				output: take.Output,
				tags: CameraCaptureMetadata.Tags(
					take.Camera,
					size.x,
					size.y,
					CameraOutputSettings.Video,
					"record",
					new Dictionary<string, object> {
						["fps"]         = fps,
						["bitrate"]     = bitrate,
						["output"]      = take.Output.ToString().ToLowerInvariant(),
						["video_codec"] = CameraOutputSettings.VideoCodec.ToString().ToLowerInvariant(),
						["target"]      = take.Target
					}
				)
			);

			settings = settings.To(take.Output, take.Target);

			var sink = FluxOutputFactory.Open(_flux, settings, source.x, source.y);

			if (sink == null || !sink.IsOpen) {
				sink?.Dispose();

				Logger.LogError(
					$"Camera '{id}': the {take.Output} output could not be opened ({settings.Target}); "
					+ $"{_flux?.Report} capabilities {_flux?.Capabilities}.",
					tag: nameof(CameraRecord)
				);

				Stop(id);

				return false;
			}

			take.Sink = sink;

			return true;
		}

		/// <summary>
		/// Size of the take: the resolution the page asks for, fitted to the aspect of the frames the camera
		/// really renders (a 16:9 camera gives 1920x1080 at the 1080p setting, a panorama or a parallax keeps
		/// its own aspect), rounded to even numbers because H.264 works in 4:2:0.
		/// </summary>
		private static Vector2Int OutputSize(Vector2Int source) {
			var size = CameraViewSettings.Size;

			if (source.x <= 0 || source.y <= 0)
				return size;

			var aspect = (float)source.x / source.y;
			var tile   = (float)size.x / size.y;

			var width  = aspect > tile
				? size.x
				: Mathf.RoundToInt(size.y * aspect);
			var height = aspect > tile
				? Mathf.RoundToInt(size.x / aspect)
				: size.y;

			return new Vector2Int(
				Mathf.Max(2, width) & ~1,
				Mathf.Max(2, height) & ~1
			);
		}

		/// <summary>
		/// Rate written in the file: the measured capture rate, capped by the rate the page asks for when one
		/// is chosen (0 = follow the camera). Never zero, so a stalled camera still yields a valid stream.
		/// </summary>
		private static int Rate(int measured) {
			var wanted = CameraViewSettings.Fps;
			var rate   = wanted > 0
				? Mathf.Min(measured, wanted)
				: measured;

			return Mathf.Clamp(rate, 1, 240);
		}

		private static int Bitrate(Vector2Int size, int fps)
			=> Mathf.Max(1_000_000, Mathf.RoundToInt(size.x * size.y * (float)fps * 0.07f));

		private static FluxNative Flux() {
			if (_flux != null)
				return _flux;

			if (_unavailable)
				return null;

			try {
				_flux = FluxNative.Bind(Client.API?.LibAPI);

				_flux.LogState();
				FluxAudio.Attach(Client.API?.LibAPI);
			} catch (Exception exception) {
				_unavailable = true;

				Logger.LogError($"Recording needs the flux backend: {exception.Message}", tag: nameof(CameraRecord));

				return null;
			}

			return _flux;
		}
	}
}
