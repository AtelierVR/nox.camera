using Nox.CCK.Utils;

namespace Nox.Camera.Runtime {
	internal readonly struct CameraMaskGroup {
		public const string World = "world";

		public readonly string Id;

		public readonly int Mask;

		private CameraMaskGroup(string id, int mask) {
			Id   = id;
			Mask = mask;
		}

		public string Label
			=> CameraText.Label($"camera.mask.{Id}");

		public static readonly CameraMaskGroup[] All = {
			new(World, Layers.MaskBits("Default", Layers.Grabbable, Layers.Grabbing)),
			new("ui", Layers.MaskBits(Layers.Ui)),
			new("self", Layers.MaskBits(Layers.LocalPlayer, Layers.LocalAvatar, Layers.Hand, Layers.HandPlayer)),
			new("players", Layers.MaskBits(Layers.Player, Layers.RemoteAvatar))
		};

		public static int MaskOf(string id) {
			foreach (var group in All)
				if (group.Id == id)
					return group.Mask;

			return 0;
		}
	}
}
