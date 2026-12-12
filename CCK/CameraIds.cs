namespace Nox.CCK.Camera {
	/// <summary>
	/// Ids of the cameras no spawner creates: a camera that renders a menu is identified by what it is, never by
	/// the profile or the anchor it currently shows (that is its view, not its identity).
	/// </summary>
	public static class CameraIds {
		/// <summary>The camera of the player menu (<see cref="ICameraMenu"/>).</summary>
		public const string Menu = "menu";
	}
}
