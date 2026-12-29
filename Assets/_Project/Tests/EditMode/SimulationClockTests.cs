using NUnit.Framework;
using RDTransport.Application;

namespace RDTransport.Tests
{
	public sealed class SimulationClockTests
	{
		[TestCase(1, 10)]
		[TestCase(2, 20)]
		[TestCase(0, 0)]
		public void TicksFollowSpeedAndNotFrameRate(int speed, int expected)
		{
			Assert.That(CountTicks(speed, 20 * 4, .25f), Is.EqualTo(expected));
			Assert.That(CountTicks(speed, 20 * 64, 1f / 64f), Is.EqualTo(expected));
		}

		[Test]
		public void LongFrameAfterResumeDoesNotSkipAhead()
		{
			SimulationClock clock = new() { Speed = 2 };
			clock.AddFrame(3600f);

			Assert.That(clock.TakeTick(), Is.True);
			Assert.That(clock.TakeTick(), Is.False);
			Assert.That(clock.TickProgress, Is.Zero);
		}

		private static int CountTicks(int speed, int frames, float frameSeconds)
		{
			SimulationClock clock = new() { Speed = speed };
			int ticks = 0;
			for (int frame = 0; frame < frames; frame++)
			{
				clock.AddFrame(frameSeconds);
				while (clock.TakeTick())
					ticks++;
			}

			return ticks;
		}
	}
}
