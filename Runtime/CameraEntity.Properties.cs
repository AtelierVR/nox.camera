using System.Collections.Generic;
using Nox.CCK;
using Nox.CCK.Network;
using Nox.CCK.Utils;
using Nox.Entities;
using UnityEngine;
using UnityEngine.Events;

namespace Nox.Camera.Runtime {
	public sealed partial class CameraEntity {
		public const string MODE_PROPERTY = "camera.mode";

		public const string SHAPE_PROPERTY = "camera.shape";

		public const string RATIO_PROPERTY = "camera.ratio";

		public const string DELAY_PROPERTY = "camera.delay";

		public const string PARALLAX_PROPERTY = "camera.parallax";

		public const string FPS_PROPERTY = "camera.fps";

		public const string MASK_PROPERTY = "camera.mask";

		public const string RESOLUTION_PROPERTY = "camera.resolution";

		public const string FOV_PROPERTY = "camera.fov";

		public const string NEAR_PROPERTY = "camera.near";

		public const string FAR_PROPERTY = "camera.far";

		public const string ENABLED_PROPERTY = "camera.enabled";

		public const string PHYSICAL_PROPERTY = "camera.physical";

		public const string FOCAL_PROPERTY = "camera.focal";

		public const string SENSOR_PROPERTY = "camera.sensor";

		public const string LENSSHIFT_PROPERTY = "camera.lens-shift";

		public const string APERTURE_PROPERTY = "camera.aperture";

		public const string SHUTTER_PROPERTY = "camera.shutter";

		public const string ISO_PROPERTY = "camera.iso";

		public const string GATEFIT_PROPERTY = "camera.gate-fit";

		public const string FOCUS_PROPERTY = "camera.focus";

		public const string BARREL_PROPERTY = "camera.barrel-clipping";

		public const string ANAMORPHISM_PROPERTY = "camera.anamorphism";

		private readonly Dictionary<int, IProperty> _properties = new();

		private readonly UnityEvent<IProperty> _onProperty = new();

		private bool _declared;
		private byte _mode;
		private byte _shape;
		private float _ratio;
		private float _delay;
		private float _parallax;
		private Vector2 _resolution;
		private int _fps;
		private int _mask;
		private Vector2 _sensor;
		private Vector2 _lensShift;
		private float _fov;
		private float _near;
		private float _far;
		private float _focal;
		private float _aperture;
		private float _shutter;
		private float _focus;
		private float _barrel;
		private float _anamorphism;
		private byte _enabled;
		private byte _physical;
		private int _iso;
		private int _gateFit;

		public CameraCaptureMode Mode
			=> (CameraCaptureMode)_mode;

		public CameraPhotoShape Shape
			=> (CameraPhotoShape)_shape;

		public float Ratio
			=> _ratio;

		public Vector2 Resolution
			=> _resolution;

		private void Declare() {
			if (_declared)
				return;

			_declared = true;

			Track(new CameraProperty(MODE_PROPERTY, () => _mode));
			Track(new CameraProperty(SHAPE_PROPERTY, () => _shape));
			Track(new CameraProperty(RATIO_PROPERTY, () => _ratio));
			Track(new CameraProperty(DELAY_PROPERTY, () => _delay));
			Track(new CameraProperty(PARALLAX_PROPERTY, () => _parallax));
			Track(new CameraProperty(FPS_PROPERTY, () => _fps));
			Track(new CameraProperty(MASK_PROPERTY, () => _mask));
			Track(new CameraProperty(RESOLUTION_PROPERTY, () => _resolution));
			Track(new CameraProperty(FOV_PROPERTY, () => _fov));
			Track(new CameraProperty(NEAR_PROPERTY, () => _near));
			Track(new CameraProperty(FAR_PROPERTY, () => _far));
			Track(new CameraProperty(ENABLED_PROPERTY, () => _enabled));
			Track(new CameraProperty(PHYSICAL_PROPERTY, () => _physical));
			Track(new CameraProperty(FOCAL_PROPERTY, () => _focal));
			Track(new CameraProperty(SENSOR_PROPERTY, () => _sensor));
			Track(new CameraProperty(LENSSHIFT_PROPERTY, () => _lensShift));
			Track(new CameraProperty(APERTURE_PROPERTY, () => _aperture));
			Track(new CameraProperty(SHUTTER_PROPERTY, () => _shutter));
			Track(new CameraProperty(ISO_PROPERTY, () => _iso));
			Track(new CameraProperty(GATEFIT_PROPERTY, () => _gateFit));
			Track(new CameraProperty(FOCUS_PROPERTY, () => _focus));
			Track(new CameraProperty(BARREL_PROPERTY, () => _barrel));
			Track(new CameraProperty(ANAMORPHISM_PROPERTY, () => _anamorphism));

			_onProperty.AddListener(OnRemoteProperty);
			_onEvent.AddListener(OnEventReceived);

			Refresh();
			ApplyIndicator();
		}

		private void Refresh() {
			if (camera == null)
				return;

			var settings = camera.Settings;

			Set(ref _mode, (byte)CameraViewSettings.Mode, MODE_PROPERTY);
			Set(ref _shape, (byte)CameraViewSettings.Shape, SHAPE_PROPERTY);
			Set(ref _ratio, CameraViewSettings.PhotoRatio.Value, RATIO_PROPERTY);
			Set(ref _delay, CameraViewSettings.Delay, DELAY_PROPERTY);
			Set(ref _parallax, CameraViewSettings.Parallax, PARALLAX_PROPERTY);
			Set(ref _fps, CameraViewSettings.Fps, FPS_PROPERTY);
			Set(ref _mask, CameraViewSettings.Mask, MASK_PROPERTY);
			Set(ref _resolution, new Vector2(settings.width, settings.height), RESOLUTION_PROPERTY);
			Set(ref _fov, settings.fieldOfView, FOV_PROPERTY);
			Set(ref _near, settings.nearClipPlane, NEAR_PROPERTY);
			Set(ref _far, settings.farClipPlane, FAR_PROPERTY);
			Set(ref _enabled, (byte)(settings.rendererEnabled ? 1 : 0), ENABLED_PROPERTY);
			Set(ref _physical, (byte)(settings.usePhysicalProperties ? 1 : 0), PHYSICAL_PROPERTY);
			Set(ref _focal, settings.focalLength, FOCAL_PROPERTY);
			Set(ref _sensor, settings.sensorSize, SENSOR_PROPERTY);
			Set(ref _lensShift, settings.lensShift, LENSSHIFT_PROPERTY);
			Set(ref _aperture, settings.aperture, APERTURE_PROPERTY);
			Set(ref _shutter, settings.shutterSpeed, SHUTTER_PROPERTY);
			Set(ref _iso, settings.iso, ISO_PROPERTY);
			Set(ref _gateFit, settings.gateFit, GATEFIT_PROPERTY);
			Set(ref _focus, settings.focusDistance, FOCUS_PROPERTY);
			Set(ref _barrel, settings.barrelClipping, BARREL_PROPERTY);
			Set(ref _anamorphism, settings.anamorphism, ANAMORPHISM_PROPERTY);

			ApplyIndicator();
		}

		private void Set<T>(ref T field, T value, string name) {
			if (EqualityComparer<T>.Default.Equals(field, value))
				return;

			field = value;
			Push(name);
		}

		private void Track(IProperty property) {
			if (_properties.TryGetValue(property.Key, out var previous) && previous != null && !ReferenceEquals(previous, property))
				previous.OnUpdated.RemoveListener(RaiseProperty);

			_properties[property.Key] = property;
			property.OnUpdated.AddListener(RaiseProperty);
		}

		private UnityAction<IProperty> _raiseProperty;

		private UnityAction<IProperty> RaiseProperty
			=> _raiseProperty ??= _onProperty.Invoke;

		private void Push(string name) {
			if (_properties.TryGetValue(name.Hash(), out var property) && property != null)
				property.IsDirty = true;
		}

		private void OnRemoteProperty(IProperty property) {
			if (property?.Name == null)
				return;

			switch (property.Name) {
				case MODE_PROPERTY:
					_mode = property.Value.ToByte();
					ApplyIndicator();
					break;

				case SHAPE_PROPERTY:
					_shape = property.Value.ToByte();
					break;

				case RATIO_PROPERTY:
					_ratio = property.Value.ToFloat();
					break;

				case DELAY_PROPERTY:
					_delay = property.Value.ToFloat();
					break;

				case PARALLAX_PROPERTY:
					_parallax = property.Value.ToFloat();
					break;

				case FPS_PROPERTY:
					_fps = property.Value.ToInt();
					break;

				case MASK_PROPERTY:
					_mask = property.Value.ToInt();
					break;

				case RESOLUTION_PROPERTY:
					_resolution = property.Value.ToVector2();
					break;

				case FOV_PROPERTY:
					_fov = property.Value.ToFloat();
					break;

				case NEAR_PROPERTY:
					_near = property.Value.ToFloat();
					break;

				case FAR_PROPERTY:
					_far = property.Value.ToFloat();
					break;

				case ENABLED_PROPERTY:
					_enabled = property.Value.ToByte();
					break;

				case PHYSICAL_PROPERTY:
					_physical = property.Value.ToByte();
					break;

				case FOCAL_PROPERTY:
					_focal = property.Value.ToFloat();
					break;

				case SENSOR_PROPERTY:
					_sensor = property.Value.ToVector2();
					break;

				case LENSSHIFT_PROPERTY:
					_lensShift = property.Value.ToVector2();
					break;

				case APERTURE_PROPERTY:
					_aperture = property.Value.ToFloat();
					break;

				case SHUTTER_PROPERTY:
					_shutter = property.Value.ToFloat();
					break;

				case ISO_PROPERTY:
					_iso = property.Value.ToInt();
					break;

				case GATEFIT_PROPERTY:
					_gateFit = property.Value.ToInt();
					break;

				case FOCUS_PROPERTY:
					_focus = property.Value.ToFloat();
					break;

				case BARREL_PROPERTY:
					_barrel = property.Value.ToFloat();
					break;

				case ANAMORPHISM_PROPERTY:
					_anamorphism = property.Value.ToFloat();
					break;
			}

			if (property is CameraProperty cameraProperty)
				cameraProperty.ClearReceived();
		}

		private void OnEventReceived(long name, byte[] payload, uint senderId) {
			if (name == ShotEvent)
				_onShot.Invoke();
		}
	}
}
