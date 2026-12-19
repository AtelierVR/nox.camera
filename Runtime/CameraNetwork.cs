using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Nox.CCK.Mods.Events;
using Nox.CCK.Utils;
using Nox.Entities;
using Nox.Players;
using Nox.Sessions;
using UnityEngine;

namespace Nox.Camera.Runtime {
	public static class CameraNetwork {
		public const byte CAMERA_FLAG = 1;

		private const string REMOTE_PREFAB = "prefabs/remote.prefab";

		private const float REQUEST_INTERVAL = 2f;

		private static readonly long RequestEvent = Hash.CRC64("nox.camera.request");

		private static readonly List<CameraEntity> Entities = new();

		private static readonly Dictionary<uint, float> RequestedAt = new();

		private static ISessionAPI _api;
		private static ISession _session;
		private static INetworkSession _network;
		private static ISessionSpawner _spawner;
		private static uint _spawnSubscription;
		private static bool _listening;

		public static void Initialize() {
			if (_listening)
				return;

			_listening        = true;
			_spawnSubscription = Main.CoreAPI.EventAPI.Subscribe(IEntitySpawn.EventName, OnEntitySpawnRequested).UID;
			_api              = SessionAPI;

			if (_api != null)
				_api.OnCurrentChanged.AddListener(OnCurrentChanged);

			Bind();
		}

		public static void Dispose() {
			if (!_listening)
				return;

			_listening = false;

			Main.CoreAPI?.EventAPI?.Unsubscribe(_spawnSubscription);

			if (_api != null)
				_api.OnCurrentChanged.RemoveListener(OnCurrentChanged);

			Unbind();

			_api = null;
			Entities.Clear();
			RequestedAt.Clear();
		}

		private static ISessionAPI SessionAPI
			=> Main.CoreAPI?.ModAPI?.GetMod("sessions")?.GetInstance<ISessionAPI>();

		public static void Bind() {
			if (_api == null) {
				_api = SessionAPI;
				_api?.OnCurrentChanged.AddListener(OnCurrentChanged);
			}

			if (_api == null || !_api.TryGet(_api.Current, out var session))
				return;

			if (ReferenceEquals(session, _session))
				return;

			Attach(session);
		}

		private static void OnCurrentChanged(ISession current, ISession previous)
			=> Attach(current);

		private static void Attach(ISession session) {
			Unbind();

			_session = session;
			_network = session as INetworkSession;
			_spawner = session as ISessionSpawner;

			if (_session == null)
				return;

			_session.OnPlayerLeft.AddListener(OnPlayerLeft);
			_session.OnEntityUnregistered.AddListener(OnEntityUnregistered);

			_network?.OnEventReceived.AddListener(OnEventReceived);

			foreach (var entity in Entities)
				entity.Setup(_session);
		}

		private static void Unbind() {
			if (_session != null) {
				_session.OnPlayerLeft.RemoveListener(OnPlayerLeft);
				_session.OnEntityUnregistered.RemoveListener(OnEntityUnregistered);
			}

			_network?.OnEventReceived.RemoveListener(OnEventReceived);

			_session = null;
			_network = null;
			_spawner = null;
		}

		public static void Register(CameraEntity entity) {
			if (entity == null || Entities.Contains(entity))
				return;

			Entities.Add(entity);

			if (_session != null)
				entity.Setup(_session);
		}

		public static void Unregister(CameraEntity entity) {
			if (entity == null)
				return;

			Entities.Remove(entity);
		}

		public static void RequestCreate(CameraEntity entity) {
			if (entity == null || _session == null || _spawner == null || entity.Id != 0)
				return;

			var type = entity.Type;
			if (type == 0)
				return;

			var now = Time.unscaledTime;
			if (RequestedAt.TryGetValue(type, out var last) && now - last < REQUEST_INTERVAL)
				return;

			RequestedAt[type] = now;

			if (_session.MasterPlayer is { IsLocal: true }) {
				Create(type).Forget();
				return;
			}

			_network?.EmitEvent(RequestEvent, BitConverter.GetBytes(type)).Forget();
		}

		private static async UniTaskVoid Create(uint type) {
			var spawner = _spawner;
			if (spawner == null)
				return;

			await spawner.CreateEntity(type, CAMERA_FLAG);
		}

		private static void OnEventReceived(long name, byte[] payload, IPlayer sender) {
			if (name != RequestEvent || _session?.MasterPlayer is not { IsLocal: true })
				return;

			if (payload == null || payload.Length < 4)
				return;

			CreateFor(BitConverter.ToUInt32(payload, 0), sender?.Id ?? 0).Forget();
		}

		private static async UniTaskVoid CreateFor(uint type, uint ownerId) {
			var spawner = _spawner;
			if (spawner == null)
				return;

			var entity = await spawner.CreateEntity(type, CAMERA_FLAG);
			if (entity == null)
				return;

			if (ownerId != 0 && _session is ISessionOwnership ownership)
				await ownership.ChangeOwnership(entity.Id, ownerId);
		}

		private static void OnEntitySpawnRequested(EventData context) {
			if (!context.TryGet(1, out IEntitySpawn spawn) || spawn == null || spawn.Answered)
				return;

			if (spawn.Flags != CAMERA_FLAG)
				return;

			var entity = Find(spawn.Type) ?? CreateRemote(spawn.Type);
			if (entity == null)
				return;

			entity.Id = spawn.Id;
			spawn.Callback(entity);
		}

		private static CameraEntity Find(uint type) {
			for (var i = 0; i < Entities.Count; i++) {
				var entity = Entities[i];

				if (entity != null && !entity.Remote && entity.Type == type)
					return entity;
			}

			return null;
		}

		private static CameraEntity CreateRemote(uint type) {
			var prefab = Main.CoreAPI?.AssetAPI?.GetAsset<GameObject>(REMOTE_PREFAB);
			if (!prefab)
				return null;

			var instance = prefab.Instantiate();
			var entity   = instance.GetComponent<CameraEntity>();

			if (entity == null) {
				instance.Destroy();
				return null;
			}

			instance.name = $"[PortableCameraRemote_{type}]";
			entity.MarkRemote(type);
			return entity;
		}

		private static void OnPlayerLeft(IPlayer player) {
			if (player == null || _spawner == null || _session?.MasterPlayer is not { IsLocal: true })
				return;

			for (var i = Entities.Count - 1; i >= 0; i--) {
				var entity = Entities[i];

				if (entity == null || !entity.Transient || entity.Id == 0 || entity.CreatorId != player.Id)
					continue;

				_spawner.RemoveEntity(entity).Forget();
			}
		}

		private static void OnEntityUnregistered(IEntity entity) {
			if (entity is not CameraEntity camera)
				return;

			Unregister(camera);
			camera.gameObject.Destroy();
		}

		public static void EmitShot(ICamera camera) {
			if (camera == null)
				return;

			for (var i = 0; i < Entities.Count; i++) {
				var entity = Entities[i];

				if (entity != null && entity.Camera != null && ReferenceEquals(entity.Camera, camera))
					entity.EmitShot();
			}
		}
	}
}
