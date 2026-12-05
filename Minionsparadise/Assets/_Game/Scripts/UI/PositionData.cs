namespace Kampai.UI
{
	public class PositionData
	{
		public global::UnityEngine.Vector3 WorldPositionInUI;

		public global::UnityEngine.Vector3 ViewportPosition;

		public global::UnityEngine.Vector3 ViewportDirectionFromCenter;

		public bool IsVisible;

		public PositionData(global::UnityEngine.Vector3 worldPositionInUI, global::UnityEngine.Vector3 viewportPosition)
		{
			WorldPositionInUI = worldPositionInUI;
			if (viewportPosition.z < 0f)
			{
				viewportPosition.x = 1f - viewportPosition.x;
				viewportPosition.y = 1f - viewportPosition.y;
			}
			ViewportDirectionFromCenter = new global::UnityEngine.Vector3(viewportPosition.x - 0.5f, viewportPosition.y - 0.5f, 0f);
			ViewportPosition = viewportPosition;
			IsVisible = viewportPosition.z >= 0f && viewportPosition.x >= 0f && viewportPosition.x <= 1f && viewportPosition.y >= 0f && viewportPosition.y <= 1f;
		}

		public PositionData(global::Kampai.UI.SnappablePositionData data)
		{
			WorldPositionInUI = data.WorldPositionInUI;
			ViewportPosition = data.ViewportPosition;
			ViewportDirectionFromCenter = data.ViewportDirectionFromCenter;
			IsVisible = data.IsVisible;
		}
	}
}
