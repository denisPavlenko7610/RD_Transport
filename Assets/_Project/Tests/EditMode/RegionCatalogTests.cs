using System;
using System.Linq;
using NUnit.Framework;
using RDTransport.Core;
using RDTransport.Infrastructure;
using UnityEngine;

namespace RDTransport.Tests
{
	[SetUpFixture]
	public sealed class RegionCatalogSetup
	{
		[OneTimeSetUp]
		public void LoadCatalog() => Region.Initialize(RegionCatalogAsset.LoadAlderCoast());
	}

	public sealed class RegionCatalogTests
	{
		[Test]
		public void RejectsDuplicateStringIds()
		{
			RegionCatalog.Document document = ReadDocument();
			document.trucks[1].id = document.trucks[0].id;
			Assert.That(() => RegionCatalog.Create(document), Throws.ArgumentException.With.Message.Contains("duplicate vehicle ID"));
		}

		[Test]
		public void RejectsAnUnreachableTown()
		{
			RegionCatalog.Document document = ReadDocument();
			string town = document.towns[0].id;
			document.roads = document.roads.Where(road => road.fromTown != town && road.toTown != town).ToArray();
			Assert.That(() => RegionCatalog.Create(document), Throws.ArgumentException.With.Message.Contains("unreachable towns"));
		}

		[Test]
		public void ReorderingAssetEntriesKeepsLegacySaveMappings()
		{
			RegionCatalog.Document document = ReadDocument();
			Array.Reverse(document.towns);
			Array.Reverse(document.trucks);
			Array.Reverse(document.contracts);
			RegionCatalog catalog = RegionCatalog.Create(document);
			Assert.That(catalog.Towns[0].Key, Is.EqualTo("alder-quay"));
			Assert.That(catalog.Trucks[5].Key, Is.EqualTo("express-van"));
			Assert.That(catalog.Contracts[0].Key, Is.EqualTo("packaged-imports-alder-quay-north-weir"));
			Assert.That(catalog.Contracts[0].Destination, Is.EqualTo(1));
		}

		private static RegionCatalog.Document ReadDocument() =>
			JsonUtility.FromJson<RegionCatalog.Document>(Resources.Load<TextAsset>(RegionCatalogAsset.AlderCoast).text);
	}
}
