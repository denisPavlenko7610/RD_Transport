using UnityEngine.UIElements;

namespace RDTransport.UI
{
	internal static class DispatchArt
	{
		private static readonly string[][] Roofs =
		{
			new[] { "sand-roof-nw", "sand-roof-ne", "sand-roof-sw", "sand-roof-se" },
			new[] { "slate-roof-nw", "slate-roof-ne", "slate-roof-sw", "slate-roof-se" }
		};

		private static readonly string[][] Facades =
		{
			new[] { "sand-bay-left", "sand-bay-right" },
			new[] { "sand-wall-left", "sand-wall-right" },
			new[] { "brick-bay-left", "brick-bay-right" },
			new[] { "brick-wall-left", "brick-wall-right" }
		};

		private static readonly (int Roof, int Facade)[] Landmarks =
		{
			(1, 0), (0, 1), (1, 2), (0, 3), (1, 3), (0, 2)
		};

		internal static VisualElement Landmark(int town)
		{
			(int roof, int facade) = Landmarks[town];
			VisualElement building = ArtElement("landmark");

			AddRow(building, Roofs[roof][0], Roofs[roof][1]);
			AddRow(building, Roofs[roof][2], Roofs[roof][3]);
			AddRow(building, Facades[facade][0], Facades[facade][1]);
			return building;
		}

		/// <summary>A single right-facing vehicle sprite. The USS class "vehicle-N" selects the texture and size.</summary>
		internal static VisualElement Vehicle(int type)
		{
			VisualElement icon = ArtElement("vehicle-art");
			SetVehicle(icon, type);
			return icon;
		}

		internal static void SetVehicle(VisualElement icon, int type)
		{
			for (int index = 0; index < 3; index++)
				icon.EnableInClassList("vehicle-" + index, index == type);
		}

		internal static VisualElement Tile(string style)
		{
			VisualElement tile = ArtElement("art-tile");
			tile.AddToClassList(style);
			return tile;
		}

		private static void AddRow(VisualElement parent, string left, string right)
		{
			VisualElement row = ArtElement("art-row");
			row.Add(Tile(left));
			row.Add(Tile(right));
			parent.Add(row);
		}

		private static VisualElement ArtElement(string style)
		{
			VisualElement element = new() { pickingMode = PickingMode.Ignore };
			element.AddToClassList(style);
			return element;
		}
	}
}
