using Cysharp.Threading.Tasks;
using Nox.CCK.Control;
using Nox.Control;

namespace Nox.Camera.Runtime.Handlers {
	public class CameraGet : IOperator {
		public string Name
			=> "camera_get";

		public string Description
			=> "Returns the options of a portable camera by its id (default '0').";

		public string[] RequiredPermissions
			=> new[] { "camera:read" };

		public ISchema Schema
			=> new InputSchema()
				.Property<string>("id", "Identifier of the camera. Defaults to '0'.");

		public UniTask<IOutput> Execute(IInput args) {
			if (!CameraResolver.TryResolve(args.Get<string>("id"), out var camera, out var error))
				return UniTask.FromResult<IOutput>(OperatorOutput.Error(error));

			return UniTask.FromResult<IOutput>(OperatorOutput.Ok(CameraResolver.Describe(camera)));
		}
	}
}
