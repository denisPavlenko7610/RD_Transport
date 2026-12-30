using RDTransport.Core;

namespace RDTransport.Application
{
	/// <summary>The result of a trade trip before departure. Block names the reason when the trip cannot start.</summary>
	public sealed record TradePlan(DispatchQuote Quote, int Loading, int Free, int Selling, int Staying, string Block);

	/// <summary>Goods that one vehicle sold on arrival.</summary>
	public sealed record TradeSale(int Truck, int Town, int Pallets, int Income);
}
