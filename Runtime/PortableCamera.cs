using Nox.CCK.Interactions;
using Nox.CCK.Language;
using Nox.CCK.Sources;
using UnityEngine;
using UnityEngine.Events;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.Camera.Runtime {
	[AddComponentMenu("Nox/Camera/Portable Camera")]
	[DisallowMultipleComponent]
	[RequireComponent(typeof(Rigidbody))]
	public class PortableCamera : GrabbableBase, ICameraDetails, ICameraLens {
		[SerializeField] private string cameraId = PortableCameraSpawner.DefaultId;

		[SerializeField] private UnityEngine.Camera view;

		private readonly CameraSource _source = new();

		private readonly UnityEvent<bool> _enabledChanged = new();

		private readonly UnityEvent<ICameraDetails> _detailsChanged = new();

		private CameraSettings _settings = new();

		private Material _previewMaterial;

		private MeshRenderer _previewRenderer;

		private int _previews;

		private Vector2Int? _previewSize;

		private float _nextFrame;

		public string Id
			=> cameraId;

		public Language Name
			=> CameraText.Text("camera.name", cameraId);

		public ResourceTextureSource Icon
			=> "ui:icons/mode/spatial.png";

		public UnityEngine.Camera Camera
			=> view;

		public UnityEngine.Camera View
			=> view;

		public RenderTexture Texture
			=> _source.Texture;

		public bool Enabled {
			get => _settings.rendererEnabled;
			set => SetRendererEnabled(value);
		}

		public UnityEvent<RenderTexture> TextureChanged
			=> _source.TextureChanged;

		public UnityEvent<RenderTexture> TextureRendered
			=> _source.Rendered;

		public UnityEvent<bool> EnabledChanged
			=> _enabledChanged;

		public UnityEvent<ICameraDetails> OnDetailsChanged
			=> _detailsChanged;

		public CameraSettings Settings
			=> _settings;

		public float FieldOfView {
			get => _settings.fieldOfView;
			set => SetFieldOfView(value);
		}

		public bool Physical {
			get => _settings.usePhysicalProperties;
			set => ApplyPhysical(usePhysical: value);
		}

		public float Iso {
			get => _settings.iso;
			set => ApplyPhysical(iso: Mathf.RoundToInt(value));
		}

		public float Aperture {
			get => _settings.aperture;
			set => ApplyPhysical(aperture: value);
		}

		public float Shutter {
			get => _settings.shutterSpeed;
			set => ApplyPhysical(shutterSpeed: value);
		}

		public float Focus {
			get => _settings.focusDistance;
			set => ApplyPhysical(focusDistance: value);
		}

		public float Focal {
			get => _settings.focalLength;
			set => ApplyPhysical(focalLength: value);
		}

		public float Near {
			get => _settings.nearClipPlane;
			set => SetClip(value, null);
		}

		public float Far {
			get => _settings.farClipPlane;
			set => SetClip(null, value);
		}

		public float SensorWidth {
			get => _settings.sensorSize.x;
			set => ApplyPhysical(sensorWidth: value);
		}

		public float SensorHeight {
			get => _settings.sensorSize.y;
			set => ApplyPhysical(sensorHeight: value);
		}

		protected override bool KeepBodyDynamic
			=> false;

		protected override void Awake() {
			base.Awake();

			if (view == null)
				view = GetComponentInChildren<UnityEngine.Camera>(true);

			OnReleasedEvent.AddListener(OnReleased);
			OnGrabbedEvent.AddListener(OnGrabbed);

			EnsurePreview();

			FreezeBody();
		}

		private void OnDestroy() {
			OnReleasedEvent.RemoveListener(OnReleased);
			OnGrabbedEvent.RemoveListener(OnGrabbed);

			_source.Release();

			if (_settings.streamEnabled)
				CameraRecord.Stop(cameraId);
		}

		public void Initialize(string id, CameraSettings settings) {
			cameraId  = string.IsNullOrWhiteSpace(id) ? PortableCameraSpawner.DefaultId : id.Trim();
			_settings = settings?.Clone() ?? new CameraSettings();

			_settings.id = cameraId;

			Apply();
		}

		public void Apply() {
			if (view == null)
				return;

			view.usePhysicalProperties = _settings.usePhysicalProperties;
			view.focalLength           = _settings.focalLength;
			view.sensorSize            = _settings.sensorSize;
			view.lensShift             = _settings.lensShift;
			view.aperture              = _settings.aperture;
			view.shutterSpeed          = _settings.shutterSpeed;
			view.iso                   = _settings.iso;
			view.gateFit               = (UnityEngine.Camera.GateFitMode)_settings.gateFit;
			view.focusDistance         = _settings.focusDistance;
			view.barrelClipping        = _settings.barrelClipping;
			view.anamorphism           = _settings.anamorphism;

			if (!_settings.usePhysicalProperties)
				view.fieldOfView = _settings.fieldOfView;

			view.nearClipPlane = _settings.nearClipPlane;
			view.farClipPlane  = _settings.farClipPlane;
			view.enabled       = _settings.rendererEnabled;

			if (_settings.streamEnabled && !CameraRecord.IsRecording(cameraId))
				Publish();
		}

		public void ApplyPhysical(
			bool? usePhysical = null,
			float? focalLength = null,
			float? sensorWidth = null,
			float? sensorHeight = null,
			float? lensShiftX = null,
			float? lensShiftY = null,
			float? aperture = null,
			float? shutterSpeed = null,
			int? iso = null,
			int? gateFit = null,
			float? focusDistance = null,
			float? barrelClipping = null,
			float? anamorphism = null
		) {
			if (usePhysical.HasValue)
				_settings.usePhysicalProperties = usePhysical.Value;

			if (focalLength is > 0)
				_settings.focalLength = Mathf.Clamp(focalLength.Value, 1f, 1000f);

			if (sensorWidth is > 0)
				_settings.sensorSize.x = Mathf.Clamp(sensorWidth.Value, 0.1f, 1000f);

			if (sensorHeight is > 0)
				_settings.sensorSize.y = Mathf.Clamp(sensorHeight.Value, 0.1f, 1000f);

			if (lensShiftX.HasValue)
				_settings.lensShift.x = lensShiftX.Value;

			if (lensShiftY.HasValue)
				_settings.lensShift.y = lensShiftY.Value;

			if (aperture is > 0)
				_settings.aperture = Mathf.Clamp(aperture.Value, 0.1f, 64f);

			if (shutterSpeed is > 0)
				_settings.shutterSpeed = Mathf.Clamp(shutterSpeed.Value, 0.0001f, 10f);

			if (iso is > 0)
				_settings.iso = Mathf.Clamp(iso.Value, 1, 102400);

			if (gateFit.HasValue)
				_settings.gateFit = Mathf.Clamp(gateFit.Value, 0, 4);

			if (focusDistance is > 0)
				_settings.focusDistance = Mathf.Max(0.1f, focusDistance.Value);

			if (barrelClipping.HasValue)
				_settings.barrelClipping = Mathf.Clamp01(barrelClipping.Value);

			if (anamorphism is > 0)
				_settings.anamorphism = Mathf.Clamp(anamorphism.Value, 0.1f, 4f);

			Apply();
		}

		public void SetRendererEnabled(bool enabled) {
			if (_settings.rendererEnabled == enabled)
				return;

			_settings.rendererEnabled = enabled;

			if (view != null)
				view.enabled = enabled;

			_enabledChanged.Invoke(enabled);
		}

		public void SetFieldOfView(float fieldOfView) {
			_settings.fieldOfView = Mathf.Clamp(fieldOfView, 1f, 179f);

			if (view != null && !_settings.usePhysicalProperties)
				view.fieldOfView = _settings.fieldOfView;
		}

		public void SetClip(float? near, float? far) {
			if (near is > 0f)
				_settings.nearClipPlane = near.Value;

			if (far is > 0f)
				_settings.farClipPlane = far.Value;

			Apply();
		}

		public void SetResolution(int width, int height) {
			_settings.width  = Mathf.Max(1, width);
			_settings.height = Mathf.Max(1, height);
		}

		public void SetStream(bool enabled, string url = null) {
			_settings.streamEnabled = enabled;
			_settings.streamUrl     = string.IsNullOrWhiteSpace(url)
				? null
				: url.Trim();

			if (!enabled) {
				CameraRecord.Stop(cameraId);

				return;
			}

			Publish();
		}

		public void AcquirePreview()
			=> _previews++;

		public void ReleasePreview() {
			_previews    = Mathf.Max(0, _previews - 1);
			_previewSize = null;
		}

		public void SetPreviewSize(int width, int height) {
			var size = new Vector2Int(Mathf.Max(1, width), Mathf.Max(1, height));

			if (_previewSize.HasValue && _previewSize.Value == size)
				return;

			_previewSize = size;
		}

		public Texture2D Capture(int? width = null, int? height = null) {
			if (view == null)
				return null;

			var w = width is > 0 ? width.Value : _settings.width;
			var h = height is > 0 ? height.Value : _settings.height;

			var previousActive  = RenderTexture.active;
			var previousTarget  = view.targetTexture;
			var previousEnabled = view.enabled;
			var target = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);

			try {
				view.enabled       = true;
				view.targetTexture = target;
				view.Render();

				CameraEffects.Apply(this, target);

				RenderTexture.active = target;

				var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
				texture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
				texture.Apply();

				return texture;
			} finally {
				view.targetTexture   = previousTarget;
				view.enabled         = previousEnabled;
				RenderTexture.active = previousActive;
				RenderTexture.ReleaseTemporary(target);
			}
		}

		private string StreamName
			=> string.IsNullOrWhiteSpace(_settings.streamUrl)
				? cameraId
				: _settings.streamUrl;

		/// <summary>
		/// Sends the camera picture somewhere: the take publishes the frames it renders to the stream URL of this
		/// camera (its id by default, <c>spout://0</c> on Windows), which the backend opens like any other destination.
		/// </summary>
		private void Publish() {
			if (CameraRecord.IsRecording(cameraId))
				return;

			var url = _settings.streamUrl;

			if (string.IsNullOrWhiteSpace(url))
				url = CameraRecord.Stream + StreamName;
			else if (!url.Contains("://", System.StringComparison.Ordinal))
				url = CameraRecord.Stream + url.Trim();

			if (CameraRecord.Start(this, url))
				return;

			Logger.LogWarning(
				$"Camera '{cameraId}': the picture could not be sent to '{url}'.",
				tag: nameof(PortableCamera)
			);
		}

		private Vector2Int SourceSize {
			get {
				var size = _settings.streamEnabled
					? new Vector2Int(_settings.width, _settings.height)
					: _previewSize ?? new Vector2Int(_settings.width, _settings.height);

				return CameraViewSettings.Mode == CameraCaptureMode.Photo
					? size
					: CameraPhoto.OutputSize(size);
			}
		}

		private void LateUpdate()
			=> RenderFrame();

		private void RenderFrame() {
			if (view == null)
				return;

			var visible   = _settings.rendererEnabled;
			var previewed = _previews > 0;
			var recording = CameraRecord.IsRecording(cameraId);

			if (!visible && !previewed && !recording)
				return;

			var rate = CameraViewSettings.Fps;

			if (rate > 0) {
				var now = Time.unscaledTime;

				if (now < _nextFrame)
					return;

				_nextFrame = now + 1f / rate;
			}

			var size = SourceSize;

			_source.Ensure(size.x, size.y);
			_source.Render(this);

			if (_previewMaterial != null && _settings.rendererEnabled)
				_previewMaterial.mainTexture = _source.Texture;
		}

		private void EnsurePreview() {
			if (_previewRenderer != null)
				return;

			var existing = transform.Find("Preview");
			var quad = existing != null
				? existing.gameObject
				: GameObject.CreatePrimitive(PrimitiveType.Quad);

			if (existing == null) {
				quad.name  = "Preview";
				quad.layer = gameObject.layer;
				quad.transform.SetParent(transform, false);
				quad.transform.localPosition = new Vector3(0f, 0f, -0.026f);
				quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
				quad.transform.localScale    = new Vector3(1f, 0.6f, 1f);
			}

			if (quad.GetComponent<Collider>() == null)
				quad.AddComponent<BoxCollider>();

			_previewRenderer = quad.GetComponent<MeshRenderer>();

			var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
			if (shader != null) {
				_previewMaterial = new Material(shader) { name = $"NoxPreview_{cameraId}" };
				_previewRenderer.material = _previewMaterial;
			}

			var button = quad.GetComponent<CameraPreviewButton>() ?? quad.AddComponent<CameraPreviewButton>();
			button.Camera = this;
		}

		private void OnGrabbed(GrabbableBase camera, GrabberBase grabber)
			=> PortableCameraSpawner.SetCurrent(cameraId);

		private void FreezeBody() {
			var body = Body;
			if (body == null)
				return;

			if (!body.isKinematic) {
				body.linearVelocity  = Vector3.zero;
				body.angularVelocity = Vector3.zero;
			}

			body.useGravity  = false;
			body.isKinematic = true;
		}

		private void OnReleased(GrabbableBase camera, GrabberBase grabber)
			=> FreezeBody();
	}
}
