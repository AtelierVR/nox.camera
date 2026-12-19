using System;
using System.IO;
using Newtonsoft.Json.Linq;
using Nox.CCK.Utils;
using Nox.Flux;
using UnityEngine;

namespace Nox.Camera.Runtime {
	/// <summary>
	/// Where a capture is written and how it is named, read from the <c>output</c> section of <c>cameras.json</c>:
	/// <c>folder</c> (relative paths land in the application folder, the screenshots one by default), <c>pattern</c>
	/// (<c>{id}_{date}.{ext}</c> by default; tokens <c>{id}</c>, <c>{date}</c>, <c>{time}</c>, <c>{ext}</c>), and the
	/// <c>photo</c> and <c>video</c> formats.
	/// </summary>
	internal static class CameraOutputSettings {
		public const string DEFAULT_FOLDER = "screenshots";

		public const string DEFAULT_PATTERN = "{id}_{date}.{ext}";

		public const string DEFAULT_PHOTO = "png";

		public const string DEFAULT_VIDEO = "mp4";

		public const int JPEG_QUALITY = 95;

		public static string Folder { get; private set; } = DEFAULT_FOLDER;

		public static string Pattern { get; private set; } = DEFAULT_PATTERN;

		public static string Photo { get; private set; } = DEFAULT_PHOTO;

		public static string Video { get; private set; } = DEFAULT_VIDEO;

		public static bool IsSupportedPhoto(string format)
			=> Array.IndexOf(CameraOutputFormats.PhotoIds, Normalize(format)) >= 0;

		public static bool IsSupportedVideo(string format)
			=> Array.IndexOf(CameraOutputFormats.VideoIds, Normalize(format)) >= 0;

		public static FluxVideoCodec VideoCodec
			=> CameraOutputFormats.CodecOf(Video);

		public static void Apply(CameraOutputConfig config) {
			Folder  = string.IsNullOrWhiteSpace(config?.Folder) ? DEFAULT_FOLDER : config.Folder.Trim();
			Pattern = string.IsNullOrWhiteSpace(config?.Pattern) ? DEFAULT_PATTERN : config.Pattern.Trim();
			Photo   = Supported(config?.Photo, CameraOutputFormats.PhotoIds, DEFAULT_PHOTO);
			Video   = Supported(config?.Video, CameraOutputFormats.VideoIds, DEFAULT_VIDEO);
		}

		public static CameraOutputConfig Config
			=> new() {
				Folder  = Folder,
				Pattern = Pattern,
				Photo   = Photo,
				Video   = Video
			};

		public static void SetPhoto(string format) {
			var value = Normalize(format);

			if (!IsSupportedPhoto(value) || Photo == value)
				return;

			Photo = value;
			CameraConfigStore.RequestSave();
		}

		public static void SetVideo(string format) {
			var value = Normalize(format);

			if (!IsSupportedVideo(value) || Video == value)
				return;

			Video = value;
			CameraConfigStore.RequestSave();
		}

		/// <summary>Folder captures go to: an absolute path as it is, a relative one under the application folder.</summary>
		public static string FolderPath
			=> Path.IsPathRooted(Folder)
				? Folder
				: Path.Combine(Constants.AppPath, Folder);

		/// <summary>Path of a photo for that camera, named by the pattern and the image format.</summary>
		public static string PhotoPath(string id)
			=> PathFor(id, CameraOutputFormats.ExtensionOf(Photo));

		/// <summary>Destination of a video for that camera, as a <c>file://</c> URL the backend opens.</summary>
		public static string OutputPath(string id)
			=> "file://" + PathFor(id, CameraOutputFormats.ExtensionOf(Video)).Replace('\\', '/');

		public static string MimeOf(string format)
			=> CameraOutputFormats.MimeOf(format);

		public static byte[] Encode(Texture2D texture, string format, JObject metadata = null)
			=> CameraOutputFormats.Encode(texture, format, JPEG_QUALITY, metadata);

		/// <summary>Extension of a destination URL or path, without its dot and in lower case.</summary>
		public static string ExtensionOf(string target) {
			if (string.IsNullOrWhiteSpace(target))
				return string.Empty;

			var path  = target.Trim();
			var colon = path.IndexOf("://", StringComparison.Ordinal);

			if (colon >= 0) {
				path = path.Substring(colon + 3);

				var slash = path.IndexOf('/');

				if (slash >= 0)
					path = path.Substring(slash);
			}

			var query = path.IndexOf('?');

			if (query >= 0)
				path = path.Substring(0, query);

			return Path.GetExtension(path)
				.TrimStart('.')
				.ToLowerInvariant();
		}

		public static string LocalPath(string target) {
			var value = target?.Trim() ?? string.Empty;

			if (value.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
				value = value.Substring("file://".Length);

			if (value.Length >= 3 && value[0] == '/' && char.IsLetter(value[1]) && value[2] == ':')
				value = value.Substring(1);

			return value;
		}

		private static string PathFor(string id, string extension) {
			var folder = FolderPath;

			Directory.CreateDirectory(folder);

			var name = Name(DateTime.Now, id, extension);

			if (!Path.HasExtension(name))
				name += "." + extension;

			return Path.Combine(folder, name);
		}

		private static string Normalize(string format)
			=> string.IsNullOrWhiteSpace(format)
				? string.Empty
				: format.Trim().TrimStart('.')
					.ToLowerInvariant();

		private static string Supported(string format, string[] formats, string fallback) {
			var value = Normalize(format);

			if (value.Length == 0)
				return fallback;

			if (formats.Length == 0)
				return value;

			return Array.IndexOf(formats, value) >= 0
				? value
				: fallback;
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
