using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Nox.Camera.Runtime {
	internal static class CameraCaptureMetadata {
		private const string PNG_KEYWORD = "nox_capture";

		private const string SOFTWARE = "Nox Camera";

		private static readonly byte[] PNG_SIGNATURE = { 137, 80, 78, 71, 13, 10, 26, 10 };

		public static JObject Build(
			ICamera camera,
			Texture2D texture,
			string format,
			string captureType,
			IDictionary<string, object> extra = null
		) => Build(
				camera,
				texture != null ? texture.width : 0,
				texture != null ? texture.height : 0,
				format,
				captureType,
				extra
			);

		public static JObject Build(
			ICamera camera,
			int width,
			int height,
			string format,
			string captureType,
			IDictionary<string, object> extra = null
		) {
			var now    = DateTime.UtcNow;
			var fields = new JObject {
				["capture_type"]     = captureType,
				["captured_at"]      = now.ToString("o", CultureInfo.InvariantCulture),
				["captured_at_unix"] = new DateTimeOffset(now).ToUnixTimeSeconds(),
				["camera_id"]        = camera?.Id,
				["camera_name"]      = camera?.Camera != null ? camera.Camera.name : null,
				["format"]           = format,
				["mime_type"]        = CameraOutputFormats.MimeOf(format),
				["width"]            = width,
				["height"]           = height
			};

			AppendView(fields, camera?.Camera, CameraViewSettings.Mode);
			AppendSettings(fields);
			AppendExtra(fields, extra);

			return fields;
		}

		/// <summary>Same fields as <see cref="Build"/>, flattened for a video container.</summary>
		public static IReadOnlyDictionary<string, string> Tags(
			ICamera camera,
			int width,
			int height,
			string format,
			string captureType,
			IDictionary<string, object> extra = null
		) {
			var tags   = new Dictionary<string, string>();
			var fields = Build(camera, width, height, format, captureType, extra);

			foreach (var pair in fields) {
				var token = pair.Value;

				tags[pair.Key] = token == null || token.Type == JTokenType.Null
					? string.Empty
					: token.Type is JTokenType.Object or JTokenType.Array
						? token.ToString(Newtonsoft.Json.Formatting.None)
						: Convert.ToString(((JValue) token).Value, CultureInfo.InvariantCulture);
			}

			return tags;
		}

		public static byte[] Embed(byte[] image, string format, JObject fields) {
			if (image == null || fields == null)
				return image;

			var json = fields.ToString(Newtonsoft.Json.Formatting.None);
			var kind = format?.Trim().TrimStart('.').ToLowerInvariant();

			return kind switch {
				"png"                              => EmbedPng(image, json),
				"jpg" or "jpeg"                    => EmbedJpeg(image, json),
				_                                  => image
			};
		}

		private static void AppendView(JObject fields, UnityEngine.Camera view, CameraCaptureMode mode) {
			fields["capture_mode"] = mode.ToString().ToLowerInvariant();

			if (view == null)
				return;

			var rotation = view.transform.eulerAngles;
			var position = view.transform.position;

			fields["scene"]        = view.gameObject.scene.name;
			fields["field_of_view"] = Math.Round(view.fieldOfView, 3);
			fields["near_clip"]    = Math.Round(view.nearClipPlane, 4);
			fields["far_clip"]     = Math.Round(view.farClipPlane, 4);
			fields["culling_mask"] = view.cullingMask;
			fields["clear_flags"]  = view.clearFlags.ToString().ToLowerInvariant();
			fields["position_x"]   = Math.Round(position.x, 4);
			fields["position_y"]   = Math.Round(position.y, 4);
			fields["position_z"]   = Math.Round(position.z, 4);
			fields["rotation_x"]   = Math.Round(rotation.x, 3);
			fields["rotation_y"]   = Math.Round(rotation.y, 3);
			fields["rotation_z"]   = Math.Round(rotation.z, 3);
		}

		private static void AppendSettings(JObject fields) {
			var size = CameraViewSettings.Size;

			fields["photo_shape"] = CameraViewSettings.Shape.ToString().ToLowerInvariant();
			fields["photo_ratio"] = CameraViewSettings.PhotoRatio.Id;
			fields["mask"]        = CameraViewSettings.Mask;
			fields["grid"]        = CameraViewSettings.Grid;
			fields["transparent"] = CameraViewSettings.Transparent;
			fields["fps"]         = CameraViewSettings.Fps;
			fields["preview_width"]  = size.x;
			fields["preview_height"] = size.y;

			if (CameraViewSettings.Shape != CameraPhotoShape.Parallax)
				return;

			fields["parallax"]       = Math.Round(CameraViewSettings.Parallax, 4);
			fields["eye_separation"] = Math.Round(CameraViewSettings.EyeSeparation, 4);
		}

		private static void AppendExtra(JObject fields, IDictionary<string, object> extra) {
			if (extra == null)
				return;

			foreach (var pair in extra)
				fields[pair.Key] = pair.Value == null
					? JValue.CreateNull()
					: JToken.FromObject(pair.Value);
		}

		private static byte[] EmbedPng(byte[] image, string json) {
			if (image.Length < PNG_SIGNATURE.Length + 8)
				return image;

			for (var index = 0; index < PNG_SIGNATURE.Length; index++)
				if (image[index] != PNG_SIGNATURE[index])
					return image;

			var text  = Encoding.UTF8.GetBytes(json);
			var data  = new byte[PNG_KEYWORD.Length + 5 + text.Length];
			var write = 0;

			foreach (var value in Encoding.ASCII.GetBytes(PNG_KEYWORD))
				data[write++] = value;

			data[write++] = 0;
			data[write++] = 0;
			data[write++] = 0;
			data[write++] = 0;
			data[write++] = 0;

			Buffer.BlockCopy(text, 0, data, write, text.Length);

			var insert = 8 + 8 + ReadBigEndian(image, 8) + 4;

			using var stream = new MemoryStream(image.Length + data.Length + 12);

			stream.Write(image, 0, insert);
			WritePngChunk(stream, "iTXt", data);
			stream.Write(image, insert, image.Length - insert);

			return stream.ToArray();
		}

		private static void WritePngChunk(Stream stream, string type, byte[] data) {
			var header = new byte[4];

			WriteBigEndian(header, data.Length);
			stream.Write(header, 0, 4);

			var typeBytes = Encoding.ASCII.GetBytes(type);
			stream.Write(typeBytes, 0, 4);
			stream.Write(data, 0, data.Length);

			var crc = Crc32(typeBytes, 0, 4, Crc32(data, 0, data.Length, 0xFFFFFFFFu));
			WriteBigEndian(header, (int) (crc ^ 0xFFFFFFFFu));
			stream.Write(header, 0, 4);
		}

		private static byte[] EmbedJpeg(byte[] image, string json) {
			if (image.Length < 4 || image[0] != 0xFF || image[1] != 0xD8)
				return image;

			var offset = 2;

			while (offset + 4 <= image.Length && image[offset] == 0xFF && image[offset + 1] == 0xE0) {
				var length = (image[offset + 2] << 8) | image[offset + 3];
				offset += 2 + length;
			}

			var payload = BuildExif(json);

			if (payload.Length + 2 > 0xFFFF)
				return image;

			using var stream = new MemoryStream(image.Length + payload.Length + 4);

			stream.Write(image, 0, offset);
			stream.WriteByte(0xFF);
			stream.WriteByte(0xE1);

			var size = new byte[2];

			size[0] = (byte) ((payload.Length + 2) >> 8);
			size[1] = (byte) (payload.Length + 2);
			stream.Write(size, 0, 2);
			stream.Write(payload, 0, payload.Length);
			stream.Write(image, offset, image.Length - offset);

			return stream.ToArray();
		}

		private static byte[] BuildExif(string json) {
			var description = Encoding.UTF8.GetBytes(json + "\0");
			var software    = Encoding.ASCII.GetBytes(SOFTWARE + "\0");
			var ifdOffset   = 8;
			var entries     = 2;
			var dataOffset  = ifdOffset + 2 + entries * 12 + 4;
			var total       = dataOffset + description.Length + software.Length;

			var tiff = new byte[total];
			var write = 0;

			tiff[write++] = (byte) 'I';
			tiff[write++] = (byte) 'I';
			tiff[write++] = 0x2A;
			tiff[write++] = 0x00;
			WriteLittleEndian(tiff, write, ifdOffset);
			write += 4;

			tiff[write++] = (byte) entries;
			tiff[write++] = 0x00;

			write = WriteExifEntry(tiff, write, 0x010E, 2, description.Length, dataOffset);
			write = WriteExifEntry(tiff, write, 0x0131, 2, software.Length, dataOffset + description.Length);

			WriteLittleEndian(tiff, write, 0);
			write += 4;

			Buffer.BlockCopy(description, 0, tiff, dataOffset, description.Length);
			Buffer.BlockCopy(software, 0, tiff, dataOffset + description.Length, software.Length);

			var header = new byte[] { (byte) 'E', (byte) 'x', (byte) 'i', (byte) 'f', 0, 0 };
			var result = new byte[header.Length + tiff.Length];

			Buffer.BlockCopy(header, 0, result, 0, header.Length);
			Buffer.BlockCopy(tiff, 0, result, header.Length, tiff.Length);

			return result;
		}

		private static int WriteExifEntry(byte[] buffer, int offset, int tag, int type, int count, int value) {
			WriteLittleEndian(buffer, offset, tag);
			WriteLittleEndian(buffer, offset + 2, type);
			WriteLittleEndian(buffer, offset + 4, count);
			WriteLittleEndian(buffer, offset + 8, value);

			return offset + 12;
		}

		private static int ReadBigEndian(byte[] buffer, int offset)
			=> (buffer[offset] << 24) | (buffer[offset + 1] << 16) | (buffer[offset + 2] << 8) | buffer[offset + 3];

		private static void WriteBigEndian(byte[] buffer, int value) {
			buffer[0] = (byte) (value >> 24);
			buffer[1] = (byte) (value >> 16);
			buffer[2] = (byte) (value >> 8);
			buffer[3] = (byte) value;
		}

		private static void WriteLittleEndian(byte[] buffer, int offset, int value) {
			buffer[offset] = (byte) value;
			buffer[offset + 1] = (byte) (value >> 8);
			buffer[offset + 2] = (byte) (value >> 16);
			buffer[offset + 3] = (byte) (value >> 24);
		}

		private static uint Crc32(byte[] buffer, int offset, int length, uint seed) {
			var crc = seed;

			for (var index = 0; index < length; index++) {
				crc ^= buffer[offset + index];

				for (var bit = 0; bit < 8; bit++)
					crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
			}

			return crc;
		}
	}
}
