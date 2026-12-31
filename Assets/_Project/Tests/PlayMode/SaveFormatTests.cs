using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using RDTransport.Application;
using RDTransport.Core;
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

			Assert.That(loaded.version, Is.EqualTo(CompanySnapshot.CurrentVersion));
			Assert.That(loaded.territoryId, Is.EqualTo(Region.AlderCoast));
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
		public IEnumerator FormatFiveMigratesAndRenewableOrderRoundTrips()
		{
			CompanySnapshot legacy = DispatchSession.NewCompany(7);
			legacy.version = 5;
			legacy.renewableOrders = null;
			int authored = Region.Contracts.Count;
			Array.Resize(ref legacy.orders, authored);
			Array.Resize(ref legacy.payouts, authored);
			Array.Resize(ref legacy.via, authored);
			Array.Resize(ref legacy.readyAt, authored);
			legacy.orders[0] = OrderStatus.Accepted;
			CompanySnapshot loaded = null;
			yield return Load(JsonUtility.ToJson(legacy), snapshot => loaded = snapshot);

			DispatchSession session = new(loaded);
			Assert.That(session.Status(0), Is.EqualTo(OrderStatus.Accepted));
			Assert.That(session.Contracts.Count, Is.EqualTo(authored + Region.Towns.Count));
			Assert.That(session.Accept(authored), Is.True);
			Assert.That(session.Dispatch(authored, 0), Is.True);
			string payload = JsonUtility.ToJson(session.Capture());
			yield return Load(payload, snapshot => loaded = snapshot);

			Assert.That(JsonUtility.ToJson(loaded), Is.EqualTo(payload));
			Assert.That(new DispatchSession(loaded).Truck(0).Carries(authored), Is.True);
		}

		[UnityTest]
		public IEnumerator TripWithSeveralStopsSurvivesReloadAndSavesWithoutThemLoad()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			TradeStop[] stops = { new(2, new Dictionary<int, int> { [0] = 2 }), new(5, new Dictionary<int, int> { [0] = 3 }) };
			Assert.That(session.SendTrip(0, stops), Is.True);
			string payload = JsonUtility.ToJson(session.Capture());
			CompanySnapshot loaded = null;
			yield return Load(payload, snapshot => loaded = snapshot);
			DispatchSession restored = new(loaded);
			Assert.That(restored.Truck(0).nextStops, Is.EqualTo(new[] { 5 }));
			while (restored.Truck(0).Driving)
			{
				session.Advance();
				restored.Advance();
			}

			Assert.That(restored.Truck(0).town, Is.EqualTo(5));
			Assert.That(JsonUtility.ToJson(restored.Capture()), Is.EqualTo(JsonUtility.ToJson(session.Capture())));

			string older = JsonUtility.ToJson(DispatchSession.NewCompany()).Replace("\"nextStops\":[],", "");
			Assert.That(older, Does.Not.Contain("nextStops"));
			yield return Load(older, snapshot => loaded = snapshot);
			Assert.That(loaded.trucks[0].nextStops, Is.Empty);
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

		[UnityTest]
		public IEnumerator ClockCrossesInt32LimitAndRestoresActiveTrip()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.tick = int.MaxValue;
			DispatchSession session = new(company);
			session.Advance();
			Assert.That(session.Tick, Is.EqualTo((long)int.MaxValue + 1));
			Assert.That(session.SendTrade(0, 1, new Dictionary<int, int> { [0] = 1 }), Is.True);

			string directory = Path.Combine(Path.GetTempPath(), "RDTransport-clock-" + Guid.NewGuid().ToString("N"));
			try
			{
				CompanySave save = new(directory);
				Awaitable.Awaiter write = save.WriteAsync(session.Capture(), CancellationToken.None).GetAwaiter();
				while (!write.IsCompleted)
					yield return null;
				write.GetResult();

				Awaitable<CompanySnapshot>.Awaiter read = save.LoadAsync(CancellationToken.None).GetAwaiter();
				while (!read.IsCompleted)
					yield return null;

				DispatchSession restored = new(read.GetResult());
				Assert.That(restored.Tick, Is.EqualTo(session.Tick));
				Assert.That(restored.Truck(0).Driving, Is.True);
				Assert.That(restored.Truck(0).departure, Is.EqualTo(session.Tick));
				long arrival = restored.ActiveTrip(restored.Truck(0)).Arrival;
				while (restored.Tick < arrival)
					restored.Advance();
				Assert.That(restored.Truck(0).Driving, Is.False);
			}
			finally
			{
				if (Directory.Exists(directory))
					Directory.Delete(directory, true);
			}
		}

		[UnityTest]
		public IEnumerator PrepaidDeliveryPaysOnceAcrossReload()
		{
			CompanySnapshot company = DispatchSession.NewCompany();
			company.cash = 0;
			DispatchSession session = new(company);
			Assert.That(session.SendPrepaidDelivery(), Is.True);

			CompanySnapshot loaded = null;
			yield return Load(JsonUtility.ToJson(session.Capture()), snapshot => loaded = snapshot);
			DispatchSession restored = new(loaded);
			Assert.That(restored.SendPrepaidDelivery(), Is.False);
			while (restored.Truck(0).Driving)
				restored.Advance();

			Assert.That(restored.Cash, Is.EqualTo(DispatchSession.PrepaidDeliveryPayout));
			yield return Load(JsonUtility.ToJson(restored.Capture()), snapshot => loaded = snapshot);
			DispatchSession settled = new(loaded);
			settled.Advance();
			Assert.That(settled.Cash, Is.EqualTo(DispatchSession.PrepaidDeliveryPayout));
		}

		[UnityTest]
		public IEnumerator TwoPurchasedVansAndTheirNextPriceSurviveReload()
		{
			DispatchSession session = new(DispatchSession.NewCompany());
			Assert.That(session.TruckPrice(0), Is.EqualTo(250));
			Assert.That(session.BuyTruck(0), Is.True);
			Assert.That(session.TruckPrice(0), Is.EqualTo(313));
			Assert.That(session.BuyTruck(0), Is.True);
			Assert.That(session.Cash, Is.EqualTo(137));
			Assert.That(session.CanBuyTruck(0), Is.False);

			CompanySnapshot loaded = null;
			yield return Load(JsonUtility.ToJson(session.Capture()), snapshot => loaded = snapshot);
			DispatchSession restored = new(loaded);
			Assert.That(restored.CountTrucks(0), Is.EqualTo(3));
			Assert.That(restored.TruckPrice(0), Is.EqualTo(375));
			Assert.That(restored.Cash, Is.EqualTo(session.Cash));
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
