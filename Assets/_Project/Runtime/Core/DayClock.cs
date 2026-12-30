namespace RDTransport.Core
{
	public enum DayPhase { Dawn, Day, Dusk, Night }

	/// <summary>Maps simulation minutes to the time of day. A new company starts on day 1 at 08:00.</summary>
	public static class DayClock
	{
		public const int MinutesPerDay = 1440;
		public const int StartMinute = 8 * 60;
		public const int BlendMinutes = 30;

		private const int DawnStart = 5 * 60;
		private const int DayStart = 8 * 60;
		private const int DuskStart = 18 * 60;
		private const int NightStart = 21 * 60;

		public static long Day(long tick) => 1 + tick / MinutesPerDay + (tick % MinutesPerDay + StartMinute) / MinutesPerDay;

		public static int MinuteOfDay(long tick) => (int)((tick % MinutesPerDay + StartMinute) % MinutesPerDay);

		public static DayPhase PhaseAt(long tick) => PhaseOf(MinuteOfDay(tick));

		/// <summary>Returns the light at a moment: the previous phase fades into the current one over the first minutes.</summary>
		public static (DayPhase From, DayPhase To, float Blend) LightAt(long tick, float partialTick)
		{
			int minute = MinuteOfDay(tick);
			DayPhase phase = PhaseOf(minute);
			int start = phase switch
			{
				DayPhase.Dawn => DawnStart,
				DayPhase.Day => DayStart,
				DayPhase.Dusk => DuskStart,
				_ => NightStart
			};
			int elapsed = (minute - start + MinutesPerDay) % MinutesPerDay;
			if (elapsed >= BlendMinutes)
				return (phase, phase, 1f);

			DayPhase previous = phase == DayPhase.Dawn ? DayPhase.Night : phase - 1;
			return (previous, phase, (elapsed + partialTick) / BlendMinutes);
		}

		private static DayPhase PhaseOf(int minute)
		{
			if (minute < DawnStart || minute >= NightStart)
				return DayPhase.Night;

			if (minute < DayStart)
				return DayPhase.Dawn;

			return minute < DuskStart ? DayPhase.Day : DayPhase.Dusk;
		}
	}
}
