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
	[DisallowMultipleComponent]
	public sealed partial class CameraEntity : MonoBehaviour, ISessionEntity, IMultiPartEntity<IPart>, IPart, IEntityType {
		[SerializeField] private string key;

		[SerializeField] private PortableCamera camera;

		private readonly UnityEvent<IPlayer, IPlayer> _onOwnershipChanged = new();

		private readonly UnityEvent _onShot = new();

		private ISession _session;
		private uint _id;
		private uint _type;
		private uint _ownerId = IOwnedEntity.MASTER_OWNER_ID;
		private uint _creatorId;
		private bool _typeSet;
		private bool _transient;
		private bool _remote;

		public UnityEvent OnShot
			=> _onShot;

		public PortableCamera Camera
			=> camera;

		public bool Transient
			=> _transient;

		public bool Remote
			=> _remote;

		public uint OwnerId
			=> _ownerId;

		public uint CreatorId
			=> _creatorId;

		public void MarkSpawned(PortableCamera owner) {
			camera = owner;
			_transient = true;
			_typeSet   = false;
			CameraNetwork.Register(this);
		}

		public void MarkRemote(uint type) {
			_transient = true;
			_remote    = true;
			_type      = type;
			_typeSet   = true;
			CameraNetwork.Register(this);
		}

		private void Awake() {
			_body = GetComponent<Rigidbody>();
			transform.SetLayer(Layers.Ui, true);

			if (Layers.LayerExists(Layers.Grabbable))
				transform.SetLayer(Layers.Grabbable);

			ApplyIndicator();
		}

		private void Update() {
			CameraNetwork.Bind();

			if (_transient && !_remote && _session != null && _id == 0)
				CameraNetwork.RequestCreate(this);

			if (SyncsLocally)
				Refresh();

			UpdateIndicator();
			FollowTarget();
		}
	}
}
