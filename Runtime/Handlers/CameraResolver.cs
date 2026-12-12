using Nox.CCK.Utils;

namespace Nox.Camera.Runtime.Handlers {
	internal static class CameraResolver {
		internal static bool TryResolve(string id, out PortableCamera camera, out string error) {
			var wanted = string.IsNullOrWhiteSpace(id) ? PortableCameraSpawner.DefaultId : id.Trim();

			if (PortableCameraSpawner.TryGet(wanted, out camera) && camera != null) {
				error = null;
				return true;
			}

			camera  = null;
			error   = $"No camera '{wanted}' spawned. Spawn it first with camera_spawn.";

			return false;
		}

		internal static object Describe(PortableCamera camera)
			=> new {
				id          = camera.Id,
				name        = camera.name,
				renderer    = camera.Settings.rendererEnabled,
				width       = camera.Settings.width,
				height      = camera.Settings.height,
				fov         = camera.Settings.fieldOfView,
				stream      = camera.Settings.streamEnabled,
				stream_url  = camera.Settings.streamUrl,
				stream_ready = CameraRecord.Supports(CameraRecord.Stream),
				entity      = camera.GetId(),
				physical    = new {
					enabled         = camera.Settings.usePhysicalProperties,
					focal_length    = camera.Settings.focalLength,
					sensor_width    = camera.Settings.sensorSize.x,
					sensor_height   = camera.Settings.sensorSize.y,
					lens_shift_x    = camera.Settings.lensShift.x,
					lens_shift_y    = camera.Settings.lensShift.y,
					aperture        = camera.Settings.aperture,
					shutter_speed   = camera.Settings.shutterSpeed,
					iso             = camera.Settings.iso,
					gate_fit        = camera.Settings.gateFit,
					focus_distance  = camera.Settings.focusDistance,
					barrel_clipping = camera.Settings.barrelClipping,
					anamorphism     = camera.Settings.anamorphism
				}
			};
	}
}
