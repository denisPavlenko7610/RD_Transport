using System;
using RDTransport.Core;
using UnityEngine;

namespace RDTransport.Infrastructure
{
	public static class RegionCatalogAsset
	{
		public const string AlderCoast = "AlderCoastCatalog";

		public static RegionCatalog LoadAlderCoast()
		{
			TextAsset asset = Resources.Load<TextAsset>(AlderCoast);
			if (asset == null)
				throw new InvalidOperationException("The Alder Coast catalog asset is missing.");

			return RegionCatalog.Create(JsonUtility.FromJson<RegionCatalog.Document>(asset.text));
		}
	}
}
