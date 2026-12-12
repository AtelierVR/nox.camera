using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Nox.CCK.Control;
using Nox.Control;

namespace Nox.Camera.Runtime.Handlers {
	public class CameraList : IOperator {
		public string Name
			=> "camera_list";

		public string Description
			=> "Lists the portable cameras currently spawned, with their id, resolution, renderer and stream state.";

		public string[] RequiredPermissions
			=> new[] { "camera:read" };

		public ISchema Schema
			=> new InputSchema();

		public UniTask<IOutput> Execute(IInput args) {
			var cameras = new List<object>();

			foreach (var camera in PortableCameraSpawner.All)
				if (camera != null)
					cameras.Add(CameraResolver.Describe(camera));

			return UniTask.FromResult<IOutput>(OperatorOutput.Ok(new {
				count   = cameras.Count,
				cameras
			}));
		}
	}
}
