namespace Kampai.Game
{
	public class KeyboardInput : global::Kampai.Game.IInput
	{
		private bool previousState;

		private bool pressed;

		[Inject]
		public global::Kampai.Util.IRoutineRunner routineRunner { get; set; }

		[Inject]
		public global::Kampai.Common.IPickService pickService { get; set; }

		[Inject]
		public global::Kampai.Game.Mignette.IMignetteService mignetteService { get; set; }

		[Inject]
		public global::Kampai.Game.DebugKeyHitSignal debugKeyHitSignal { get; set; }

		[PostConstruct]
		public void PostConstruct()
		{
			routineRunner.StartCoroutine(Update());
		}

		private global::System.Collections.IEnumerator Update()
		{
			while (true)
			{
				bool currentState = global::Kampai.Game.KampaiInput.GetMouseButton(0);
				int input = 0;
				if (currentState)
				{
					input |= 1;
				}
				if (global::UnityEngine.Mathf.Abs(global::Kampai.Game.KampaiInput.GetMouseScrollY()) > 0f)
				{
					input |= 2;
				}
				if (!previousState && currentState)
				{
					pressed = true;
				}
				else if (previousState && !currentState)
				{
					pressed = false;
				}
				global::UnityEngine.Vector3 mousePos = global::Kampai.Game.KampaiInput.MousePosition;
				pickService.OnGameInput(mousePos, input, pressed);
				mignetteService.OnGameInput(mousePos, input, pressed);
				previousState = currentState;
				yield return null;
			}
		}
	}
}
