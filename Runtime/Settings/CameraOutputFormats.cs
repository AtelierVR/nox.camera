using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using Nox.Flux;
using UnityEngine;

namespace Nox.Camera.Runtime {
	internal static class CameraOutputFormats {
		private sealed class Entry {
			public string Id;

			public string Extension;

			public string Mime;

			public string Icon;

			public bool Photo;

			public bool Video;

			public bool Animated;

			public FluxVideoCodec Codec;
		}

		private static Entry[] _entries;

		public static string[] PhotoIds
			=> Select(photo: true);

		public static string[] VideoIds
			=> Select(photo: false);

		public static string IconOf(string id)
			=> Find(id)?.Icon ?? PhotoIcon;

		public static string MimeOf(string id)
			=> Find(id)?.Mime ?? "image/png";

		public static string ExtensionOf(string id)
			=> Find(id)?.Extension ?? Normalize(id);

		public static bool IsAnimated(string id)
			=> Find(id)?.Animated ?? false;

		public static bool IsPhoto(string id)
			=> Find(id)?.Photo ?? false;

		public static bool IsVideo(string id)
			=> Find(id)?.Video ?? false;

		public static FluxVideoCodec CodecOf(string id)
			=> Find(id)?.Codec ?? FluxVideoCodec.H264;

		public static byte[] Encode(Texture2D texture, string id, int quality = 0, JObject metadata = null) {
			var data = Normalize(id) == "jpg"
				? texture.EncodeToJPG(quality > 0 ? quality : 95)
				: texture.EncodeToPNG();

			return CameraCaptureMetadata.Embed(data, Normalize(id), metadata);
		}

		public static string NormalizePhoto(string format, out string error) {
			error = null;

			var value = Normalize(format);

			if (value.Length == 0)
				value = PhotoIds.Length > 0 ? PhotoIds[0] : "png";

			if (value == "jpeg")
				value = "jpg";

			if (Array.IndexOf(PhotoIds, value) >= 0)
				return value;

			error = $"Unsupported format '{format}'. Use {string.Join(", ", PhotoIds)}.";

			return null;
		}

		private static Entry[] Entries {
			get {
				if (_entries is { Length: > 0 })
					return _entries;

				_entries = Load();

				return _entries;
			}
		}

		private static string PhotoIcon
			=> "ui:icons/action/photo_camera.png";

		private static Entry Find(string id) {
			var value = Normalize(id);

			foreach (var entry in Entries)
				if (entry.Id == value)
					return entry;

			return null;
		}

		private static Entry[] Load() {
			var formats = CameraRecord.Formats;
			var entries = new List<Entry>(formats.Length);

			foreach (var format in formats)
				entries.Add(new Entry {
					Id        = Normalize(format.Id),
					Extension = format.Extension,
					Mime      = format.Mime,
					Icon      = IconPath(format.Icon),
					Photo     = format.Photo,
					Video     = format.Video,
					Animated  = format.Animated,
					Codec     = format.Codec
				});

			return entries.ToArray();
		}

		private static string[] Select(bool photo) {
			var entries = Entries;
			var ids     = new List<string>(entries.Length);

			foreach (var entry in entries)
				if (photo ? entry.Photo : entry.Video)
					ids.Add(entry.Id);

			return ids.ToArray();
		}

		private static string IconPath(string icon)
			=> icon == "photo" ? PhotoIcon : "ui:icons/mode/record.png";

		private static string Normalize(string id)
			=> string.IsNullOrWhiteSpace(id)
				? string.Empty
				: id.Trim().TrimStart('.')
					.ToLowerInvariant();
	}
}
