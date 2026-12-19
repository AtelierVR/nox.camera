using System;
using System.Collections.Generic;
using System.Text;
using Cysharp.Threading.Tasks;
using Nox.CCK;
using Nox.CCK.Entities;
using Nox.CCK.Network;
using Nox.CCK.Sessions;
using Nox.CCK.Utils;
using Nox.Entities;
using Nox.Players;
using Nox.Sessions;
using UnityEngine;
using UnityEngine.Events;

namespace Nox.Camera.Runtime {
	public sealed partial class CameraEntity {
		public static readonly long ShotEvent = Hash.CRC64("nox.camera.shot");

		public uint Id {
			get => _id;
			set => _id = value;
		}

		public uint Type {
			get {
				if (_typeSet)
					return _type;

				if (_transient) {
					var local = _session?.LocalPlayer;
					if (local == null)
						return 0;

					var label = $"nox.camera/{local.Id}/{(camera != null ? camera.Id : name)}";
					var hash  = (uint)Hash.CRC32(label);

					_type    = hash == 0
						? 1u
						: hash;
					_typeSet = true;
					return _type;
				}

				if (!string.IsNullOrEmpty(key)) {
					var keyed = (uint)Hash.CRC32(key);

					_type    = keyed == 0
						? 1u
						: keyed;
					_typeSet = true;
					return _type;
				}

				return DerivePathType();
			}
		}

		private uint DerivePathType() {
			var builder = new StringBuilder();
			var chain = new Stack<Transform>();

			for (var target = transform; target != null; target = target.parent)
				chain.Push(target);

			while (chain.Count > 0)
				builder.Append('/')
					.Append(chain.Pop().name);

			var hash = (uint)Hash.CRC32(builder.ToString());

			_type    = hash == 0
				? 1u
				: hash;
			_typeSet = true;
			return _type;
		}

		public IDataContainer Data
			=> _data ??= new DataContainer();

		public ISession Session
			=> _session;

		public bool IsNetworked
			=> _session is INetworkSession
				&& _id != 0;

		public void Setup(ISession session) {
			if (ReferenceEquals(_session, session))
				return;

			_session = session;

			if (_transient && !_remote && _creatorId == 0 && session.LocalPlayer is { } local)
				_creatorId = local.Id;

			Declare();
		}

		public IPlayer Owner
			=> _ownerId == IOwnedEntity.MASTER_OWNER_ID
				? _session?.MasterPlayer
				: _session?.Entities?.GetEntity<IPlayer>(_ownerId)
					?? _session?.MasterPlayer;

		public bool IsOwner
			=> Owner is { IsLocal: true };

		private bool SyncsLocally
			=> camera != null
				&& !_remote
				&& (!IsNetworked || IsOwner);

		public UnityEvent<IPlayer, IPlayer> OnOwnershipChanged
			=> _onOwnershipChanged;

		public void ApplyOwner(IPlayer receiver, IPlayer requester)
			=> _ownerId = receiver?.Id
				?? IOwnedEntity.MASTER_OWNER_ID;

		public bool TryDecideOwnership(
			IPlayer requester,
			IPlayer receiver,
			out bool accepted
		) {
			accepted = !_transient;
			return _transient;
		}

		public IProperty[] Properties
			=> new List<IProperty>(_properties.Values)
				.ToArray();

		public bool TryGetProperty(int propertyKey, out IProperty property)
			=> _properties.TryGetValue(propertyKey, out property);

		public bool SetProperty(IProperty property) {
			if (property == null)
				return false;

			Track(property);
			return true;
		}

		public bool DefineProperty(
			string name,
			object value = null,
			PropertyFlags flags = PropertyFlags.Synced
		) {
			if (string.IsNullOrEmpty(name) || _properties.ContainsKey(name.Hash()))
				return false;

			Track(new CameraProperty(name, () => value, flags));
			return true;
		}

		public UnityEvent<IProperty> OnProperty
			=> _onProperty;

		public IPart[] GetParts()
			=> new IPart[] { this };

		public bool TryGetPart(ushort id, out IPart part) {
			part = id == (ushort)EntityRig.Base
				? this
				: null;

			return part != null;
		}

		public void EmitEvent(long name, byte[] payload) {
			if (_session is INetworkSession network)
				network.EmitEvent(name, payload).Forget();
		}

		public UnityEvent<long, byte[], uint> OnEvent
			=> _onEvent;

		public void Tick() {
			if (!SyncsLocally)
				return;

			Refresh();
		}

		public void EmitShot()
			=> EmitEvent(ShotEvent, Array.Empty<byte>());

		private IDataContainer _data;
		private readonly UnityEvent<long, byte[], uint> _onEvent = new();
	}
}
