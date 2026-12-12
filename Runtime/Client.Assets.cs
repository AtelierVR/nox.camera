using Nox.CCK.Mods.Assets;
using Nox.CCK.Utils;

namespace Nox.Camera.Runtime {
	public partial class Client {
		internal static IAssetAPI AssetAPI
			=> Main.CoreAPI?.AssetAPI ?? API?.AssetAPI;

		internal static T GetAsset<T>(ResourceIdentifier path) where T : UnityEngine.Object
			=> AssetAPI?.GetAsset<T>(path);
	}
}
