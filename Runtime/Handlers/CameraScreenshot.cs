using System;
using Cysharp.Threading.Tasks;
using Nox.CCK.Control;
using Nox.CCK.Utils;
using Nox.Control;
using UnityEngine;

namespace Nox.Camera.Runtime.Handlers {
	public class CameraScreenshot : IOperator {
		public string Name
			=> "camera_screenshot";

		public string Description
			=> "Captures an image from a portable camera by its id (default '0'). Returns the image as a viewable content block.";

		public string[] RequiredPermissions
			=> new[] { "screenshot:read" };

		public ISchema Schema
			=> new InputSchema()
				.Property<string>("id", "Identifier of the camera. Defaults to '0'.")
				.Property<int>("width", "Output width in pixels. Defaults to the camera width.")
				.Property<int>("height", "Output height in pixels. Defaults to the camera height.")
				.Property<string>("format", "Image format: 'png' (default) or 'jpg'/'jpeg'.")
				.Property<int>("quality", "JPEG quality (1-100). Defaults to 75. Ignored for PNG.");

		public async UniTask<IOutput> Execute(IInput args) {
			await UniTask.SwitchToMainThread();

			if (!CameraResolver.TryResolve(args.Get<string>("id"), out var camera, out var error))
				return OperatorOutput.Error(error);

			var format = NormalizeFormat(args.Get<string>("format"), out var formatError);
			if (formatError != null)
				return OperatorOutput.Error(formatError);

			var quality = Mathf.Clamp(args.Get<int?>("quality") ?? 75, 1, 100);
			var width   = args.Get<int?>("width");
			var height  = args.Get<int?>("height");

			byte[] data;
			try {
				var texture = camera.Capture(width, height);
				if (texture == null)
					return OperatorOutput.Error($"The camera '{camera.Id}' has no view to capture.");

				data = format == "jpg"
					? texture.EncodeToJPG(quality)
					: texture.EncodeToPNG();

				texture.Destroy();
			} catch (Exception ex) {
				return OperatorOutput.Error($"Failed to render camera '{camera.Id}': {ex.Message}");
			}

			var mimeType = format == "jpg" ? "image/jpeg" : "image/png";

			var metadata = new {
				id     = camera.Id,
				name   = camera.name,
				width  = width ?? camera.Settings.width,
				height = height ?? camera.Settings.height,
				format,
				bytes  = data.Length
			};

			return OperatorOutput.Image(data, mimeType, metadata);
		}

		private static string NormalizeFormat(string format, out string error) {
			error = null;

			var wanted = string.IsNullOrWhiteSpace(format) ? "png" : format.Trim().ToLowerInvariant();
			switch (wanted) {
				case "png":
					return "png";
				case "jpg":
				case "jpeg":
					return "jpg";
				default:
					error = $"Unsupported format '{format}'. Use 'png' or 'jpg'.";
					return null;
			}
		}
	}
}
