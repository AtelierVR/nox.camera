using System.Collections.Generic;
using System.Threading;
using Nox.CCK.Camera;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;
using UnityEngine;

namespace Nox.Camera.Runtime {
	public sealed partial class CameraDocument : UiDocument {
		private const int PREVIEW_SIZE_MIN = 64;

		private const int PREVIEW_SIZE_MAX = 2048;

		private string _argumentId;

		private bool _subscribed;

		private CameraCaptureMode _mode;

		private ICamera _camera;

		private ICamera _bound;

		private UiNode _preview;

		private UiNode _flashNode;

		private CancellationTokenSource _capture;

		private CancellationTokenSource _flashAnim;

		private bool _counting;

		private bool _shutterHover;

		private bool _shutterPress;

		private float _flashAlpha;

		private float _remaining;

		internal CameraDocument(IContext context) : base(context) { }

		public static string GetStaticKey()
			=> CameraPages.Camera;

		internal static IDocument Create(IContext context)
			=> context?.Path == GetStaticKey()
				? new CameraDocument(context).Build()
				: null;

		public override string Path
			=> GetStaticKey();

		public override string Title
			=> CameraText.Label("camera.page.title");

		public override UiNode Render(IContext context) {
			UsePicked();

			CameraSounds.Preload();
			Subscribe();
			ApplyArguments(context);

			_camera = Resolve();
			Bind(_camera);

			return Ui.Styled(CameraStyles.Sheet, UiLayout.Card(1f, Surface()));
		}

		public override void Dispose() {
			Unsubscribe();
			Unbind();

			_capture?.Cancel();
			_capture?.Dispose();
			_capture = null;

			_flashAnim?.Cancel();
			_flashAnim?.Dispose();
			_flashAnim = null;
		}

		private void Subscribe() {
			if (_subscribed)
				return;

			_subscribed = true;

			_mode = CameraViewSettings.Mode;

			PortableCameraSpawner.OnChanged.AddListener(OnChanged);
			PortableCameraSpawner.OnCurrentChanged.AddListener(OnCurrentChanged);
			CameraViewSettings.OnChanged.AddListener(OnViewChanged);
			CameraFilterRegistry.OnChanged.AddListener(OnViewChanged);
		}

		private void Unsubscribe() {
			if (!_subscribed)
				return;

			_subscribed = false;

			PortableCameraSpawner.OnChanged.RemoveListener(OnChanged);
			PortableCameraSpawner.OnCurrentChanged.RemoveListener(OnCurrentChanged);
			CameraViewSettings.OnChanged.RemoveListener(OnViewChanged);
			CameraFilterRegistry.OnChanged.RemoveListener(OnViewChanged);
		}

		private void Bind(ICamera camera) {
			if (ReferenceEquals(camera, _bound))
				return;

			Unbind();

			_bound = camera;

			if (camera == null)
				return;

			camera.TextureChanged.AddListener(OnTextureChanged);

			if (camera is ICameraDetails details)
				details.OnDetailsChanged.AddListener(OnDetailsChanged);

			if (camera is PortableCamera portable)
				portable.AcquirePreview();
			else
				camera.TextureRendered.AddListener(OnCameraRendered);

			if (camera.Camera != null) {
				CameraViewSettings.SeedMask(camera.Camera.cullingMask);
				ApplyView(camera);
			}
		}

		private void Unbind() {
			if (_bound == null)
				return;

			_bound.TextureChanged.RemoveListener(OnTextureChanged);

			if (_bound is ICameraDetails details)
				details.OnDetailsChanged.RemoveListener(OnDetailsChanged);

			if (_bound is PortableCamera portable)
				portable.ReleasePreview();
			else
				_bound.TextureRendered.RemoveListener(OnCameraRendered);

			_bound = null;
		}

		private void OnTextureChanged(RenderTexture texture)
			=> RefreshPreview();

		private void OnCameraRendered(RenderTexture texture)
			=> CameraEffects.Apply(_camera, texture);

		private void ApplyArguments(IContext context) {
			var id = context.Get<string>("id");

			if (string.IsNullOrEmpty(id) || id == _argumentId)
				return;

			_argumentId = id;

			PickCamera(null);
			PortableCameraSpawner.SetCurrent(id);
		}

		private ICamera[] Cameras {
			get {
				var cameras = new List<ICamera>(PortableCameraSpawner.Count + 1);

				if (MenuCamera is { } menu)
					cameras.Add(menu);

				foreach (var camera in PortableCameraSpawner.All)
					if (camera != null)
						cameras.Add(camera);

				return cameras.ToArray();
			}
		}

		private ICameraMenu MenuCamera
			=> Context?.Tab?.Menu?.Provider as ICameraMenu;

		private ICamera Resolve() {
			if (_picked == MENU_CAMERA_KEY && MenuCamera is { } picked)
				return picked;

			var cameras = Cameras;
			var current = PortableCameraSpawner.CurrentId;

			foreach (var camera in cameras)
				if (camera is PortableCamera && camera.Id == current)
					return camera;

			foreach (var camera in cameras)
				if (camera is PortableCamera)
					return camera;

			return cameras.Length > 0 ? cameras[0] : null;
		}

		private void OnChanged(bool _)
			=> Invalidate();

		private void OnCurrentChanged(string _)
			=> Invalidate();

		private void OnDetailsChanged(ICameraDetails _)
			=> RefreshOverlay();

		private void OnViewChanged() {
			StopModeTake();
			ApplyView(_camera);
			RefreshOverlay();
		}

		/// <summary>
		/// A take belongs to the mode it was started in: switching to another mode stops it.
		/// </summary>
		private void StopModeTake() {
			var mode = CameraViewSettings.Mode;

			if (_mode == mode)
				return;

			_mode = mode;

			if (_camera != null && CameraRecord.IsRecording(_camera.Id))
				CameraRecord.Stop(_camera.Id);
		}
	}
}
