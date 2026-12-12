using Cysharp.Threading.Tasks;
using Nox.CCK.Control;
using Nox.Control;

namespace Nox.Camera.Runtime.Handlers {
	public class CameraRenderer : IOperator {
		public string Name
			=> "camera_renderer";

		public string Description
			=> "Enables or disables the renderer of a portable camera by its id (default '0'), to save GPU time when the camera is only needed for screenshots or a stream.";

		public string[] RequiredPermissions
			=> new[] { "camera:write" };

		public ISchema Schema
			=> new InputSchema()
				.Property<string>("id", "Identifier of the camera. Defaults to '0'.")
				.Property<bool>("enabled", "Whether the camera renderer must be enabled.", required: true);

		public UniTask<IOutput> Execute(IInput args) {
			var enabled = args.Get<bool?>("enabled");
			if (!enabled.HasValue)
				return UniTask.FromResult<IOutput>(OperatorOutput.Error("The 'enabled' argument is required."));

			if (!CameraResolver.TryResolve(args.Get<string>("id"), out var camera, out var error))
				return UniTask.FromResult<IOutput>(OperatorOutput.Error(error));

			camera.SetRendererEnabled(enabled.Value);

			return UniTask.FromResult<IOutput>(OperatorOutput.Ok(CameraResolver.Describe(camera)));
		}
	}
}
