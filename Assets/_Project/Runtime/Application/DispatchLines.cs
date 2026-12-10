using System.Collections.Generic;
using RDTransport.Core;

namespace RDTransport.Application
{
	public sealed partial class DispatchSession
	{
		public const int MinInterval = 5;
		public const int MaxInterval = 60;

		public bool StartLine(int truck, int destination, int interval, bool allowEmpty)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			if (vehicle.Driving || vehicle.Line != null || !ValidTown(destination) || destination == vehicle.town ||
			    interval < MinInterval || interval > MaxInterval || Tick == MaxTick)
				return false;

			vehicle.line = new LineSnapshot
			{
				enabled = true,
				first = vehicle.town,
				second = destination,
				interval = interval,
				allowEmpty = allowEmpty,
				nextDeparture = Tick + 1
			};
			return true;
		}

		public bool StopLine(int truck)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			if (vehicle.Line == null)
				return false;

			vehicle.line = new LineSnapshot();
			return true;
		}

		public (DispatchQuote Quote, int Loads, LineStatus Status) PreviewLine(int truck)
		{
			TruckSnapshot vehicle = _state.trucks[truck];
			if (vehicle.Driving)
				return (null, 0, LineStatus.TruckBusy);

			LineSnapshot line = vehicle.Line;
			if (line == null)
				return (null, 0, LineStatus.Scheduled);

			(DispatchQuote quote, List<int> loads, LineStatus status) = PlanLine(vehicle, line.nextDeparture);
			return (quote, loads.Count, status);
		}

		private bool RunLines()
		{
			bool changed = false;
			foreach (TruckSnapshot truck in _state.trucks)
			{
				LineSnapshot line = truck.Line;
				if (line == null || line.nextDeparture > Tick)
					continue;

				line.nextDeparture += line.interval;
				changed = true;
				if (truck.Driving)
				{
					line.status = LineStatus.TruckBusy;
					continue;
				}

				(DispatchQuote quote, List<int> loads, LineStatus status) = PlanLine(truck, Tick);
				line.status = status;
				if (status == LineStatus.Departed)
					Depart(truck, truck.town, quote, loads);
			}

			return changed;
		}

		private (DispatchQuote Quote, List<int> Loads, LineStatus Status) PlanLine(TruckSnapshot truck, int departure)
		{
			int destination = truck.line.OtherStop(truck.town);
			TruckType type = Region.TruckTypes[truck.type];
			int capacity = TruckCapacity(truck);
			int dryStorage = FreeStorage(destination, CargoClass.Dry);
			int coldStorage = FreeStorage(destination, CargoClass.Chilled);
			List<int> loads = new();
			int budget = Cash - RouteFor(truck, truck.town, destination).Cost - type.TripPremium;
			LineStatus blocked = LineStatus.NoFreight;

			foreach (Contract contract in _loadingOrder)
			{
				int order = contract.Id;
				OrderStatus status = Status(order);
				if ((status != OrderStatus.Accepted && status != OrderStatus.AtDepot) ||
				    BoardTown(order) != truck.town || NextStop(order) != destination ||
				    ReadyAt(order) > departure || contract.Volume > capacity)
					continue;

				if (!type.Supports(contract.CargoClass))
				{
					if (blocked == LineStatus.NoFreight)
						blocked = LineStatus.ReeferRequired;

					continue;
				}

				if (destination != contract.Destination)
				{
					bool chilled = contract.CargoClass == CargoClass.Chilled;
					if (contract.Volume > (chilled ? coldStorage : dryStorage))
					{
						if (chilled && blocked == LineStatus.NoFreight)
							blocked = LineStatus.ColdStorageFull;

						continue;
					}

					if (budget < HandlingFee)
					{
						if (blocked == LineStatus.NoFreight)
							blocked = LineStatus.NoCash;

						continue;
					}

					if (chilled)
						coldStorage -= contract.Volume;
					else
						dryStorage -= contract.Volume;

					budget -= HandlingFee;
				}

				capacity -= contract.Volume;
				loads.Add(order);
			}

			DispatchQuote quote = BuildQuote(truck, truck.town, destination, departure, loads);
			if (PastClockLimit(quote))
				return (quote, loads, LineStatus.ClockLimit);
			if (Cash < quote.Cost)
				return (quote, loads, LineStatus.NoCash);
			if (loads.Count == 0 && !truck.line.allowEmpty)
				return (quote, loads, blocked);

			return (quote, loads, LineStatus.Departed);
		}
	}
}
