namespace Kampai.Splash
{
	public class LogoPanelView : global::Kampai.Util.KampaiView
	{
		private global::UnityEngine.GameObject progressBar;

		private global::UnityEngine.GameObject wiFiPopup;

		public void SetupRefs()
		{
			progressBar = base.gameObject.FindChild("meter_bar");
			AdjustTitleLayout();
		}

		protected override void Start()
		{
			base.Start();
			AdjustTitleLayout();
		}

		private void AdjustTitleLayout()
		{
			global::UnityEngine.Transform titleTrans = base.transform.Find("Logo/Title");
			if (titleTrans == null)
			{
				titleTrans = base.transform.Find("Title");
			}
			if (titleTrans != null)
			{
				global::UnityEngine.RectTransform rect = titleTrans as global::UnityEngine.RectTransform;
				if (rect != null)
				{
					rect.localScale = new global::UnityEngine.Vector3(0.8f, 0.8f, 1f);
					global::UnityEngine.Vector2 pos = rect.anchoredPosition;
					pos.y = 25f;
					rect.anchoredPosition = pos;
				}
			}
		}

		public void ShowNoWiFi(bool show)
		{
			progressBar.SetActive(!show);
			wiFiPopup.SetActive(show);
		}

		public void SetNoWifiPanel(global::UnityEngine.GameObject wiFiPopup)
		{
			this.wiFiPopup = wiFiPopup;
		}
	}
}
