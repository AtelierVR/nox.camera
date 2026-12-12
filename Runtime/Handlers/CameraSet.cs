using Cysharp.Threading.Tasks;
using Nox.CCK.Control;
using Nox.Control;

namespace Nox.Camera.Runtime.Handlers {
	public class CameraSet : IOperator {
		public string Name
			=> "camera_set";

		public string Description
			=> "Updates the options of a portable camera by its id (default '0'): resolution, field of view and renderer switch.";

		public string[] RequiredPermissions
			=> new[] { "camera:write" };

		public ISchema Schema
			=> new InputSchema()
				.Property<string>("id", "Identifier of the camera. Defaults to '0'.")
				.Property<int>("width", "Output width in pixels.")
				.Property<int>("height", "Output height in pixels.")
				.Property<float>("fov", "Field of view in degrees.")
				.Property<bool>("renderer", "Whether the camera renderer is enabled.");

		public UniTask<IOutput> Execute(IInput args) {
			if (!CameraResolver.TryResolve(args.Get<string>("id"), out var camera, out var error))
				return UniTask.FromResult<IOutput>(OperatorOutput.Error(error));

			var width    = args.Get<int?>("width");
			var height   = args.Get<int?>("height");
			var fov      = args.Get<float?>("fov");
			var renderer = args.Get<bool?>("renderer");

			if (width is > 0 || height is > 0)
				camera.SetResolution(width ?? camera.Settings.width, height ?? camera.Settings.height);

			if (fov is > 0)
				camera.SetFieldOfView(fov.Value);

			if (renderer.HasValue)
				camera.SetRendererEnabled(renderer.Value);

			return UniTask.FromResult<IOutput>(OperatorOutput.Ok(CameraResolver.Describe(camera)));
		}
	}
}
