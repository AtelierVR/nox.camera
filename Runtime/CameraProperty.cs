using System;
using Nox.CCK;
using Nox.CCK.Network;
using Nox.Entities;
using UnityEngine.Events;

namespace Nox.Camera.Runtime {
	internal sealed class CameraProperty : IProperty, IObservableProperty {
		private readonly Func<object> _read;
		private object _value;

		internal CameraProperty(string name, Func<object> read, PropertyFlags flags = PropertyFlags.Synced) {
			Key    = name.Hash();
			Name   = name;
			Flags  = flags;
			_read  = read;
		}

		public int Key { get; }

		public string Name { get; }

		public UnityEvent<IProperty> OnUpdated { get; } = new();

		public string Category
			=> null;

		public PropertyFlags Flags { get; }

		public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

		public object Value {
			get => _value ?? _read?.Invoke();
			set => _value = value;
		}

		public bool IsDirty { get; set; }

		public bool IsObservable
			=> true;

		public void Refresh() { }

		public void UpdateCache()
			=> UpdatedAt = DateTime.UtcNow;

		internal void ClearReceived()
			=> _value = null;

		public byte[] Serialize()
			=> Converter.ToBytes(Value);

		public void Deserialize(byte[] data) {
			Value     = data;
			UpdatedAt = DateTime.UtcNow;
		}
	}
}
