using System;
using Nox.UI.Declarative;
using UnityEngine.Events;

namespace Nox.Camera.Runtime {
	internal sealed class CameraValue : IUiValue<float> {
		private readonly Func<float> _read;

		public CameraValue(Func<float> read)
			=> _read = read;

		public float Value
			=> _read();

		object IUiValue.Value
			=> Value;

		public UnityEvent Changed { get; } = new();

		public void Bind()
			=> CameraAdvanced.Changed.AddListener(Raise);

		public void Unbind()
			=> CameraAdvanced.Changed.RemoveListener(Raise);

		private void Raise()
			=> Changed.Invoke();
	}
}
