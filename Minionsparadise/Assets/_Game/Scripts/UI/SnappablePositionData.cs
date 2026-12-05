namespace Kampai.UI
{
	public class SnappablePositionData
	{
		public global::UnityEngine.Vector3 ClampedWorldPositionInUI;

		public global::UnityEngine.Vector3 ClampedViewportPosition;

		public global::UnityEngine.Vector3 WorldPositionInUI;

		public global::UnityEngine.Vector3 ViewportPosition;

		public global::UnityEngine.Vector3 ViewportDirectionFromCenter;

		public bool IsVisible;

		public SnappablePositionData(global::UnityEngine.Vector3 worldPositionInUI, global::UnityEngine.Vector3 clampedWorldPositionInUI, global::UnityEngine.Vector3 viewportPosition, global::UnityEngine.Vector3 clampedViewportPosition, bool isVisible)
		{
			WorldPositionInUI = worldPositionInUI;
			ViewportDirectionFromCenter = new global::UnityEngine.Vector3(viewportPosition.x - 0.5f, viewportPosition.y - 0.5f, 0f);
			ViewportPosition = viewportPosition;
			ClampedWorldPositionInUI = clampedWorldPositionInUI;
			ClampedViewportPosition = clampedViewportPosition;
			IsVisible = isVisible;
		}
	}
}
