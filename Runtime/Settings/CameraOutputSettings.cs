using System;
using System.IO;
using Nox.CCK.Utils;
using Nox.Flux;

namespace Nox.Camera.Runtime {
	/// <summary>
	/// Where a capture is written and how it is named, read from the <c>output</c> section of <c>cameras.json</c>:
	/// <c>folder</c> (relative paths land in the application folder, the screenshots one by default) and
	/// <c>pattern</c> (<c>{id}_{date}.{ext}</c> by default; tokens <c>{id}</c>, <c>{date}</c>, <c>{time}</c>,
	/// <c>{ext}</c>).
	/// </summary>
	internal static class CameraOutputSettings {
		public const string DEFAULT_FOLDER = "screenshots";

		public const string DEFAULT_PATTERN = "{id}_{date}.{ext}";

		public static string Folder { get; private set; } = DEFAULT_FOLDER;

		public static string Pattern { get; private set; } = DEFAULT_PATTERN;

		public static void Apply(CameraOutputConfig config) {
			Folder = string.IsNullOrWhiteSpace(config?.Folder)
				? DEFAULT_FOLDER
				: config.Folder.Trim();
			Pattern = string.IsNullOrWhiteSpace(config?.Pattern) ? DEFAULT_PATTERN : config.Pattern.Trim();
		}

		public static CameraOutputConfig Config
			=> new() { Folder = Folder, Pattern = Pattern };

		/// <summary>Folder captures go to: an absolute path as it is, a relative one under the application folder.</summary>
		public static string FolderPath
			=> Path.IsPathRooted(Folder)
				? Folder
				: Path.Combine(Constants.AppPath, Folder);

		/// <summary>Destination of a capture for that camera, as a <c>file://</c> URL the backend opens.</summary>
		public static string OutputPath(string id) {
			var folder = FolderPath;

			Directory.CreateDirectory(folder);

			var extension = FluxCodecs.VideoOf(FluxVideoCodec.H264).Extension;
			var name      = Name(DateTime.Now, id, extension);

			if (!Path.HasExtension(name))
				name += "." + extension;

			return "file://" + Path.Combine(folder, name).Replace('\\', '/');
		}

		private static string Name(DateTime moment, string id, string extension) {
			var pattern = string.IsNullOrWhiteSpace(Pattern) ? DEFAULT_PATTERN : Pattern;
			var name    = pattern
				.Replace("{id}", id ?? string.Empty)
				.Replace("{date}", moment.ToString("yyyy-MM-dd_HH-mm-ss"))
				.Replace("{time}", moment.ToString("HH-mm-ss"))
				.Replace("{ext}", extension ?? string.Empty);

			foreach (var invalid in Path.GetInvalidFileNameChars())
				name = name.Replace(invalid, '_');

			return name.Trim();
		}
	}
}
