namespace Nox.Camera {
	public interface ICameraFilter {
		string Id { get; }

		int Compare(ICameraFilter other);

		bool Compatible(ICameraFilter other);

		void Apply(ICamera camera, bool enabled);
	}
}
