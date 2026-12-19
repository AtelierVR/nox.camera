using Cysharp.Threading.Tasks;
using Nox.CCK.Control;
using Nox.Control;

namespace Nox.Camera.Runtime.Handlers {
	public class CameraStream : IOperator {
		public string Name
			=> "camera_stream";

		public string Description
			=> "Enables or disables the stream of a portable camera by its id (default '0'): the camera frames are sent to the URL given, or published under the camera name when none is.";

		public string[] RequiredPermissions
			=> new[] { "camera:write" };

		public ISchema Schema
			=> new InputSchema()
				.Property<string>("id", "Identifier of the camera. Defaults to '0'.")
				.Property<bool>("enabled", "Whether the stream must be enabled.", required: true)
				.Property<string>("url", "Destination of the stream: 'spout://0' (Windows), 'syphon://0' (macOS), 'pipewire://0' (Linux), 'udp://host:port', 'rtmp://host/app/key', 'srt://host:port'. Defaults to the camera id.")
				.Property<int>("width", "Capture width in pixels. Defaults to the current camera width.")
				.Property<int>("height", "Capture height in pixels. Defaults to the current camera height.");

		public UniTask<IOutput> Execute(IInput args) {
			var enabled = args.Get<bool?>("enabled");
			if (!enabled.HasValue)
				return UniTask.FromResult<IOutput>(OperatorOutput.Error("The 'enabled' argument is required."));

			if (!CameraResolver.TryResolve(args.Get<string>("id"), out var camera, out var error))
				return UniTask.FromResult<IOutput>(OperatorOutput.Error(error));

			var width  = args.Get<int?>("width");
			var height = args.Get<int?>("height");

			if (width is > 0 || height is > 0)
				camera.SetResolution(width ?? camera.Settings.width, height ?? camera.Settings.height);

			camera.SetStream(enabled.Value, args.Get<string>("url"));

			return UniTask.FromResult<IOutput>(OperatorOutput.Ok(CameraResolver.Describe(camera)));
		}
	}
}
