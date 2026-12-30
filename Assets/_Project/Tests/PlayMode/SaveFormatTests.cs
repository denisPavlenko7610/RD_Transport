using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Infrastructure;
using UnityEngine;
using UnityEngine.TestTools;

namespace RDTransport.Tests
{
	/// <summary>Loads hand-written files of formats 1–4 with a van that carries order 0 to North Weir since minute 1.</summary>
	public sealed class SaveFormatTests
	{
		private const string Line =
			@",""line"":{""enabled"":true,""first"":0,""second"":1,""interval"":15,""allowEmpty"":false,""nextDeparture"":16,""status"":1}";
		private const string Levels = @"{""dry"":0,""cold"":0,""handling"":0}";

		[UnityTest]
		public IEnumerator OldFormatKeepsCashCargoAndLine([Values(1, 2, 3, 4)] int version)
		{
			CompanySnapshot loaded = null;
			yield return Load(OldSave(version), snapshot => loaded = snapshot);

			Assert.That(loaded.version, Is.EqualTo(5));
			DispatchSession session = new(loaded);
			Assert.That(session.Tick, Is.EqualTo(5));
			Assert.That(session.Cash, Is.EqualTo(620));
			Assert.That(session.Truck(0).Carries(0), Is.True);
			Assert.That(session.Truck(0).cargo, Is.Empty);
			Assert.That(session.StockLeft(0, 0), Is.EqualTo(18));
			if (version > 1)
				Assert.That(session.Truck(0).Line.nextDeparture, Is.EqualTo(16));
			else
				Assert.That(session.Truck(0).Line, Is.Null);

			while (session.Tick < 13)
				session.Advance();

			Assert.That(session.Status(0), Is.EqualTo(OrderStatus.Delivered));
			Assert.That(session.Cash, Is.EqualTo(920));
		}

		[UnityTest]
		public IEnumerator CurrentFormatKeepsStockDemandAndMixedCargo()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.trucks = new[] { new TruckSnapshot(), new TruckSnapshot { type = 2 } };
			DispatchSession session = new(company);
			Assert.That(session.SendTrade(1, 1, new Dictionary<int, int> { [0] = 5, [5] = 3 }), Is.True);
			for (int tick = 0; tick < 7; tick++)
				session.Advance();

			string payload = JsonUtility.ToJson(session.Capture());
			CompanySnapshot loaded = null;
			yield return Load(payload, snapshot => loaded = snapshot);
			Assert.That(JsonUtility.ToJson(loaded), Is.EqualTo(payload));

			DispatchSession restored = new(loaded);
			Assert.That(restored.PalletsAboard(1), Is.EqualTo(8));
			while (restored.Truck(1).Driving)
			{
				session.Advance();
				restored.Advance();
			}

			Assert.That(restored.Cash, Is.GreaterThan(700));
			Assert.That(JsonUtility.ToJson(restored.Capture()), Is.EqualTo(JsonUtility.ToJson(session.Capture())));
		}

		private static string OldSave(int version)
		{
			int orders = version < 3 ? 12 : 16;
			string truck = @"{""type"":0,""town"":0,""order"":0,""departure"":1";
			string company = $@"{{""version"":{version},""cash"":620,""tick"":5,""orders"":{Numbers(orders, 2, 0)},""payouts"":{Numbers(orders, 0, 0)}";
			if (version >= 2)
			{
				truck += @",""pickup"":0,""stop"":1,""extraOrders"":[]" + Line;
				company += $@",""ridgeDepot"":false,""via"":{Numbers(orders, -1, -1)},""readyAt"":{Numbers(orders, 0, 0)}";
			}

			if (version >= 3)
				company += @",""homeColdStorage"":false,""ridgeColdStorage"":false,""coldOffersStart"":0";

			if (version >= 4)
			{
				truck += @",""tripSpeed"":100,""upgrades"":{""capacity"":0,""speed"":0,""economy"":0}";
				company += $@",""alderUpgrades"":{Levels},""ridgeUpgrades"":{Levels}";
			}

			return company + @",""trucks"":[" + truck + "}]}";
		}

		private static string Numbers(int count, int first, int others) =>
			"[" + first + string.Concat(Enumerable.Repeat("," + others, count - 1)) + "]";

		private static IEnumerator Load(string payload, Action<CompanySnapshot> done)
		{
			string directory = Path.Combine(Path.GetTempPath(), "RDTransport-format-" + Guid.NewGuid().ToString("N"));
			string path = Path.Combine(directory, "company.json");
			Directory.CreateDirectory(directory);
			try
			{
				File.WriteAllText(path, payload);
				Awaitable<CompanySnapshot>.Awaiter read = new CompanySave(directory).LoadAsync(CancellationToken.None).GetAwaiter();
				while (!read.IsCompleted)
					yield return null;

				done(read.GetResult());
			}
			finally
			{
				File.Delete(path);
				Directory.Delete(directory);
			}
		}
	}
}
