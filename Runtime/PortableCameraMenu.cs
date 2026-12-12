using Nox.Controllers;

namespace Nox.Camera.Runtime {
	internal static class PortableCameraMenu {
		internal static void Open(string id) {
			PortableCameraSpawner.SetCurrent(id);

			var ui = Client.UiAPI;
			if (ui == null)
				return;

			var controllers = Client.ControllerAPI;
			if (controllers?.Current is not IControllerMenu menu || menu.Menu == null)
				return;

			ui.Navigate(menu.Menu.Id, CameraDocument.GetStaticKey(), ("id", id));
			menu.IsOpen = true;
		}
	}
}
