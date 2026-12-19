using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace Nox.Camera.Runtime {
	internal sealed class CameraConfig {
		[JsonProperty("filters")]
		public string[] Filters = Array.Empty<string>();

		[JsonProperty("options")]
		public Dictionary<string, Dictionary<string, object>> Options = new(StringComparer.OrdinalIgnoreCase);
	}

	internal sealed class CameraOutputConfig {
		[JsonProperty("folder")]
		public string Folder = CameraOutputSettings.DEFAULT_FOLDER;

		[JsonProperty("pattern")]
		public string Pattern = CameraOutputSettings.DEFAULT_PATTERN;

		[JsonProperty("photo")]
		public string Photo = CameraOutputSettings.DEFAULT_PHOTO;

		[JsonProperty("video")]
		public string Video = CameraOutputSettings.DEFAULT_VIDEO;
	}

	internal sealed class CameraConfigs {
		[JsonProperty("version")]
		public int Version = 5;

		[JsonProperty("output")]
		public CameraOutputConfig Output = new();

		[JsonProperty("cameras")]
		public Dictionary<string, CameraConfig> Cameras = new(StringComparer.OrdinalIgnoreCase);
	}
}
