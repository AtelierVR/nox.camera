using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Newtonsoft.Json.Linq;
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
				.Property<int>("quality", "JPEG quality (1-100). Defaults to 75. Ignored for the other formats.");

		public async UniTask<IOutput> Execute(IInput args) {
			await UniTask.SwitchToMainThread();

			if (!CameraResolver.TryResolve(args.Get<string>("id"), out var camera, out var error))
				return OperatorOutput.Error(error);

			var format = CameraOutputFormats.NormalizePhoto(args.Get<string>("format"), out var formatError);
			if (formatError != null)
				return OperatorOutput.Error(formatError);

			var quality = Mathf.Clamp(args.Get<int?>("quality") ?? 75, 1, 100);
			var width   = args.Get<int?>("width");
			var height  = args.Get<int?>("height");

			byte[] data;
			JObject metadata;
			try {
				var texture = camera.Capture(width, height);
				if (texture == null)
					return OperatorOutput.Error($"The camera '{camera.Id}' has no view to capture.");

				metadata = CameraCaptureMetadata.Build(
					camera,
					texture,
					format,
					"screenshot",
					new Dictionary<string, object> {
						["requested_width"]  = width,
						["requested_height"] = height,
						["quality"]          = format == "jpg" ? quality : null,
						["operator"]         = Name
					}
				);
				data = CameraOutputFormats.Encode(texture, format, quality, metadata);

				texture.Destroy();
			} catch (Exception ex) {
				return OperatorOutput.Error($"Failed to render camera '{camera.Id}': {ex.Message}");
			}

			var mimeType = CameraOutputFormats.MimeOf(format);

			return OperatorOutput.Image(data, mimeType, metadata);
		}
	}
}
