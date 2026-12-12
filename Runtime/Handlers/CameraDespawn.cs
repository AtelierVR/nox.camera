using Cysharp.Threading.Tasks;
using Nox.CCK.Control;
using Nox.Control;

namespace Nox.Camera.Runtime.Handlers {
	public class CameraDespawn : IOperator {
		public string Name
			=> "camera_despawn";

		public string Description
			=> "Removes a portable camera by its id (default '0').";

		public string[] RequiredPermissions
			=> new[] { "camera:write" };

		public ISchema Schema
			=> new InputSchema()
				.Property<string>("id", "Identifier of the camera. Defaults to '0'.");

		public UniTask<IOutput> Execute(IInput args) {
			var removed = PortableCameraSpawner.Despawn(args.Get<string>("id"));

			return UniTask.FromResult<IOutput>(OperatorOutput.Ok(new { removed }));
		}
	}
}
