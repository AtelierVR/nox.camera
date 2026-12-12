using Cysharp.Threading.Tasks;
using Nox.CCK.Control;
using Nox.Control;

namespace Nox.Camera.Runtime.Handlers {
	public class CameraSpawn : IOperator {
		public string Name
			=> "camera_spawn";

		public string Description
			=> "Spawns a portable camera with the given id (default '0'). The camera is placed in front of the player and can be grabbed. Asking for an already spawned id brings it back in front of the view.";

		public string[] RequiredPermissions
			=> new[] { "camera:write" };

		public ISchema Schema
			=> new InputSchema()
				.Property<string>("id", "Identifier of the camera. Defaults to '0'. Any other value creates a special camera (up to as many as needed).")
				.Property<int>("width", "Output width in pixels. Defaults to 1280.")
				.Property<int>("height", "Output height in pixels. Defaults to 720.")
				.Property<float>("fov", "Field of view in degrees. Defaults to 60.")
				.Property<bool>("renderer", "Whether the camera renderer starts enabled. Defaults to true.")
				.Property<bool>("physical", "Enables Unity physical camera properties. Defaults to false.")
				.Property<float>("focal_length", "Focal length in millimetres (physical camera).")
				.Property<float>("sensor_width", "Sensor width in millimetres (physical camera).")
				.Property<float>("sensor_height", "Sensor height in millimetres (physical camera).");

		public UniTask<IOutput> Execute(IInput args) {
			var settings = new CameraSettings();

			var width        = args.Get<int?>("width");
			var height       = args.Get<int?>("height");
			var fov          = args.Get<float?>("fov");
			var renderer     = args.Get<bool?>("renderer");
			var physical     = args.Get<bool?>("physical");
			var focalLength  = args.Get<float?>("focal_length");
			var sensorWidth  = args.Get<float?>("sensor_width");
			var sensorHeight = args.Get<float?>("sensor_height");

			if (width is > 0)
				settings.width = width.Value;

			if (height is > 0)
				settings.height = height.Value;

			if (fov is > 0)
				settings.fieldOfView = fov.Value;

			if (renderer.HasValue)
				settings.rendererEnabled = renderer.Value;

			if (physical.HasValue)
				settings.usePhysicalProperties = physical.Value;

			if (focalLength is > 0)
				settings.focalLength = focalLength.Value;

			if (sensorWidth is > 0)
				settings.sensorSize.x = sensorWidth.Value;

			if (sensorHeight is > 0)
				settings.sensorSize.y = sensorHeight.Value;

			var camera = PortableCameraSpawner.Spawn(args.Get<string>("id"), settings);
			if (camera == null)
				return UniTask.FromResult<IOutput>(OperatorOutput.Error("Could not spawn the camera (not playing?)."));

			return UniTask.FromResult<IOutput>(OperatorOutput.Ok(CameraResolver.Describe(camera)));
		}
	}
}
