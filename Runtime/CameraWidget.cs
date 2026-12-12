using Nox.UI.Declarative;
using Nox.UI.Widgets;
using UnityEngine;

namespace Nox.Camera.Runtime {
	public class CameraWidget : IWidgetDocument {
		public static string GetDefaultPath()
			=> "portableCamera";

		public static IWidgetGenerator Generator()
			=> new WidgetGenerator(context => new CameraWidget(context));

		private readonly IContext _context;

		public CameraWidget(IContext context)
			=> _context = context;

		public string Path
			=> GetDefaultPath();

		public Vector2Int Size
			=> Vector2Int.one;

		public int Priority
			=> 94;

		public INode Root
			=> UiWidgetCard.Action("ui:icons/mode/photo.png", OnClick);

		private void OnClick()
			=> _context?.Tab?.Navigate(CameraDocument.GetStaticKey());
	}
}
