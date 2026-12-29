using UnityEngine.UIElements;

namespace RDTransport.UI
{
	/// <summary>Shows one cell of a sprite sheet. The size comes from the cell class and the sheet texture from the sheet class.</summary>
	internal sealed class SpriteCell : VisualElement
	{
		private readonly VisualElement _sheet;
		private readonly int _columns;
		private string _sheetClass;

		internal SpriteCell(string cellClass, int columns, int rows)
		{
			_columns = columns;
			pickingMode = PickingMode.Ignore;
			AddToClassList("sprite-cell");
			AddToClassList(cellClass);
			_sheet = Ui.Div(this, "sprite-sheet");
			_sheet.pickingMode = PickingMode.Ignore;
			_sheet.style.width = Length.Percent(columns * 100);
			_sheet.style.height = Length.Percent(rows * 100);
		}

		internal void SetSheet(string sheetClass)
		{
			if (_sheetClass == sheetClass)
				return;

			if (_sheetClass != null)
				_sheet.RemoveFromClassList(_sheetClass);

			_sheet.AddToClassList(sheetClass);
			_sheetClass = sheetClass;
		}

		internal void SetCell(int index)
		{
			_sheet.style.left = Length.Percent(-100 * (index % _columns));
			_sheet.style.top = Length.Percent(-100 * (index / _columns));
		}
	}
}
