using System;
using System.Collections.Generic;
using System.Linq;
using Nox.CCK.Camera;
using Nox.CCK.Sources;
using Nox.CCK.Utils;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;
using UnityEngine;
using static Nox.Camera.Runtime.CameraViewSettings;

namespace Nox.Camera.Runtime {
	public sealed partial class CameraDocument {
		public const string GENERAL_SUBMENU = "general";

		public const string CAMERAS_SUBMENU = "cameras";

		public const string TIMER_SUBMENU = "timer";

		public const string RESOLUTION_SUBMENU = "resolution";

		public const string MASK_SUBMENU = "mask";

		public const string POSTFX_SUBMENU = "postfx";

		public const string FILTER_SUBMENU = "filter";

		public const string ADVANCED_SUBMENU = "advanced";

		public const string SHAPE_SUBMENU = "shape";

		public const string RATIO_SUBMENU = "ratio";

		public const string FPS_SUBMENU = "fps";

		public const string OUTPUT_SUBMENU = "output";

		public const string MENU_CAMERA_KEY = CameraIds.Menu;

		private string _submenu = GENERAL_SUBMENU;

		private string _filter;

		private string _picked;

		private UiNode _overlay;

		internal UiNode Overlay()
			=> _overlay = Ui.Func(RenderOverlay);

		private void RefreshOverlay()
			=> _overlay?.Refresh();

		private UiNode RenderOverlay(UiProps props) {
			var children = new List<UiNode>(6);

			if (CameraViewSettings.Grid) {
				children.Add(Keyed(GridColumns(), "grid-columns"));
				children.Add(Keyed(GridRows(), "grid-rows"));
			}

			var top = Gradient("ui:textures/gradient_tb.png", "top-left");
			var bottom = Gradient("ui:textures/gradient_bt.png", "lower-left");

			if (top != null)
				children.Add(Keyed(top, "gradient-top"));

			if (bottom != null)
				children.Add(Keyed(bottom, "gradient-bottom"));

			if (CameraViewSettings.Expanded)
				children.Add(Keyed(Header(), "header"));

			children.Add(Keyed(Bottom(), "bottom"));

			return Ui.Fragment(children);
		}


		private void Open(string submenu) {
			_submenu = submenu;
			RefreshOverlay();
		}

		private void OpenFilter(string id) {
			_filter = id;
			Open(FILTER_SUBMENU);
		}

		private void Pick(string id) {
			_picked = null;

			if (PortableCameraSpawner.CurrentId == id)
				Invalidate();
			else
				PortableCameraSpawner.SetCurrent(id);
		}

		private void PickMenu()
			=> PickCamera(MENU_CAMERA_KEY);

		private void PickCamera(string id) {
			_picked = id;
			Invalidate();
		}

		private UiNode Back()
			=> HeaderAction(
				"left",
				() => Open(_submenu == FILTER_SUBMENU ? POSTFX_SUBMENU : GENERAL_SUBMENU)
			);

		private UiNode Actions(string submenu) {
			_scrolls = false;

			return submenu switch {
				CAMERAS_SUBMENU => CameraList(),
				TIMER_SUBMENU => TimerList(),
				RESOLUTION_SUBMENU => ResolutionList(),
				MASK_SUBMENU => MaskList(),
				POSTFX_SUBMENU => FilterList(),
				FILTER_SUBMENU => FilterEditor(),
				ADVANCED_SUBMENU => SettingList(),
				SHAPE_SUBMENU => ShapeList(),
				RATIO_SUBMENU => RatioList(),
				FPS_SUBMENU => FpsList(),
				OUTPUT_SUBMENU => OutputList(),
				_ => Tiles()
			};
		}

		private const int TILE_ROWS_MAX = 3;

		private const int TILE_COLUMNS_FALLBACK = 4;

		private const int SLIDER_SLOTS_MIN = 4;

		private const float TIMER_MIN = 0f;

		private const float TIMER_MAX = 30f;

		private int _tileColumns;

		private float _containerWidth;

		private bool _scrolls;

		private int TileColumns
			=> _tileColumns > 0
				? _tileColumns
				: TILE_COLUMNS_FALLBACK;

		private float AreaWidth
			=> _containerWidth > 0f
				? _containerWidth
				: CameraStyles.RowWidth(TileColumns) + CameraStyles.ScrollInset;

		/// <summary>
		/// Width of a row of the foldout. A scroll gives its horizontal insets back to the scrollbar and the scroll it
		/// holds, so a row stops on the bar track; without a scroll the row only loses the inset of the box.
		/// </summary>
		private float RowWidth
			=> _scrolls
				? AreaWidth - CameraStyles.ScrollInset
				: AreaWidth - CameraStyles.ScrollMargin * 2f;

		/// <summary>
		/// Size of a tile. Fixed rather than derived from the measured width: the height of everything that holds tiles
		/// (the foldout, its scroll, the editor rows) then reads the same on the first frame as on the next one, so a
		/// panel opening never shows an intermediate height. The width is measured from the bar of the page, which is
		/// there whether the foldout is open or not.
		/// </summary>
		private float UnitWidth
			=> CameraStyles.TileWidth;

		private float RowHeight
			=> CameraStyles.TileHeight;

		private void OnBarResize(Vector2 size)
			=> Measure(size.x);

		private void Measure(float width) {
			var gap = CameraStyles.TileGap;

			if (width <= 0f)
				return;

			var area    = width - CameraStyles.ScrollInset;
			var columns = Mathf.Max(2, Mathf.FloorToInt((area + gap) / (CameraStyles.TileWidth + gap)));

			if (columns % 2 == 1)
				columns--;

			if (columns == _tileColumns && Mathf.Abs(width - _containerWidth) < 0.5f)
				return;

			_tileColumns    = columns;
			_containerWidth = width;

			RefreshOverlay();
		}

		private UiNode Sized(UiNode node) {
			if (node?.Props != null) {
				node.Props["width"]  = UnitWidth;
				node.Props["height"] = RowHeight;
			}

			return node;
		}

		private static UiNode Filled(UiNode node) {
			if (node?.Props != null) {
				node.Props["width"]  = "fill";
				node.Props["height"] = "fill";
			}

			return node;
		}

		private UiNode TileGrid(IEnumerable<UiNode> tiles)
			=> Ui.Grid(
				Ui.Props(
					("width", "fill"),
					("height", "auto"),
					("gap", "@dimen/gap"),
					("fit", true),
					("min-cell", CameraStyles.TileWidth),
					("even", true),
					("ratio", CameraStyles.TileWidth / CameraStyles.TileHeight),
					("align", "top-left"),
					("raycast", true)
				),
				tiles.ToArray()
			);

		/// <summary>
		/// Container of the tiles: a grid, or a scroll when they do not fit in <see cref="TILE_ROWS_MAX"/> rows. The
		/// column count comes from the bar of the page (always there, whatever the foldout shows), never from the
		/// container itself, so the choice cannot feed on the width it changes.
		/// </summary>
		private UiNode TileArea(List<UiNode> tiles) {
			var columns = _tileColumns > 0
				? _tileColumns
				: tiles.Count;
			var rows = Mathf.CeilToInt(tiles.Count / (float)Mathf.Max(1, columns));

			_scrolls = rows > TILE_ROWS_MAX;

			if (!_scrolls)
				return TileGrid(tiles);

			return Ui.Scroll(
				Ui.Props(
					("width", "fill"),
					("height", RowHeight * TILE_ROWS_MAX + CameraStyles.TileGap * (TILE_ROWS_MAX - 1)),
					("gap", "@dimen/gap"),
					("padding", new UiEdge(CameraStyles.ScrollMargin, 0f, CameraStyles.ScrollMargin, 0f)),
					("fade", false),
					("vertical", true),
					("raycast", true)
				),
				TileGrid(tiles)
			);
		}

		private UiNode TimerList()
			=> Ui.Element(
				"row",
				Ui.Props(
					("width", "fill"),
					("height", RowHeight),
					("gap", "@dimen/gap"),
					("align", "middle-left")
				),
				SettingTile(
					"timer",
					() => CameraViewSettings.Delay,
					TIMER_MIN,
					TIMER_MAX,
					value => value <= 0f
						? CameraText.Label("camera.settings.timer.off")
						: CameraText.Label("camera.timer.on", Mathf.RoundToInt(value)),
					SetTimer
				)
			);

		private UiNode SettingList() {
			var camera = _camera;

			if (camera?.Camera == null)
				return Empty();

			var physical = CameraAdvanced.Physical(camera);
			var sliders  = physical
				? PhysicalSliders(camera)
				: MinimalSliders(camera);

			_scrolls = (sliders.Count + 1) / 2 + 1 > TILE_ROWS_MAX;

			var rows = new List<UiNode>((sliders.Count + 1) / 2 + 1) {
				EditorLine(
					new List<UiNode>(2) {
						Sized(PhysicalTile(camera)),
						Sized(ResetTile(camera))
					}
				)
			};

			for (var index = 0; index < sliders.Count; index += 2)
				rows.Add(EditorLine(
					index + 1 < sliders.Count
						? new List<UiNode>(2) { sliders[index], sliders[index + 1] }
						: new List<UiNode>(1) { sliders[index] }
				));

			var content = Ui.Column(
				Ui.Props(
					("width", "fill"),
					("height", "auto"),
					("gap", "@dimen/gap"),
					("align", "top-left")
				),
				rows.ToArray()
			);

			if (!_scrolls)
				return content;

			return Ui.Scroll(
				Ui.Props(
					("width", "fill"),
					("height", RowHeight * TILE_ROWS_MAX + CameraStyles.TileGap * (TILE_ROWS_MAX - 1)),
					("gap", "@dimen/gap"),
					("padding", new UiEdge(CameraStyles.ScrollMargin, 0f, CameraStyles.ScrollMargin, 0f)),
					("fade", false),
					("vertical", true),
					("raycast", true)
				),
				content
			);
		}

		private UiNode ResolutionList() {
			var tiles = new List<UiNode>(CameraViewSettings.Sizes.Length);

			for (var index = 0; index < CameraViewSettings.Sizes.Length; index++) {
				var step = index;

				tiles.Add(UiLayout.ActionTile(
					SizeIcon(step),
					Units.FormatResolution(
						CameraViewSettings.Sizes[step].x,
						CameraViewSettings.Sizes[step].y
					),
					() => PickResolution(step),
					false,
					null,
					null,
					null,
					step == CameraViewSettings.Resolution
				));
			}

			return TileArea(tiles);
		}

		private UiNode ShapeList() {
			var shapes = (CameraPhotoShape[])Enum.GetValues(typeof(CameraPhotoShape));
			var tiles = new List<UiNode>(shapes.Length);

			foreach (var shape in shapes) {
				var step = shape;

				tiles.Add(UiLayout.ActionTile(
					ShapeIcon(step),
					ShapeText(step),
					() => PickShape(step),
					false,
					null,
					null,
					null,
					step == Shape
				));
			}

			return TileArea(tiles);
		}

		private UiNode RatioList() {
			var tiles = new List<UiNode>(CameraViewSettings.Ratios.Length);

			for (var index = 0; index < CameraViewSettings.Ratios.Length; index++) {
				var step = index;

				tiles.Add(UiLayout.ActionTile(
					RatioIcon(CameraViewSettings.Ratios[step].Id),
					RatioText(CameraViewSettings.Ratios[step].Id),
					() => PickRatio(step),
					Shape != CameraPhotoShape.Flat,
					null,
					null,
					null,
					step == Ratio
				));
			}

			return TileArea(tiles);
		}

		private UiNode FpsList()
			=> EditorLine(new List<UiNode>(2) {
				SettingTile(
					"fps",
					() => Fps,
					FPS_MIN,
					FPS_MAX,
					value => value <= 0f
						? CameraText.Label("camera.fps.auto")
						: Units.FormatNumber(value, 0) + " fps",
					SetFps
				),
				Sized(ResetFpsTile())
			});

		private static void SetFps(float fps)
			=> CameraViewSettings.SetFpsSilent(Mathf.RoundToInt(fps));

		private UiNode ResetFpsTile()
			=> UiLayout.ActionTile(
				"ui:icons/action/refresh.png",
				CameraText.Label("camera.settings.reset"),
				() => {
					SetFps(0f);
					RefreshOverlay();
				}
			);

		private UiNode OutputList() {
			if (Mode == CameraCaptureMode.Stream)
				return StreamList();

			var formats = Mode == CameraCaptureMode.Photo
				? CameraOutputFormats.PhotoIds
				: CameraOutputFormats.VideoIds;
			var current = Mode == CameraCaptureMode.Photo
				? CameraOutputSettings.Photo
				: CameraOutputSettings.Video;
			var tiles = new List<UiNode>(formats.Length);

			foreach (var format in formats) {
				var value = format;

				tiles.Add(UiLayout.ActionTile(
					CameraOutputFormats.IconOf(value),
					CameraText.Label($"camera.output.{value}"),
					() => PickOutput(value),
					false,
					null,
					null,
					null,
					value == current
				));
			}

			return TileArea(tiles);
		}

		private void PickOutput(string format) {
			if (Mode == CameraCaptureMode.Photo)
				CameraOutputSettings.SetPhoto(format);
			else
				CameraOutputSettings.SetVideo(format);

			Open(OUTPUT_SUBMENU);
		}

		/// <summary>
		/// Destination of a stream: the URL the native backend opens (a server the encoder writes to, or the shared
		/// texture publishing the picture); an empty field uses the default URL of the camera.
		/// </summary>
		private UiNode StreamList()
			=> Ui.Column(
				Ui.Props(
					("width", RowWidth),
					("height", "auto"),
					("gap", "@dimen/gap"),
					("align", "top-left")
				),
				Ui.Text(
					CameraRecord.Supports(StreamDestination(_camera))
						? StreamDestination(_camera)
						: CameraText.Label("camera.stream.missing"),
					Ui.Props(("width", "fill"), ("height", 32f))
				),
				Ui.Input(
					CameraText.Label("camera.stream.placeholder"),
					Ui.Props(
						("value", CameraViewSettings.StreamTarget),
						("width", "fill"),
						("height", RowHeight),
						("size", 22f),
						("onChanged", new Action<string>(SetStreamTarget)),
						("onSubmit", new Action<string>(SetStreamTarget))
					)
				),
				EditorLine(new List<UiNode>(1) {
					Sized(ResetStreamTile())
				})
			);

		private UiNode ResetStreamTile()
			=> UiLayout.ActionTile(
				"ui:icons/action/refresh.png",
				CameraText.Label("camera.settings.reset"),
				() => SetStreamTarget(string.Empty)
			);

		private UiNode FilterList() {
			var filters = CameraFilterRegistry.All;
			var tiles = new List<UiNode>(filters.Count);
			var camera = _camera?.Id;

			foreach (var filter in filters)
				tiles.Add(FilterTile(filter, camera));

			return TileArea(tiles);
		}

		private UiNode FilterTile(ICameraFilter filter, string camera) {
			var id = filter.Id;
			var adjustable = CameraFilterRegistry.IsAdjustable(id);
			var tile = UiLayout.ActionTile(
				CameraFilterRegistry.Icon(filter),
				CameraFilterRegistry.Label(filter),
				adjustable
					? () => OpenFilter(id)
					: () => ToggleFilter(id),
				!CameraFilterRegistry.IsAvailable(camera, id),
				null,
				null,
				null,
				CameraFilterRegistry.IsEnabled(camera, id)
			);

			if (!adjustable)
				return tile;

			return Ui.Element(
				"panel",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("raycast", false)
				),
				Filled(tile),
				Ui.Element(
					"column",
					Ui.Props(
						("width", "fill"),
						("height", "fill"),
						("align", "top-right"),
						("padding", CameraStyles.EdgeBadge),
						("raycast", false)
					),
					Ui.Image(
						"ui:icons/nav/up.png",
						Ui.Props(
							("width", CameraStyles.Badge),
							("height", CameraStyles.Badge),
							("aspect", true),
							("color", "@color/text-disabled"),
							("raycast", false)
						)
					)
				)
			);
		}

		private UiNode FilterEditor() {
			var filter = CameraFilterRegistry.Find(_filter);

			if (filter == null)
				return TileArea(new List<UiNode>());

			var id = filter.Id;
			var camera = _camera;
			var available = CameraFilterRegistry.IsAvailable(camera?.Id, id);
			var enabled = CameraFilterRegistry.IsEnabled(camera?.Id, id);
			var disabled = !enabled || !available;
			var options = CameraFilterRegistry.OptionsOf(filter, camera);
			var line = new List<UiNode>(4) {
				Sized(
					UiLayout.ActionTile(
						CameraFilterRegistry.Icon(filter),
						CameraFilterRegistry.Label(filter),
						() => ToggleFilter(id),
						!available,
						null,
						null,
						null,
						enabled
					)
				),
				Sized(
					UiLayout.ActionTile(
						"ui:icons/action/refresh.png",
						CameraText.Label("camera.filter.reset"),
						() => ResetFilter(id)
					)
				)
			};
			var sliders = new List<CameraRangeOption>(1);
			var choices = new List<CameraChoiceOption>(1);

			foreach (var option in options) {
				switch (option) {
					case CameraToggleOption toggle:
						line.Add(Sized(ToggleTile(filter, camera, toggle, disabled)));
						break;
					case CameraRangeOption range:
						sliders.Add(range);
						break;
					case CameraChoiceOption choice:
						choices.Add(choice);
						break;
				}
			}

			var children = new List<UiNode>(2 + sliders.Count + choices.Count);

			if (sliders.Count > 0 && TileColumns - line.Count >= SLIDER_SLOTS_MIN) {
				line.Add(SliderTile(filter, camera, sliders[0], disabled));
				sliders.RemoveAt(0);
			}

			children.Add(EditorLine(line));

			foreach (var range in sliders)
				children.Add(EditorLine(new List<UiNode>(1) {
					SliderTile(filter, camera, range, disabled)
				}));

			foreach (var choice in choices)
				children.Add(ChoiceRow(filter, camera, choice));

			return Ui.Column(
				Ui.Props(
					("width", "fill"),
					("height", "auto"),
					("gap", "@dimen/gap"),
					("align", "top-left")
				),
				children.ToArray()
			);
		}

		private UiNode EditorLine(List<UiNode> nodes)
			=> Ui.Element(
				"row",
				Ui.Props(
					("width", RowWidth),
					("height", RowHeight),
					("gap", "@dimen/gap"),
					("align", "middle-left")
				),
				nodes.ToArray()
			);

		private static UiNode ToggleTile(
			ICameraFilter filter,
			ICamera camera,
			CameraToggleOption toggle,
			bool disabled
		)
			=> UiLayout.ActionTile(
				toggle.Checked ? "ui:icons/action/toggle_on.png" : "ui:icons/action/toggle_off.png",
				CameraFilterRegistry.OptionLabel(filter, toggle),
				() => CameraFilterRegistry.SetOption(camera, filter.Id, toggle.Id, !toggle.Checked),
				disabled,
				null,
				null,
				null,
				toggle.Checked
			);

		private static string[] Choices(ICameraFilter filter, CameraChoiceOption choice) {
			var labels = new string[choice.Choices.Length];

			for (var index = 0; index < labels.Length; index++)
				labels[index] = CameraText.Label($"camera.filter.{filter.Id}.{choice.Id}.{choice.Choices[index]}");

			return labels;
		}

		private UiNode ChoiceRow(
			ICameraFilter filter,
			ICamera camera,
			CameraChoiceOption choice
		) => Ui.Column(
				Ui.Props(
					("width", RowWidth),
					("height", "auto"),
					("gap", "@dimen/gap-sm"),
					("align", "top-left")
				),
				Ui.Text(CameraFilterRegistry.OptionLabel(filter, choice), Ui.Props(
					("style", UiLayout.CAPTION_STYLE),
					("width", "fill")
				)),
				UiLayout.Tabs(
					Choices(filter, choice),
					choice.Index,
					index => CameraFilterRegistry.SetOption(
						camera,
						filter.Id,
						choice.Id,
						choice.Choices[index]
					)
				)
			);

		private List<UiNode> MinimalSliders(ICamera camera)
			=> new(3) {
				SettingTile(
					"fov",
					() => CameraAdvanced.FieldOfView(camera),
					15f,
					120f,
					value => Units.FormatDegrees(value, 0),
					value => CameraAdvanced.SetFieldOfView(camera, Mathf.Round(value))
				),
				SettingTile(
					"near",
					() => CameraAdvanced.Near(camera),
					0.01f,
					1f,
					value => Units.FormatDistance(value),
					value => CameraAdvanced.SetNear(camera, value)
				),
				SettingTile(
					"far",
					() => CameraAdvanced.Far(camera),
					10f,
					2000f,
					value => Units.FormatDistance(value),
					value => CameraAdvanced.SetFar(camera, value)
				)
			};

		private List<UiNode> PhysicalSliders(ICamera camera)
			=> new(9) {
				SettingTile(
					"iso",
					() => CameraAdvanced.Iso(camera),
					50f,
					6400f,
					value => Units.FormatNumber(value, 0),
					value => CameraAdvanced.SetIso(camera, value)
				),
				SettingTile(
					"aperture",
					() => CameraAdvanced.Aperture(camera),
					1f,
					22f,
					value => "f/" + Units.FormatNumber(value, 1),
					value => CameraAdvanced.SetAperture(camera, value)
				),
				SettingTile(
					"shutter",
					() => CameraAdvanced.Shutter(camera),
					0.001f,
					0.2f,
					value => Units.FormatNumber(value, 3) + "s",
					value => CameraAdvanced.SetShutter(camera, value)
				),
				SettingTile(
					"focus",
					() => CameraAdvanced.Focus(camera),
					0.5f,
					50f,
					value => Units.FormatDistance(value),
					value => CameraAdvanced.SetFocus(camera, value)
				),
				SettingTile(
					"focal",
					() => CameraAdvanced.Focal(camera),
					10f,
					300f,
					value => Units.Format(value, Unit.Millimeter, decimals: 0),
					value => CameraAdvanced.SetFocal(camera, value)
				),
				SettingTile(
					"sensor-width",
					() => CameraAdvanced.SensorWidth(camera),
					4f,
					70f,
					value => Units.Format(value, Unit.Millimeter),
					value => CameraAdvanced.SetSensorWidth(camera, value)
				),
				SettingTile(
					"sensor-height",
					() => CameraAdvanced.SensorHeight(camera),
					3f,
					50f,
					value => Units.Format(value, Unit.Millimeter),
					value => CameraAdvanced.SetSensorHeight(camera, value)
				),
				SettingTile(
					"near",
					() => CameraAdvanced.Near(camera),
					0.01f,
					1f,
					value => Units.FormatDistance(value),
					value => CameraAdvanced.SetNear(camera, value)
				),
				SettingTile(
					"far",
					() => CameraAdvanced.Far(camera),
					10f,
					2000f,
					value => Units.FormatDistance(value),
					value => CameraAdvanced.SetFar(camera, value)
				)
			};

		private UiNode PhysicalTile(ICamera camera) {
			var physical = CameraAdvanced.Physical(camera);

			return UiLayout.ActionTile(
				physical
					? "ui:icons/action/toggle_on.png"
					: "ui:icons/action/toggle_off.png",
				CameraText.Label("camera.settings.physical"),
				() => {
					CameraAdvanced.SetPhysical(camera, !physical);
					RefreshOverlay();
				},
				false,
				null,
				null,
				null,
				physical
			);
		}

		private UiNode ResetTile(ICamera camera)
			=> UiLayout.ActionTile(
				"ui:icons/action/refresh.png",
				CameraText.Label("camera.settings.reset"),
				() => {
					CameraAdvanced.Reset(camera);
					RefreshOverlay();
				}
			);

		private UiNode SettingTile(
			string type,
			Func<float> read,
			float min,
			float max,
			Func<float, string> format,
			Action<float> onChanged
		)
			=> SliderTile(
				CameraText.Label($"camera.settings.{type}"),
				CameraText.Description($"camera.settings.{type}"),
				read,
				min,
				max,
				format,
				onChanged,
				false
			);

		private UiNode SliderTile(
			string label,
			string description,
			Func<float> read,
			float min,
			float max,
			Func<float, string> format,
			Action<float> onChanged,
			bool disabled
		)
			=> Ui.Element(
				"panel",
				Ui.Props(
					("style", UiLayout.ACTION_TILE_STYLE),
					("width", "fill"),
					("height", RowHeight),
					("padding", 0),
					("raycast", false)
				),
				LiveSlider(read, onChanged, min, max, disabled),
				Ui.Element(
					"row",
					Ui.Props(
						("width", "fill"),
						("height", "fill"),
						("align", "middle-left"),
						("padding", CameraStyles.EdgeSlider),
						("gap", "@dimen/gap"),
						("raycast", false)
					),
					SliderLabel(label, description),
					Ui.Element(
						"live",
						Ui.Props(
							("provider", new Func<string>(() => format(read()))),
							("size", "@number/size-caption"),
							("color", "@color/text"),
							("align", "middle-right"),
							("width", "fill"),
							("interval", 0.1f)
						)
					)
				)
			);

		private static UiNode LiveSlider(
			Func<float> read,
			Action<float> onChanged,
			float min,
			float max,
			bool disabled
		) {
			var slider = Ui.Slider(
				0f,
				onChanged,
				Ui.Props(
					("min", min),
					("max", max),
					("src", "@drawable/panel"),
					("fill-src", "@drawable/panel"),
					("ppu", "@number/ppu-md"),
					("width", "fill"),
					("height", "fill"),
					("disabled", disabled)
				)
			);

			slider.Props["value"] = new CameraValue(read);

			return slider;
		}

		private static UiNode SliderLabel(string label, string description) {
			var parts = new List<UiNode>(2) {
				Ui.Text(label, Ui.Props(("style", UiLayout.CAPTION_STYLE)))
			};

			if (!string.IsNullOrEmpty(description))
				parts.Add(Ui.Text(description, Ui.Props(
					("style", UiLayout.CAPTION_STYLE),
					("color", "@color/text-disabled")
				)));

			return Ui.Column(
				Ui.Props(
					("width", "auto"),
					("height", "auto"),
					("gap", 0),
					("align", "middle-left")
				),
				parts.ToArray()
			);
		}

		private UiNode SliderTile(
			ICameraFilter filter,
			ICamera camera,
			CameraRangeOption range,
			bool disabled
		)
			=> SliderTile(
				CameraFilterRegistry.OptionLabel(filter, range),
				CameraText.Description($"camera.filter.{filter.Id}.{range.Id}"),
				() => range.Number,
				range.Min,
				range.Max,
				value => Units.FormatStep(value, range.Step),
				value => CameraFilterRegistry.SetOption(camera, filter.Id, range.Id, value),
				disabled
			);

		private UiNode MaskList() {
			var tiles = new List<UiNode>(CameraMaskGroup.All.Length);

			foreach (var group in CameraMaskGroup.All) {
				var mask = group.Mask;
				var active = mask != 0 && (CameraViewSettings.Mask & mask) == mask;

				tiles.Add(UiLayout.ActionTile(
					active
						? "ui:icons/fx/visibility.png"
						: "ui:icons/fx/visibility_off.png",
					group.Label,
					() => ToggleMask(mask),
					false,
					null,
					null,
					null,
					active
				));
			}

			return TileArea(tiles);
		}

		private UiNode CameraList() {
			var chips = new List<UiNode>(PortableCameraSpawner.Count + 3);

			if (MenuCamera != null)
				chips.Add(UiLayout.ActionTile(
					IconOf(MenuCamera),
					NameOf(MenuCamera),
					PickMenu,
					false,
					null,
					null,
					null,
					_camera != null
						&& _camera.Id == MENU_CAMERA_KEY
				));

			foreach (var camera in PortableCameraSpawner.All)
				if (camera != null)
					chips.Add(UiLayout.ActionTile(
						IconOf(camera),
						NameOf(camera),
						() => Pick(camera.Id),
						false,
						null,
						null,
						null,
						_camera != null
							&& camera.Id == _camera.Id
					));

			chips.Add(UiLayout.ActionTile(
				"ui:icons/action/add.png",
				CameraText.Label("camera.action.add-camera"),
				Spawn
			));

			if (_camera != null && _camera.Id != MENU_CAMERA_KEY)
				chips.Add(Spacer());

			if (_camera is ICameraProfile profile && profile.Profiles is { Length: > 1 })
				chips.Add(UiLayout.ActionTile(
					"ui:icons/action/apps.png",
					$"{CameraText.Label("camera.action.profile")} · {profile.CurrentProfile}",
					() => CycleProfile(profile)
				));

			if (_camera != null && _camera.Id != MENU_CAMERA_KEY)
				chips.Add(UiLayout.ActionTile(
					"ui:icons/nav/close.png",
					CameraText.Label("camera.action.close-camera"),
					DespawnCurrent,
					false,
					null,
					null,
					null,
					false,
					"@color/danger"
				));

			return Ui.Element(
				"row",
				Ui.Props(
					("width", "fill"),
					("height", "auto"),
					("gap", "@dimen/gap"),
					("align", "middle-left"),
					("raycast", true)
				),
				chips.ToArray()
			);
		}

		private static string NameOf(ICamera camera)
			=> camera is ICameraDetails details
				? details.Name.Resolve()
				: camera.Id;

		private static ResourceTextureSource IconOf(ICamera camera)
			=> camera is ICameraDetails details
				? details.Icon
				: "ui:icons/mode/photo.png";
	}
}
