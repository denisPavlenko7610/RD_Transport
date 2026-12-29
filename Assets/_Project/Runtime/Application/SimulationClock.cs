using System;

namespace RDTransport.Application
{
	public sealed class SimulationClock
	{
		public const float SecondsPerTick = 2f;
		public const float MaxFrameSeconds = 1f;

		private float _elapsed;

		public int Speed { get; set; } = 1;
		public float TickProgress => _elapsed / SecondsPerTick;

		// Time beyond one long frame is dropped, so a resumed app does not skip ahead.
		public void AddFrame(float seconds)
		{
			_elapsed += Math.Min(seconds, MaxFrameSeconds) * Speed;
		}

		public bool TakeTick()
		{
			if (_elapsed < SecondsPerTick)
				return false;

			_elapsed -= SecondsPerTick;
			return true;
		}
	}
}
