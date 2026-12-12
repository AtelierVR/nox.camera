using Nox.CCK.Language;

namespace Nox.Camera.Runtime {
	/// <summary>
	/// Texts of the pages, read from the language pack shipped by the mod
	/// (<c>Assets/camera/lang.asset</c>): <c>&lt;key&gt;.label</c> and <c>&lt;key&gt;.description</c>.
	/// </summary>
	internal static class CameraText {
		public static string Label(string key)
			=> LanguageManager.Get(key);

		public static string Label(string key, params object[] arguments)
			=> LanguageManager.Get(key, arguments);

		public static string Description(string key)
			=> LanguageManager.GetInPacks($"{key}.description");

		public static Language Text(string key, params object[] arguments)
			=> new(key, arguments);
	}
}
