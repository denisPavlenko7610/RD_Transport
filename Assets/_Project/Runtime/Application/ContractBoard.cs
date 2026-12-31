using System;
using System.Linq;
using RDTransport.Core;

namespace RDTransport.Application
{
	[Serializable]
	public struct RenewableOrder
	{
		public int origin;
		public int destination;
		public int good;
		public int payout;
		public long issuedAt;

		internal readonly long Deadline => issuedAt > long.MaxValue - ContractBoard.RefreshInterval
			? long.MaxValue
			: issuedAt + ContractBoard.RefreshInterval - 1;

		internal readonly Contract Describe(int id) =>
			new(id, origin, destination, TradeCatalog.Goods[good].Name, 1, payout, ContractBoard.RefreshInterval);
	}

	internal static class ContractBoard
	{
		internal const int RefreshInterval = DayClock.MinutesPerDay;

		internal static void Initialize(CompanySnapshot save, int seed)
		{
			save.contractSeed = seed;
			save.renewableOrders = new RenewableOrder[Region.Towns.Count];
			int authored = Region.Contracts.Count;
			int count = authored + save.renewableOrders.Length;
			Array.Resize(ref save.orders, count);
			Array.Resize(ref save.payouts, count);
			Array.Resize(ref save.via, count);
			Array.Fill(save.via, DispatchSession.NoTown, authored, count - authored);
			Array.Resize(ref save.readyAt, count);

			for (int town = 0; town < save.renewableOrders.Length; town++)
				save.renewableOrders[town] = Generate(save, town, authored + town);
		}

		internal static RenewableOrder Generate(CompanySnapshot save, int town, int id)
		{
			Demand[] candidates = TradeCatalog.Demands
				.Where(demand => demand.Town != town &&
					TradeCatalog.Goods[demand.Good].CargoClass == CargoClass.Dry &&
					TradeCatalog.Supplies.Any(supply => supply.Town == town && supply.Good == demand.Good))
				.OrderBy(demand => demand.Town).ThenBy(demand => demand.Good).ToArray();

			// Fixed integer arithmetic keeps the draw identical across runtimes.
			ulong draw = unchecked((ulong)save.tick * 6364136223846793005UL +
				(uint)save.contractSeed * 1442695040888963407UL + (uint)id * 2654435761UL);
			draw ^= draw >> 33;
			draw = unchecked(draw * 0xff51afd7ed558ccdUL);
			draw ^= draw >> 33;

			Demand buyer = candidates[(int)(draw % (ulong)candidates.Length)];
			return new RenewableOrder
			{
				origin = town,
				destination = buyer.Town,
				good = buyer.Good,
				payout = buyer.Price + 40 + (int)((draw >> 32) % 21),
				issuedAt = save.tick
			};
		}

		internal static Contract Describe(CompanySnapshot save, int id)
		{
			int authored = Region.Contracts.Count;
			return id < authored ? Region.Contracts[id] : save.renewableOrders[id - authored].Describe(id);
		}

		internal static bool IsValid(CompanySnapshot save)
		{
			int authored = Region.Contracts.Count;
			bool[] offered = new bool[Region.Towns.Count];
			for (int index = 0; index < save.renewableOrders.Length; index++)
			{
				RenewableOrder order = save.renewableOrders[index];
				if (!CompanySaveRules.ValidTown(order.origin) || !CompanySaveRules.ValidTown(order.destination) ||
				    order.origin == order.destination || order.good < 0 || order.good >= TradeCatalog.Goods.Count ||
				    TradeCatalog.Goods[order.good].CargoClass != CargoClass.Dry ||
				    order.issuedAt < 0 || order.issuedAt > save.tick || order.payout < 40 || order.payout > 1000)
					return false;

				if (save.orders[authored + index] != OrderStatus.Offered)
					continue;

				if (offered[order.origin])
					return false;

				offered[order.origin] = true;
			}

			return Array.TrueForAll(offered, present => present);
		}
	}
}
