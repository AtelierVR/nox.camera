namespace Nox.Camera {
	/// <summary>
	/// A camera that owns the settings its view is built from, instead of only exposing the
	/// <see cref="UnityEngine.Camera"/> it renders through. The advanced settings of the page are written here
	/// when the camera implements it, on the view itself otherwise.
	/// </summary>
	public interface ICameraLens {
		float FieldOfView { get; set; }

		/// <summary>Whether the lens is driven by its ISO, aperture, shutter and focal length.</summary>
		bool Physical { get; set; }

		float Iso { get; set; }

		float Aperture { get; set; }

		float Shutter { get; set; }

		float Focus { get; set; }

		float Focal { get; set; }

		float Near { get; set; }

		float Far { get; set; }

		float SensorWidth { get; set; }

		float SensorHeight { get; set; }
	}
}
