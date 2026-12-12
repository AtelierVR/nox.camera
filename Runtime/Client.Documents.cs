using System;
using Nox.UI.Declarative;

namespace Nox.Camera.Runtime {
	public partial class Client {
		private void RegisterDocuments() {
			var documents = UiAPI?.Documents;

			if (documents == null)
				return;

			_documents = new[] {
				documents.Register(CameraWidget.Generator()),
				documents.Register(new DocumentGenerator(CameraDocument.Create))
			};
		}

		private void UnregisterDocuments() {
			var documents = UiAPI?.Documents;

			if (documents != null)
				foreach (var document in _documents)
					documents.Unregister(document);

			_documents = Array.Empty<uint>();
		}
	}
}
