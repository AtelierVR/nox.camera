using Cysharp.Threading.Tasks;
using Nox.CCK.Control;
using Nox.Control;

namespace Nox.Camera.Runtime.Handlers {
	public class CameraPhysical : IOperator {
		public string Name
			=> "camera_physical";

		public string Description
			=> "Updates the Unity physical camera properties of a portable camera by its id (default '0'): sensor, focal length, lens shift, aperture, shutter speed, ISO, gate fit, focus distance, barrel clipping and anamorphism. Mirrors the Physical Camera section of the Camera component.";

		public string[] RequiredPermissions
			=> new[] { "camera:write" };

		public ISchema Schema
			=> new InputSchema()
				.Property<string>("id", "Identifier of the camera. Defaults to '0'.")
				.Property<bool>("enabled", "Turns Unity physical camera properties on or off (Use Physical Properties).")
				.Property<float>("focal_length", "Focal length in millimetres.")
				.Property<float>("sensor_width", "Sensor width in millimetres.")
				.Property<float>("sensor_height", "Sensor height in millimetres.")
				.Property<float>("lens_shift_x", "Horizontal lens shift.")
				.Property<float>("lens_shift_y", "Vertical lens shift.")
				.Property<float>("aperture", "Aperture f-number.")
				.Property<float>("shutter_speed", "Shutter speed in seconds (0.005 is 1/200).")
				.Property<int>("iso", "Sensor sensitivity (ISO).")
				.Property<string>("gate_fit", "Gate fit: 'vertical' (default), 'horizontal', 'fill', 'overscan' or 'none'.")
				.Property<float>("focus_distance", "Focus distance in metres.")
				.Property<float>("barrel_clipping", "Barrel clipping, 0 to 1.")
				.Property<float>("anamorphism", "Anamorphism factor (1 is off).");

		public UniTask<IOutput> Execute(IInput args) {
			if (!CameraResolver.TryResolve(args.Get<string>("id"), out var camera, out var error))
				return UniTask.FromResult<IOutput>(OperatorOutput.Error(error));

			int? gateFit = null;
			var gateFitName = args.Get<string>("gate_fit");
			if (!string.IsNullOrWhiteSpace(gateFitName)) {
				gateFit = ParseGateFit(gateFitName);
				if (gateFit < 0)
					return UniTask.FromResult<IOutput>(OperatorOutput.Error(
						$"Unknown gate_fit '{gateFitName}'. Use 'vertical', 'horizontal', 'fill', 'overscan' or 'none'."
					));
			}

			camera.ApplyPhysical(
				args.Get<bool?>("enabled"),
				args.Get<float?>("focal_length"),
				args.Get<float?>("sensor_width"),
				args.Get<float?>("sensor_height"),
				args.Get<float?>("lens_shift_x"),
				args.Get<float?>("lens_shift_y"),
				args.Get<float?>("aperture"),
				args.Get<float?>("shutter_speed"),
				args.Get<int?>("iso"),
				gateFit,
				args.Get<float?>("focus_distance"),
				args.Get<float?>("barrel_clipping"),
				args.Get<float?>("anamorphism")
			);

			return UniTask.FromResult<IOutput>(OperatorOutput.Ok(CameraResolver.Describe(camera)));
		}

		private static int ParseGateFit(string value) {
			switch (value.Trim().ToLowerInvariant()) {
				case "vertical":
					return 0;
				case "horizontal":
					return 1;
				case "fill":
					return 2;
				case "overscan":
					return 3;
				case "none":
					return 4;
				default:
					return -1;
			}
		}
	}
}
