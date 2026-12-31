using System;
using System.Collections.Generic;
using RDTransport.Core;

namespace RDTransport.Application
{
	/// <summary>The result of a trade trip before departure. Block names the reason when the trip cannot start.</summary>
	public sealed record TradePlan(DispatchQuote Quote, int Loading, int Free, int Selling, int Staying, string Block)
	{
		/// <summary>What happens at each stop, in order.</summary>
		public IReadOnlyList<StopPlan> Stops { get; init; } = Array.Empty<StopPlan>();
	}

	/// <summary>A town on a trade trip and the pallets by good to load for it.</summary>
	public sealed record TradeStop(int Town, IReadOnlyDictionary<int, int> Pallets);

	/// <summary>The expected result at one stop. Free is the number of free slots when the vehicle leaves it.</summary>
	public sealed record StopPlan(int Town, long Arrival, int Selling, int Income, int Free);

	/// <summary>Goods that one vehicle sold on arrival.</summary>
	public sealed record TradeSale(int Truck, int Town, int Pallets, int Income);
}
