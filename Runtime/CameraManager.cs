using System.Collections.Generic;
using System.Linq;
using Nox.CCK.Camera;
using Nox.CCK.Utils;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.Camera.Runtime {
	public static class CameraManager {
		public static readonly List<ICamera> Cameras = new();

		public static readonly UnityEvent<ICamera> OnRegistered = new();

		public static readonly UnityEvent<ICamera> OnUnRegistered = new();

		public static void Listen() {
			CameraRegister.OnRegister.AddListener(Register);
			CameraRegister.OnUnRegister.AddListener(UnRegister);
			SceneManager.sceneUnloaded += OnSceneUnloaded;
		}

		public static void UnListen() {
			CameraRegister.OnRegister.RemoveListener(Register);
			CameraRegister.OnUnRegister.RemoveListener(UnRegister);
			SceneManager.sceneUnloaded -= OnSceneUnloaded;

			for (var i = 0; i < SceneManager.sceneCount; i++)
				OnSceneUnloaded(SceneManager.GetSceneAt(i));
		}

		private static GameObject GameObjectOf(ICamera camera)
			=> camera is Component component ? component.gameObject : null;

		private static void OnSceneUnloaded(Scene scene) {
			foreach (var camera in Cameras.ToArray()) {
				var source = GameObjectOf(camera);

				if (source == null || source.scene == scene)
					UnRegister(camera);
			}
		}

		private static void Register(ICamera camera) {
			if (camera == null || Cameras.Contains(camera))
				return;

			Cameras.Add(camera);
			Logger.LogDebug($"Registered camera {camera.Id}");
			Main.CoreAPI?.EventAPI?.Emit("camera_registered", camera);
			OnRegistered.Invoke(camera);
		}

		private static void UnRegister(ICamera camera) {
			if (camera == null || !Cameras.Contains(camera))
				return;

			Cameras.Remove(camera);
			Logger.LogDebug($"Unregistered camera {camera.Id}");
			Main.CoreAPI?.EventAPI?.Emit("camera_unregistered", camera);
			OnUnRegistered.Invoke(camera);
		}

		public static IEnumerable<ICamera> ActiveCameras
			=> Cameras.Where(camera => camera != null
				&& (camera is not Component component || component.gameObject.activeInHierarchy));
	}
}
