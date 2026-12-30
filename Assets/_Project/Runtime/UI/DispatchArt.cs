using System;
using RDTransport.Core;
using UnityEngine;

namespace RDTransport.UI
{
	/// <summary>Project sprites: vehicles in 16 directions and goods on pallets. USS binds the sheets.</summary>
	internal static class DispatchArt
	{
		private const int Directions = 16;

		/// <summary>Direction used where a vehicle is shown on its own: facing right and slightly toward the viewer.</summary>
		private const int PortraitDirection = 1;

		private static readonly string[] Goods =
		{
			"imports", "grain", "tools", "paper", "salt", "seafood", "dairy", "produce", "ceramics", "glass", "machine"
		};

		/// <summary>Good shown for each contract, by contract ID.</summary>
		private static readonly string[] ContractGoods =
		{
			"imports", "grain", "tools", "machine", "ceramics", "salt", "grain", "paper",
			"tools", "imports", "glass", "paper", "seafood", "dairy", "produce", "dairy"
		};

		internal static SpriteCell Vehicle(int type)
		{
			SpriteCell cell = new("vehicle-art", 4, 4);
			SetVehicle(cell, type);
			cell.SetCell(PortraitDirection);
			return cell;
		}

		internal static void SetVehicle(SpriteCell cell, int type) => cell.SetSheet("vehicle-" + type);

		/// <summary>Turns a vehicle to a ground heading in clockwise degrees, where 0 is right and 90 is toward the viewer.</summary>
		internal static void SetHeading(SpriteCell cell, float degrees)
		{
			int direction = Mathf.RoundToInt(degrees * Directions / 360f);
			cell.SetCell((direction % Directions + Directions) % Directions);
		}

		/// <summary>The large three-quarter picture of a model for the shop.</summary>
		internal static SpriteCell Portrait(int type)
		{
			SpriteCell cell = new("truck-portrait", 4, 2);
			cell.SetSheet("portraits");

			// Semis fill less of their cell, so they get a larger one.
			cell.EnableInClassList("truck-portrait-long", type == Region.SemiTrailer || type == Region.ReeferSemi);
			cell.SetCell(type);
			return cell;
		}

		/// <summary>The picture of a traded good. The sheet starts with the goods of the catalog, in the same order.</summary>
		internal static SpriteCell TradeGood(int good)
		{
			SpriteCell cell = new("good-art", 4, 3);
			cell.SetSheet("goods");
			cell.SetCell(good);
			return cell;
		}

		internal static SpriteCell Good(int contract)
		{
			SpriteCell cell = new("good-art", 4, 3);
			cell.SetSheet("goods");
			cell.SetCell(Array.IndexOf(Goods, ContractGoods[contract]));
			return cell;
		}
	}
}
