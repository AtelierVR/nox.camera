namespace Nox.Camera {
	public interface ICameraProfile {
		string[] Profiles { get; }

		string CurrentProfile { get; set; }
	}
}
