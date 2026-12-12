using System;
using Nox.CCK.Mods.Cores;
using Nox.CCK.Mods.Initializers;
using Nox.Controllers;
using Nox.UI;

namespace Nox.Camera.Runtime {
	public partial class Client : IClientModInitializer {
		internal static IClientModCoreAPI API { get; private set; }

		internal static IUiAPI UiAPI
			=> API?.ModAPI
				?.GetMod("ui")
				?.GetInstance<IUiAPI>();

		internal static IControllerAPI ControllerAPI
			=> API?.ModAPI
				?.GetMod("controllers")
				?.GetInstance<IControllerAPI>();

		private uint[] _documents = Array.Empty<uint>();

		public void OnInitializeClient(IClientModCoreAPI api) {
			API = api;

			RegisterDocuments();
		}

		public void OnDisposeClient() {
			UnregisterDocuments();

			API = null;

			CameraRecord.Release();
			CameraSounds.Release();
			CameraEffects.Release();
		}
	}
}
