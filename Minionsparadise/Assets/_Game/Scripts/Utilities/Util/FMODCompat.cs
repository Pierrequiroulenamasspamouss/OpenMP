namespace Kampai.Util
{
	/// <summary>
	/// Compatibility helpers bridging FMOD 1.x (Unity 5 reference types) and FMOD 2.x (Unity 6 value types).
	/// </summary>
	public static class FMODCompat
	{
		public static bool IsValid(global::FMOD.Studio.System system)
		{
#if UNITY_6000_0_OR_NEWER
			return system.isValid();
#else
			return system != null && system.isValid();
#endif
		}

		public static bool IsValid(global::FMOD.Studio.Bus bus)
		{
#if UNITY_6000_0_OR_NEWER
			return bus.isValid();
#else
			return bus != null && bus.isValid();
#endif
		}

		public static bool IsValid(global::FMOD.Studio.Bank bank)
		{
#if UNITY_6000_0_OR_NEWER
			return bank.isValid();
#else
			return bank != null && bank.isValid();
#endif
		}

		public static bool IsValid(global::FMOD.Studio.EventInstance evt)
		{
#if UNITY_6000_0_OR_NEWER
			return evt.isValid();
#else
			return evt != null && evt.isValid();
#endif
		}

		public static void Clear(ref global::FMOD.Studio.EventInstance evt)
		{
#if UNITY_6000_0_OR_NEWER
			evt.clearHandle();
#else
			evt = null;
#endif
		}

		public static global::FMOD.RESULT SetBusVolume(global::FMOD.Studio.Bus bus, float volume)
		{
#if UNITY_6000_0_OR_NEWER
			return bus.setVolume(volume);
#else
			return bus.setFaderLevel(volume);
#endif
		}
	}
}
