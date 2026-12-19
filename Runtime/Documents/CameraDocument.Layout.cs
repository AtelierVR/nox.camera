using System;
using System.Collections.Generic;
using Nox.CCK.Utils;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;
using UnityEngine;
using static Nox.Camera.Runtime.CameraViewSettings;

namespace Nox.Camera.Runtime {
	public sealed partial class CameraDocument {
		private UiNode Surface() {
			var camera = _camera;

			if (camera == null)
				return Plate(new[] { Empty() });

			var children = new List<UiNode>(4) {
				Keyed(PreviewArea(camera), "preview"),
				Keyed(FlashArea(), "flash"),
				Keyed(Overlay(), "overlay")
			};

			return Plate(children);
		}

		/// <summary>
		/// Picture of the camera, in its own node: the texture only exists once the camera has rendered its first frame,
		/// which happens after this page is built, so it has to be refreshed when it arrives instead of waiting for the
		/// page to be built again.
		/// </summary>
		private UiNode PreviewArea(ICamera camera)
			=> _preview = Ui.Func(_ => Preview(camera));

		private void RefreshPreview()
			=> _preview?.Refresh();

		private UiNode FlashArea()
			=> _flashNode = Ui.Func(_ => FlashNode());

		private UiNode FlashNode()
			=> Ui.Element(
				"panel",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("raycast", false),
					("background", new Color(1f, 1f, 1f, FLASH_ALPHA * _flashAlpha))
				),
				(IEnumerable<UiNode>)null
			);

		private void RefreshFlash()
			=> _flashNode?.Refresh();

		private static UiNode Keyed(UiNode node, string key) {
			if (node?.Props != null)
				node.Props["key"] = key;

			return node;
		}

		private UiNode Preview(ICamera camera)
			=> Ui.Element(
				"raw",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("fit", "cover"),
					("texture", new Func<Texture>(() => camera.Texture)),
					("raycast", false),
					("onResize", new Action<Vector2>(OnPreviewResize))
				)
			);

		private void OnPreviewResize(Vector2 size) {
			if (_camera is not ICameraPreview preview)
				return;

			if (size.x < 1f || size.y < 1f)
				return;

			var density = CameraStyles.Ppum;

			preview.SetPreviewSize(
				Mathf.Clamp(Mathf.RoundToInt(size.x * density), PREVIEW_SIZE_MIN, PREVIEW_SIZE_MAX),
				Mathf.Clamp(Mathf.RoundToInt(size.y * density), PREVIEW_SIZE_MIN, PREVIEW_SIZE_MAX)
			);
		}

		private static UiNode Plate(IEnumerable<UiNode> children) {
			var nodes = new List<UiNode>(2) { Keyed(Backdrop(), "backdrop") };

			nodes.AddRange(children);

			return Ui.Element(
				"panel",
				Ui.Props(
					("style", CameraStyles.PLATE),
					("width", "fill"),
					("height", "fill")
				),
				nodes.ToArray()
			);
		}

		private static UiNode Backdrop()
			=> Ui.Element(
				"panel",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("background", "black"),
					("raycast", false)
				),
				(IEnumerable<UiNode>)null
			);

		private static UiNode Gradient(string path, string align) {
			var sprite = LoadSprite(path);

			if (!sprite)
				return null;

			return Ui.Element(
				"column",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("align", align),
					("raycast", false)
				),
				Ui.Element(
					"raw",
					Ui.Props(
						("width", "fill"),
						("height", "@number/camera-height-shade"),
						("texture", sprite.texture),
						("color", "@color/camera-shade"),
						("raycast", false)
					)
				)
			);
		}

		private UiNode Header()
			=> Ui.Element(
				"column",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("align", "top-left"),
					("padding", "@dimen/camera-edge-header"),
					("gap", 0),
					("raycast", false)
				),
				Ui.Text(TitleText(), Ui.Props(
					("style", CameraStyles.TITLE),
					("width", "fill")
				)),
				Ui.Text(DetailsText(), Ui.Props(
					("style", CameraStyles.CAPTION),
					("width", "fill")
				))
			);

		private string TitleText()
			=> _camera == null
				? CameraText.Label("camera.title")
				: NameOf(_camera);

		private string DetailsText() {
			var size = Size;

			if (_camera != null && _camera.Id != MENU_CAMERA_KEY)
				return _camera is ICameraLens lens
					? CameraText.Label(
						"camera.details.portable",
						size.x,
						size.y,
						Mathf.RoundToInt(lens.FieldOfView)
					)
					: string.Empty;

			var profile = (_camera as ICameraProfile)?.CurrentProfile;

			return string.IsNullOrEmpty(profile)
				? CameraText.Label("camera.details.menu", size.x, size.y)
				: CameraText.Label("camera.details.menu-profile", profile, size.x, size.y);
		}

		private static UiNode HeaderAction(string icon, Action onPress)
			=> UiLayout.HeaderIconAction(
				LoadSprite($"ui:icons/{icon}.png"),
				onPress,
				"@number/height-icon",
				"@number/size-icon-action",
				"@dimen/gap-sm"
			);

		private UiNode Bottom() {
			var children = new List<UiNode>(2) { Bar() };

			if (CameraViewSettings.Expanded)
				children.Add(Foldout());

			return Ui.Element(
				"column",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("align", "lower-left"),
					("padding", "@dimen/camera-edge-bar"),
					("gap", "@dimen/gap"),
					("raycast", false)
				),
				children.ToArray()
			);
		}

		private UiNode Bar() {
			var left = _submenu == GENERAL_SUBMENU
				? Blank()
				: Back();
			var children = new List<UiNode>(3) {
				Keyed(Side(left, "middle-left"), "left"),
				Keyed(Shutter(), "shutter"),
				Keyed(Side(FoldoutAction(), "middle-right"), "right")
			};

			return Ui.Element(
				"row",
				Ui.Props(
					("width", "fill"),
					("height", "@number/camera-size-shutter"),
					("gap", "@dimen/gap"),
					("align", "middle-center"),
					("raycast", false),
					("onResize", new Action<Vector2>(OnBarResize))
				),
				children.ToArray()
			);
		}

		private static UiNode Side(UiNode content, string align)
			=> Ui.Element(
				"column",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("align", align),
					("raycast", false)
				),
				content
			);

		/// <summary>Room of an action, kept when it is not there so the shutter keeps its place.</summary>
		private static UiNode Blank()
			=> Ui.Element(
				"column",
				Ui.Props(
					("width", "@number/height-icon"),
					("height", "@number/height-icon"),
					("raycast", false)
				),
				(IEnumerable<UiNode>)null
			);

		private static UiNode Spacer()
			=> Ui.Element(
				"column",
				Ui.Props(
					("width", "fill"),
					("height", "auto"),
					("raycast", false)
				),
				(IEnumerable<UiNode>)null
			);

		private static UiNode Fill()
			=> Ui.Element(
				"column",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("raycast", false)
				),
				(IEnumerable<UiNode>)null
			);

		private static UiNode GridColumns()
			=> Ui.Element(
				"row",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("raycast", false)
				),
				Fill(),
				GridLine(false),
				Fill(),
				GridLine(false),
				Fill()
			);

		private static UiNode GridRows()
			=> Ui.Element(
				"column",
				Ui.Props(
					("width", "fill"),
					("height", "fill"),
					("raycast", false)
				),
				Fill(),
				GridLine(true),
				Fill(),
				GridLine(true),
				Fill()
			);

		private static UiNode GridLine(bool horizontal)
			=> horizontal
				? Ui.Element(
					"panel",
					Ui.Props(
						("width", "fill"),
						("height", "@number/camera-grid-line"),
						("background", "@color/camera-grid"),
						("raycast", false)
					),
					(IEnumerable<UiNode>)null
				)
				: Ui.Element(
					"panel",
					Ui.Props(
						("width", "@number/camera-grid-line"),
						("height", "fill"),
						("background", "@color/camera-grid"),
						("raycast", false)
					),
					(IEnumerable<UiNode>)null
				);

		private UiNode Shutter() {
			var props = Ui.Props(
				("style", ShutterLive() ? CameraStyles.SHUTTER : ShutterStyle()),
				("onPress", new Action(ShutterPress)),
				("onEnter", new Action(ShutterEnter)),
				("onExit", new Action(ShutterExit)),
				("press", _shutterPress ? 1f : 0f)
			);

			if (_counting)
				return _shutterHover
					? Ui.Button(props, ShutterGlyph("ui:icons/nav/close.png"))
					: Ui.Button(props, Ui.Text($"{Mathf.CeilToInt(_remaining)}", Ui.Props(
						("style", CameraStyles.COUNT),
						("width", "fill"),
						("height", "fill"),
						("align", "middle-center"),
						("raycast", false)
					)));

			var icon = ShutterIcon();

			if (icon == null)
				return Ui.Button(props);

			return Ui.Button(props, ShutterGlyph(icon));
		}

		private static UiNode ShutterGlyph(string icon)
			=> Ui.Image(icon, Ui.Props(
				("width", "@number/camera-size-shutter-icon"),
				("height", "@number/camera-size-shutter-icon"),
				("aspect", true),
				("align", "middle-center"),
				("color", "@color/on-accent"),
				("raycast", false)
			));

		private string ShutterStyle()
			=> Mode == CameraCaptureMode.Photo || Recording
				? CameraStyles.SHUTTER
				: CameraStyles.SHUTTER_DARK;

		private string ShutterIcon()
			=> Mode switch {
				CameraCaptureMode.Video => Recording
					? "ui:icons/mode/stop.png"
					: "ui:icons/mode/record.png",
				CameraCaptureMode.Stream => "ui:icons/mode/stream.png",
				_ => null
			};

		private bool ShutterLive()
			=> Mode == CameraCaptureMode.Stream
			   && _camera != null
			   && CameraRecord.IsRecording(_camera.Id);

		private bool Recording
			=> Mode == CameraCaptureMode.Video
			   && _camera != null
			   && CameraRecord.IsRecording(_camera.Id);

		private UiNode FoldoutAction()
			=> UiLayout.HeaderIconAction(
				LoadSprite(Expanded ? "ui:icons/nav/down.png" : "ui:icons/nav/up.png"),
				ToggleFoldout,
				"@number/height-icon",
				"@number/size-icon-action",
				"@dimen/gap-sm"
			);

		private UiNode Foldout() {
			var children = new List<UiNode>(3);
			var actions  = Actions(_submenu);

			if (_camera is ICameraLens lens)
				children.Add(Keyed(Gutters(Zoom(lens)), "zoom"));

			children.Add(Keyed(Measured(actions), "actions"));

			return Ui.Column(
				Ui.Props(
					("style", UiLayout.BOX_STYLE),
					("width", "fill"),
					("height", "auto"),
					("gap", "@dimen/gap"),
					("padding", _scrolls ? CameraStyles.EdgeBoxScroll : CameraStyles.EdgeBox),
					("align", "top-left")
				),
				children.ToArray()
			);
		}

		/// <summary>
		/// Same gutters as the content of a scroll, for the rows that stand above it: the box gives its own horizontal
		/// insets back to the scrollbar when the foldout scrolls, and those rows have to keep the room of the bar.
		/// </summary>
		private UiNode Gutters(UiNode content)
			=> !_scrolls
				? content
				: Ui.Column(
					Ui.Props(
						("width", "fill"),
						("height", "auto"),
						("padding", new UiEdge(
							CameraStyles.ScrollMargin,
							0f,
							CameraStyles.ScrollInset - CameraStyles.ScrollMargin,
							0f
						)),
						("align", "top-left")
					),
					content
				);

		/// <summary>
		/// Stable parent of the tile area: the tiles pick a grid or a scroll, and that choice has to happen inside a node
		/// that keeps its identity, so only the area is rebuilt and not the whole foldout.
		/// </summary>
		private static UiNode Measured(UiNode content)
			=> Ui.Column(
				Ui.Props(
					("width", "fill"),
					("height", "auto"),
					("gap", "@dimen/gap"),
					("align", "top-left")
				),
				content
			);

		private UiNode Tiles() {
			var tiles = new List<UiNode>(9) {
				UiLayout.ActionTile(
					ModeIcon(Mode),
					ModeText(Mode),
					CycleMode,
					false,
					null,
					null,
					null,
					Mode != CameraCaptureMode.Photo
				),
				UiLayout.ActionTile(
					SizeIcon(CameraViewSettings.Resolution),
					Units.FormatResolution(Size.x, Size.y),
					() => Open(RESOLUTION_SUBMENU),
					false,
					null,
					null,
					null,
					_submenu == RESOLUTION_SUBMENU
				),
				UiLayout.ActionTile(
					"ui:icons/action/photo_library.png",
					CameraText.Label("camera.action.gallery"),
					OpenScreenshots
				),
				UiLayout.ActionTile(
					"ui:icons/action/apps.png",
					CameraViewSettings.Grid
						? CameraText.Label("camera.action.grid-on")
						: CameraText.Label("camera.action.grid-off"),
					ToggleGrid,
					false,
					null,
					null,
					null,
					CameraViewSettings.Grid
				),
				UiLayout.ActionTile(
					"ui:icons/fx/visibility.png",
					CameraText.Label("camera.action.mask"),
					() => Open(MASK_SUBMENU),
					false,
					null,
					null,
					null,
					_submenu == MASK_SUBMENU
				),
				UiLayout.ActionTile(
					"ui:icons/fx/postprocess.png",
					CameraText.Label("camera.action.post-fx"),
					() => Open(POSTFX_SUBMENU),
					false,
					null,
					null,
					null,
					_submenu == POSTFX_SUBMENU
				),
				UiLayout.ActionTile(
					"ui:icons/mode/photo.png",
					CameraText.Label("camera.action.cameras"),
					() => Open(CAMERAS_SUBMENU),
					false,
					null,
					null,
					null,
					_submenu == CAMERAS_SUBMENU
				),
				UiLayout.ActionTile(
					"ui:icons/action/settings.png",
					CameraText.Label("camera.action.advanced"),
					() => Open(ADVANCED_SUBMENU),
					_camera?.Camera == null,
					null,
					null,
					null,
					_submenu == ADVANCED_SUBMENU
				)
			};

			if (Mode != CameraCaptureMode.Photo) {
				tiles.Insert(
					2,
					UiLayout.ActionTile(
						"ui:icons/action/photo_camera.png",
						CameraText.Label("camera.action.screenshot"),
						Screenshot
					)
				);
				tiles.Insert(
					3,
					UiLayout.ActionTile(
						FpsIcon(Fps),
						FpsText(Fps),
						() => Open(FPS_SUBMENU),
						false,
						null,
						null,
						null,
						_submenu == FPS_SUBMENU
					)
				);
				tiles.Insert(
					4,
					UiLayout.ActionTile(
						ShapeIcon(Shape),
						ShapeText(Shape),
						() => Open(SHAPE_SUBMENU),
						false,
						null,
						null,
						null,
						_submenu == SHAPE_SUBMENU
					)
				);
			} else {
				tiles.Insert(
					1,
					UiLayout.ActionTile(
						RatioIcon(PhotoRatio.Id),
						RatioText(PhotoRatio.Id),
						() => Open(RATIO_SUBMENU),
						Shape != CameraPhotoShape.Flat,
						null,
						null,
						null,
						_submenu == RATIO_SUBMENU
					)
				);
				tiles.Insert(
					1,
					UiLayout.ActionTile(
						ShapeIcon(Shape),
						ShapeText(Shape),
						() => Open(SHAPE_SUBMENU),
						false,
						null,
						null,
						null,
						_submenu == SHAPE_SUBMENU
					)
				);
				tiles.Insert(
					4,
					UiLayout.ActionTile(
						TimerIcon(Delay),
						DelayText(Delay),
						() => Open(TIMER_SUBMENU),
						false,
						null,
						null,
						null,
						_submenu == TIMER_SUBMENU
					)
				);
			}

			if (Mode == CameraCaptureMode.Stream)
				tiles.Insert(
					4,
					UiLayout.ActionTile(
						"ui:icons/mode/stream.png",
						StreamText(),
						() => Open(OUTPUT_SUBMENU),
						false,
						null,
						null,
						null,
						_submenu == OUTPUT_SUBMENU
					)
				);
			else
				tiles.Add(UiLayout.ActionTile(
					Mode == CameraCaptureMode.Photo
						? "ui:icons/action/photo_camera.png"
						: "ui:icons/mode/record.png",
					CameraText.Label("camera.action.output"),
					() => Open(OUTPUT_SUBMENU),
					false,
					null,
					null,
					null,
					_submenu == OUTPUT_SUBMENU
				));

			return TileArea(tiles);
		}

		private string StreamText()
			=> StreamDestination(_camera);

		private static UiNode Zoom(ICameraLens camera)
			=> Ui.Element(
				"slider",
				Ui.Props(
					("width", "fill"),
					("height", "@number/height-control"),
					("track-height", "@number/camera-height-track"),
					("track-src", "@drawable/panel"),
					("fill-src", "@drawable/panel"),
					("ppu", "@number/camera-ppu-track"),
					("background", "@color/switch-off"),
					("fill", "@color/accent"),
					("min", 15f),
					("max", 120f),
					("value", new Func<float>(() => camera.FieldOfView)),
					("onChanged", new Action<float>(value => camera.FieldOfView = value))
				)
			);

		private static UiNode Empty()
			=> Ui.Element(
				"column",
				Ui.Props(("style", UiLayout.STATE_STYLE)),
				Ui.Image(LoadSprite("ui:icons/mode/photo.png"), Ui.Props(("style", UiLayout.STATE_ICON_STYLE))),
				Ui.Text(
					CameraText.Label("camera.state.no-camera"),
					Ui.Props(("style", UiLayout.STATE_LABEL_STYLE), ("color", "@color/text-strong"))
				),
				Ui.Button(
					CameraText.Label("camera.action.spawn"),
					Spawn,
					Ui.Props(
						("style", UiLayout.PRIMARY_STYLE),
						("ppu", "@number/ppu-sm"),
						("width", "auto"),
						("height", "@number/height-control")
					)
				)
			);

		private static Sprite LoadSprite(ResourceIdentifier path)
			=> Client.GetAsset<Sprite>(path);
	}
}
