using System.Collections.Generic;
using Nox.CCK.Mods.Assets;
using Nox.CCK.Utils;
using Nox.Interactions;
using UnityEngine;
using UnityEngine.Events;

namespace Nox.Camera.Runtime {
	public static class PortableCameraSpawner {
		public const string DefaultId = "0";

		private const string LocalPrefab  = "prefabs/local.prefab";
		private const string RemotePrefab = "prefabs/remote.prefab";

		private const float Distance = 1.1f;

		private static readonly Dictionary<string, PortableCamera> Cameras = new();

		public static readonly UnityEvent<bool> OnChanged = new();

		public static readonly UnityEvent<string> OnCurrentChanged = new();

		private static string _currentId = DefaultId;

		public static string CurrentId
			=> _currentId;

		public static PortableCamera Current
			=> TryGet(_currentId, out var camera) ? camera : null;

		public static IReadOnlyCollection<PortableCamera> All
			=> Cameras.Values;

		public static int Count
			=> Cameras.Count;

		public static bool TryGet(string id, out PortableCamera camera) {
			camera = null;

			var wanted = string.IsNullOrWhiteSpace(id) ? DefaultId : id.Trim();

			return Cameras.TryGetValue(wanted, out camera) && camera != null;
		}

		public static PortableCamera Spawn(string id = DefaultId, CameraSettings settings = null) {
			if (!Application.isPlaying)
				return null;

			var wanted = string.IsNullOrWhiteSpace(id) ? DefaultId : id.Trim();

			if (Cameras.TryGetValue(wanted, out var existing) && existing != null) {
				if (settings != null)
					existing.Initialize(wanted, settings);

				Place(existing.transform);
				return existing;
			}

			var camera = Create(wanted);
			if (camera == null)
				return null;

			camera.Initialize(wanted, settings);
			Place(camera.transform);

			Cameras[wanted] = camera;
			OnChanged.Invoke(true);

			if (Current == null)
				SetCurrent(wanted);

			return camera;
		}

		public static bool Despawn(string id = DefaultId) {
			var wanted = string.IsNullOrWhiteSpace(id) ? DefaultId : id.Trim();

			if (!Cameras.TryGetValue(wanted, out var camera))
				return false;

			Cameras.Remove(wanted);

			if (camera != null)
				camera.gameObject.Destroy();

			OnChanged.Invoke(false);

			if (_currentId == wanted)
				SetCurrent(NextId());

			return true;
		}

		public static int DespawnAll() {
			var ids = new List<string>(Cameras.Keys);

			var removed = 0;
			foreach (var id in ids)
				if (Despawn(id))
					removed++;

			return removed;
		}

		public static PortableCamera SetCurrent(string id) {
			var wanted = string.IsNullOrWhiteSpace(id) ? DefaultId : id.Trim();

			if (!Cameras.TryGetValue(wanted, out var camera) || camera == null)
				return null;

			if (_currentId != wanted) {
				_currentId = wanted;
				OnCurrentChanged.Invoke(wanted);
			}

			return camera;
		}

		public static string NextId() {
			var index = 0;

			while (Cameras.ContainsKey(index.ToString()))
				index++;

			return index.ToString();
		}

		public static PortableCamera Toggle(string id = DefaultId) {
			if (TryGet(id, out _)) {
				Despawn(id);
				return null;
			}

			return Spawn(id);
		}

		private static IAssetAPI AssetAPI
			=> Main.CoreAPI?.AssetAPI ?? Client.API?.AssetAPI;

		public static GameObject SpawnRemote(string id, Vector3 position, Quaternion rotation) {
			if (!Application.isPlaying)
				return null;

			var prefab = AssetAPI?.GetAsset<GameObject>(RemotePrefab);
			if (!prefab)
				return null;

			var instance = prefab.Instantiate();
			instance.name = $"[PortableCameraRemote_{id}]";
			instance.transform.SetPositionAndRotation(position, rotation);

			return instance;
		}

		private static PortableCamera Create(string id) {
			var prefab = AssetAPI?.GetAsset<GameObject>(LocalPrefab);

			if (prefab) {
				var instance = prefab.Instantiate();
				var camera   = instance.GetComponent<PortableCamera>();

				if (camera != null) {
					instance.name = $"[PortableCamera_{id}]";
					instance.DontDestroyOnLoad();
					return camera;
				}

				instance.Destroy();
			}

			return CreateProcedural(id);
		}

		private static PortableCamera CreateProcedural(string id) {
			var root = new GameObject($"[PortableCamera_{id}]");

			var layer = InteractionConstants.GrabbableLayer;
			if (layer >= 0)
				root.layer = layer;

			var body = root.AddComponent<Rigidbody>();
			body.useGravity = false;
			body.mass       = 1f;

			var collider = root.AddComponent<BoxCollider>();
			collider.size = new Vector3(1f, 0.6f, 0.05f);

			var viewObject = new GameObject("View");
			viewObject.transform.SetParent(root.transform, false);

			var view = viewObject.AddComponent<UnityEngine.Camera>();
			view.fieldOfView   = 60f;
			view.nearClipPlane = 0.05f;
			view.farClipPlane  = 1000f;

			var camera = root.AddComponent<PortableCamera>();

			root.DontDestroyOnLoad();

			return camera;
		}

		private static void Place(Transform panel) {
			var view = View;
			if (view == null || panel == null)
				return;

			var forward = view.forward;
			forward.y = 0f;

			if (forward.sqrMagnitude < 1e-6f)
				forward = Vector3.Cross(view.right, Vector3.up);

			forward.Normalize();

			panel.SetPositionAndRotation(
				view.position + forward * Distance,
				Quaternion.LookRotation(forward, Vector3.up)
			);
		}

		private static Transform View {
			get {
				var watched = CameraChop.WatchedCamera;
				if (watched is { Length: > 0 } && watched[0] != null)
					return watched[0].transform;

				return UnityEngine.Camera.main ? UnityEngine.Camera.main.transform : null;
			}
		}
	}
}
