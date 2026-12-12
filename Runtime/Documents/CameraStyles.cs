using Nox.CCK.Theme;
using Nox.UI.Declarative;
using UnityEngine;

namespace Nox.Camera.Runtime {
	internal static class CameraStyles {
		public const string PLATE   = "@style/camera-plate";
		public const string TITLE   = "@style/camera-title";
		public const string CAPTION = "@style/camera-caption";
		public const string SHUTTER = "@style/camera-shutter";
		public const string SHUTTER_DARK = "@style/camera-shutter-dark";
		public const string COUNT = "@style/camera-shutter-count";

		private static UiStyleSheet _sheet;

		public static UiStyleSheet Sheet
			=> _sheet != null
				? _sheet
				: _sheet = Build();

		public static float TileWidth
			=> Number("number/width-action", 150f);

		public static float TileHeight
			=> Number("number/height-action", 100f);

		public static float TileGap
			=> Number("dimen/gap", 8f);

		public static float Badge
			=> Number("number/camera-size-badge", 26f);

		/// <summary>Gutter the camera scrolls keep on each side, like the body of the other pages.</summary>
		public static float ScrollMargin
			=> Number("number/camera-size-scroll-margin", 16f);

		/// <summary>Width a scroll takes from its content: gutter + bar + bar margin + gutter.</summary>
		public static float ScrollInset
			=> Number("number/camera-size-scrollbar", 72f);

		public static string EdgeBadge
			=> Dimen("dimen/camera-edge-badge", "0,14,14,0");

		/// <summary>Inset of the foldout box holding a submenu.</summary>
		public static string EdgeBox
			=> Dimen("dimen/camera-edge-box", "16,16,16,16");

		/// <summary>Same inset without its horizontal sides, given back to the scrollbar and the scroll it holds.</summary>
		public static string EdgeBoxScroll
			=> Dimen("dimen/camera-edge-box-scroll", "0,16,0,16");

		public static string EdgeSlider
			=> Dimen("dimen/camera-edge-slider", "24,0,24,0");

		/// <summary>Width of a full row of action tiles, the slider included.</summary>
		public static float RowWidth(int columns)
			=> TileWidth * columns + TileGap * (columns - 1);

		public static float Ppum
			=> UiDensity.Factor(Number("number/ppum", UiDensity.Ppu));

		private static float Number(string key, float fallback) {
			if (Sheet.TryGet(key, out var styled) && styled.kind == UiStyleKind.Number && styled.number > 0f)
				return styled.number;

			return ThemeManager.GetStyle(key, fallback) is float value && value > 0f
				? value
				: fallback;
		}

		private static string Dimen(string key, string fallback)
			=> Sheet.TryGet(key, out var styled)
				&& styled.kind == UiStyleKind.String
				&& !string.IsNullOrEmpty(styled.text)
					? styled.text
					: ThemeManager.GetStyle(key, fallback) as string
						?? fallback;

		private static string Key(string reference)
			=> reference.Length > 0 && reference[0] == UiStyles.PREFIX
				? reference.Substring(1)
				: reference;

		private static UiStyleSheet Build() {
			var sheet = ScriptableObject.CreateInstance<UiStyleSheet>();

			sheet.name      = "[Camera Stylesheet]";
			sheet.hideFlags = HideFlags.DontSave;

			sheet.Set("number/camera-height-shade", 250f);
			sheet.Set("number/camera-height-track", 8f);
			sheet.Set("number/camera-ppu-track", 30f);
			sheet.Set("number/camera-size-shutter", 96f);
			sheet.Set("number/camera-size-shutter-icon", 36f);
			sheet.Set("number/camera-size-shutter-count", 40f);
			sheet.Set("number/camera-size-badge", 26f);
			sheet.Set("number/camera-size-scrollbar", 72f);
			sheet.Set("number/camera-size-scroll-margin", 16f);
			sheet.Set("number/camera-grid-line", 2f);
			sheet.Set("dimen/camera-edge-header", "32,32,32,0");
			sheet.Set("dimen/camera-edge-bar", "32,0,32,32");
			sheet.Set("dimen/camera-edge-badge", "0,14,14,0");
			sheet.Set("dimen/camera-edge-box", "16,16,16,16");
			sheet.Set("dimen/camera-edge-box-scroll", "0,16,0,16");
			sheet.Set("dimen/camera-edge-slider", "24,0,24,0");
			sheet.Set("color/camera-shade", new Color(0f, 0f, 0f, 0.7529412f));
			sheet.Set("color/camera-grid", new Color(1f, 1f, 1f, 0.2509804f));
			sheet.Set("color/camera-record", new Color(0.92156863f, 0.11764706f, 0.11764706f, 1f));
			sheet.Set("color/camera-record-hover", new Color(1f, 0.21960784f, 0.21960784f, 1f));
			sheet.Set("color/camera-record-pressed", new Color(0.7411765f, 0.078431375f, 0.078431375f, 1f));

			sheet.SetStyle(
				Key(PLATE),
				("src", "@drawable/panel"),
				("slice", "true"),
				("ppu", "@number/ppu-lg"),
				("background", "black"),
				("mask", "true"),
				("raycast", "true")
			);

			sheet.SetStyle(
				Key(TITLE),
				("size", "@number/size-subtitle"),
				("color", "@color/on-accent")
			);

			sheet.SetStyle(
				Key(CAPTION),
				("size", "@number/size-caption"),
				("color", "@color/text-disabled")
			);

			sheet.SetStyle(
				Key(COUNT),
				("size", "@number/camera-size-shutter-count"),
				("color", "@color/on-accent")
			);

			sheet.SetStyle(
				Key(SHUTTER),
				("src", "textures/circle_large.png"),
				("background", "@color/camera-record"),
				("hover", "@color/camera-record-hover"),
				("pressed", "@color/camera-record-pressed"),
				("width", "@number/camera-size-shutter"),
				("height", "@number/camera-size-shutter")
			);

			sheet.SetStyle(
				Key(SHUTTER_DARK),
				("src", "textures/circle_large.png"),
				("background", "@color/control"),
				("hover", "@color/control-hover"),
				("pressed", "@color/control-pressed"),
				("width", "@number/camera-size-shutter"),
				("height", "@number/camera-size-shutter")
			);

			return sheet;
		}
	}
}
