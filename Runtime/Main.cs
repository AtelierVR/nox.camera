using System;
using Nox.Camera.Runtime.Handlers;
using Nox.CCK.Language;
using Nox.CCK.Mods.Cores;
using Nox.CCK.Mods.Initializers;
using Nox.Control;

namespace Nox.Camera.Runtime {
	public partial class Main : IMainModInitializer, ICameraFilterAPI {
		public static IMainModCoreAPI CoreAPI;

		private IControlAPI _control;

		private LanguagePack _lang;

		private uint[] _operators = Array.Empty<uint>();

		public static IControlAPI ControlAPI
			=> CoreAPI?.ModAPI
				?.GetMod("control")
				?.GetInstance<IControlAPI>();

		public void OnInitializeMain(IMainModCoreAPI api) {
			CoreAPI  = api;
			_control = ControlAPI;

			_lang = api.AssetAPI.GetAsset<LanguagePack>("lang.asset");
			LanguageManager.AddPack(_lang);

			RegisterFilters();
			CameraManager.Listen();
			CameraNetwork.Initialize();

			CameraConfigStore.Load(CoreAPI?.ConfigAPI?.GetFolder());

			if (_control == null)
				return;

			_operators = new[] {
				_control.Register(new CameraList()),
				_control.Register(new CameraSpawn()),
				_control.Register(new CameraDespawn()),
				_control.Register(new CameraGet()),
				_control.Register(new CameraSet()),
				_control.Register(new CameraPhysical()),
				_control.Register(new CameraRenderer()),
				_control.Register(new CameraScreenshot()),
					_control.Register(new CameraStream())
			};
		}

		public void OnDisposeMain() {
			if (_control != null)
				foreach (var id in _operators)
					_control.Unregister(id);

			_operators = Array.Empty<uint>();
			_control   = null;
			CoreAPI    = null;

			LanguageManager.RemovePack(_lang);
			_lang = null;

			CameraNetwork.Dispose();
			CameraManager.UnListen();

			CameraConfigStore.Release();

			UnregisterFilters();
		}
	}
}
