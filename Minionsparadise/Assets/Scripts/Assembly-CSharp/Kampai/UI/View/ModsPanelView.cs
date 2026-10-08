namespace Kampai.UI.View
{
	public class ModsPanelView : global::Kampai.Util.KampaiView
	{
		public global::UnityEngine.UI.ScrollRect modsScrollRect;

		public global::Kampai.UI.View.ButtonView languageButton;

		public global::UnityEngine.UI.Text languageText;

		public global::Kampai.UI.View.ButtonView nightToggleButton;

		public global::UnityEngine.UI.Text nightToggleText;

		public global::Kampai.UI.View.ButtonView offlineToggleButton;

		public global::UnityEngine.UI.Text offlineToggleText;

		public global::UnityEngine.UI.InputField chatInput;

		public global::Kampai.UI.View.ButtonView sendButton;

		public global::Kampai.UI.View.KampaiScrollView chatScrollView;

		public global::UnityEngine.UI.Text chatDisplayText;
		
		[global::UnityEngine.Header("Dynamic Chat")]
		public global::UnityEngine.GameObject chatItemPrefab;
		public global::UnityEngine.Transform chatItemsContainer;

		[global::UnityEngine.Header("Procedural Mod Buttons")]
		public global::UnityEngine.Transform buttonsContainer;
		public global::UnityEngine.GameObject buttonPrefab;
	}
}
