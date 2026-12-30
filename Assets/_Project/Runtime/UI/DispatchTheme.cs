using RDTransport.Core;
using UnityEngine.UIElements;

namespace RDTransport.UI
{
	public enum ThemeChoice { Automatic, Light, Dark }

	/// <summary>Applies the light or dark color set. Automatic is light at dawn and by day, and dark at dusk and night.</summary>
	public sealed class DispatchTheme
	{
		private const string DarkClass = "theme-dark";

		private readonly VisualElement _root;

		public DispatchTheme(VisualElement root, ThemeChoice choice)
		{
			_root = root;
			Choice = choice;
		}

		public ThemeChoice Choice { get; set; }

		public void Apply(long tick) => _root.EnableInClassList(DarkClass, IsDark(Choice, DayClock.PhaseAt(tick)));

		public static bool IsDark(ThemeChoice choice, DayPhase phase) => choice switch
		{
			ThemeChoice.Light => false,
			ThemeChoice.Dark => true,
			_ => phase == DayPhase.Dusk || phase == DayPhase.Night
		};
	}
}
