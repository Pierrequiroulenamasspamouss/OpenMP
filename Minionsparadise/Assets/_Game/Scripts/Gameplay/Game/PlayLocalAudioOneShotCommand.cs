namespace Kampai.Game
{
	public class PlayLocalAudioOneShotCommand
	{
		[Inject]
		public global::Kampai.Common.Service.Audio.IFMODService fmodService { get; set; }

		public void Execute(CustomFMOD_StudioEventEmitter emitter, string audioClip)
		{
			if (emitter != null)
			{
				emitter.Stop();
				if (global::Kampai.Util.FMODCompat.IsValid(emitter.evt))
				{
					emitter.evt.release();
					global::Kampai.Util.FMODCompat.Clear(ref emitter.evt);
				}
			}
			emitter.path = fmodService.GetGuid(audioClip);
			emitter.StartEvent();
		}
	}
}
