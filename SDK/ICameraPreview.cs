namespace Nox.Camera {
	public interface ICameraPreview {
		void AcquirePreview();

		void ReleasePreview();

		void SetPreviewSize(int width, int height);
	}
}
