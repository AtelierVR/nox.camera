using System;
using System.Collections.Generic;
using Nox.CCK.Utils;
using UnityEngine;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.Camera.Runtime {
	internal enum CameraEffect {
		None,
		Invert,
		Horizontal,
		Vertical,
		Grayscale,
		Sepia,
		Contrast,
		Saturation,
		Vignette,
		VignetteShape,
		Pixelate,
		Tint,
		TintTone
	}

	internal static class CameraEffects {
		private const string SHADER = "shaders/effects.shader";

		private static readonly Color WARM = new(1.15f, 1f, 0.82f, 1f);

		private static readonly Color COOL = new(0.82f, 0.95f, 1.2f, 1f);

		private static readonly Dictionary<string, Dictionary<CameraEffect, float>> _values = new(StringComparer.OrdinalIgnoreCase);

		public static void SetValue(string cameraId, CameraEffect effect, float value) {
			if (string.IsNullOrEmpty(cameraId) || effect == CameraEffect.None)
				return;

			if (!_values.TryGetValue(cameraId, out var state))
				_values[cameraId] = state = new Dictionary<CameraEffect, float>();

			state[effect] = value;
		}

		public static void Apply(ICamera camera, RenderTexture target) {
			if (target == null || camera == null || string.IsNullOrEmpty(camera.Id))
				return;

			if (!_values.TryGetValue(camera.Id, out var state) || Neutral(state))
				return;

			var material = Material;

			if (material == null)
				return;

			material.SetVector("_Flip", new Vector4(
				state.GetValueOrDefault(CameraEffect.Horizontal) > 0.5f ? -1f : 1f,
				state.GetValueOrDefault(CameraEffect.Vertical) > 0.5f ? -1f : 1f,
				0f,
				0f
			));
			material.SetFloat("_Invert", state.GetValueOrDefault(CameraEffect.Invert));
			material.SetFloat("_Grayscale", state.GetValueOrDefault(CameraEffect.Grayscale));
			material.SetFloat("_Sepia", state.GetValueOrDefault(CameraEffect.Sepia));
			material.SetFloat("_Contrast", state.GetValueOrDefault(CameraEffect.Contrast, 1f));
			material.SetFloat("_Saturation", state.GetValueOrDefault(CameraEffect.Saturation, 1f));
			material.SetFloat("_Vignette", state.GetValueOrDefault(CameraEffect.Vignette));
			material.SetFloat("_VignetteShape", state.GetValueOrDefault(CameraEffect.VignetteShape));
			material.SetFloat("_Pixelate", Mathf.Max(1f, state.GetValueOrDefault(CameraEffect.Pixelate, 1f)));

			var palette = Color.Lerp(WARM, COOL, state.GetValueOrDefault(CameraEffect.TintTone));

			material.SetColor("_Tint", Color.Lerp(Color.white, palette, state.GetValueOrDefault(CameraEffect.Tint)));

			var temporary = RenderTexture.GetTemporary(target.width, target.height, 0, target.format);

			try {
				Graphics.Blit(target, temporary, material);
				Graphics.Blit(temporary, target);
			} finally {
				RenderTexture.ReleaseTemporary(temporary);
			}
		}

		public static void Reset()
			=> _values.Clear();

		public static void Release() {
			if (_material != null) {
				_material.Destroy();
				_material = null;
			}

			Reset();
		}

		/// <summary>Nothing left to draw once every channel sits on its neutral value.</summary>
		private static bool Neutral(Dictionary<CameraEffect, float> state)
			=> state.GetValueOrDefault(CameraEffect.Invert) <= 0f
			   && state.GetValueOrDefault(CameraEffect.Grayscale) <= 0f
			   && state.GetValueOrDefault(CameraEffect.Sepia) <= 0f
			   && Mathf.Approximately(state.GetValueOrDefault(CameraEffect.Contrast, 1f), 1f)
			   && Mathf.Approximately(state.GetValueOrDefault(CameraEffect.Saturation, 1f), 1f)
			   && state.GetValueOrDefault(CameraEffect.Vignette) <= 0f
			   && state.GetValueOrDefault(CameraEffect.Pixelate, 1f) <= 1f
			   && state.GetValueOrDefault(CameraEffect.Tint) <= 0f
			   && state.GetValueOrDefault(CameraEffect.Horizontal) <= 0f
			   && state.GetValueOrDefault(CameraEffect.Vertical) <= 0f;

		private static Material _material;

		private static Material Material {
			get {
				if (_material != null)
					return _material;

				var shader = Client.GetAsset<Shader>(SHADER);

				if (shader == null) {
					Logger.LogWarning($"Camera effect shader '{SHADER}' is missing", tag: nameof(CameraEffects));
					return null;
				}

				_material = new Material(shader) {
					name = "NoxCameraEffects"
				};

				return _material;
			}
		}
	}
}
