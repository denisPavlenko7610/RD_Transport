using NUnit.Framework;
using RDTransport.Core;

namespace RDTransport.Tests
{
	public sealed class DayClockTests
	{
		[Test]
		public void CompanyStartsInTheMorningOfDayOne()
		{
			Assert.That(DayClock.Day(0), Is.EqualTo(1));
			Assert.That(DayClock.MinuteOfDay(0), Is.EqualTo(8 * 60));
			Assert.That(DayClock.PhaseAt(0), Is.EqualTo(DayPhase.Day));
		}

		[TestCase(5, DayPhase.Dawn, DayPhase.Night)]
		[TestCase(8, DayPhase.Day, DayPhase.Dawn)]
		[TestCase(18, DayPhase.Dusk, DayPhase.Day)]
		[TestCase(21, DayPhase.Night, DayPhase.Dusk)]
		public void PhaseChangesOnTheHourAndLightBlendsForHalfAnHour(int hour, DayPhase phase, DayPhase previous)
		{
			int tick = hour * 60 - DayClock.StartMinute + DayClock.MinutesPerDay;

			Assert.That(DayClock.PhaseAt(tick), Is.EqualTo(phase));
			Assert.That(DayClock.PhaseAt(tick - 1), Is.EqualTo(previous));
			Assert.That(DayClock.LightAt(tick, 0), Is.EqualTo((previous, phase, 0f)));
			Assert.That(DayClock.LightAt(tick + 15, 0).Blend, Is.EqualTo(.5f));
			Assert.That(DayClock.LightAt(tick + 30, 0), Is.EqualTo((phase, phase, 1f)));
		}
	}
}
