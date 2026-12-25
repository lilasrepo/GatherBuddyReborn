namespace RebornMaterial;

public static partial class M3Gallery
{
	[Flags]
	private enum GalleryLayers
	{
		None = 0,
		Terrain = 1,
		Water = 2,
		Buildings = 4,
		Props = 8,
	}

	private static readonly string[] _multiItems = ["Tank", "Healer", "Melee", "Ranged", "Caster"];
	private static readonly HashSet<int> _multiSelected = [0, 1];
	private static readonly HashSet<int> _listSelected = [1];
	private static readonly string[] _listItems = ["Savage plan", "Ultimate plan", "Extreme plan", "Normal plan"];
	private static readonly (string Id, string Trailing)[] _listMeta =
	[
		("##gallery_list_0", "3 steps"),
		("##gallery_list_1", "6 steps"),
		("##gallery_list_2", "9 steps"),
		("##gallery_list_3", "12 steps"),
	];
	private static readonly (string Id, string Label)[] _extraSmallButtons =
	[
		("##button_xs_Navigate", "Navigate"),
		("##button_xs_Blacklist", "Blacklist"),
		("##button_xs_Show all", "Show all"),
	];
	private static GalleryLayers _layers = GalleryLayers.Terrain | GalleryLayers.Water;
	private static int _customComboIndex;
	private static string _clearable = "Clear me";
	private static string _price = "1200";
	private static string _note = "Short note";
	private static string _password = "hunter2";
	private static string _area = "A longer description.\nIt spans several lines.";
	private static bool _switchIcons = true;
	private static bool _checkError;

	private static void DrawButtonSizes()
	{
		Heading("Extra small buttons", isNew: true);
		var flow = new M3Flow(M3.Space2, RowWidth);
		foreach (var (id, label) in _extraSmallButtons)
		{
			flow.Next(M3Widgets.ButtonWidth(FontAwesomeIcon.None, label, M3ButtonSize.ExtraSmall));
			if (M3Widgets.Button(id, label, M3ButtonStyle.Tonal, size: M3ButtonSize.ExtraSmall))
			{
				Pressed(label);
			}
		}

		flow.Next(M3Widgets.IconButtonSizeFor(M3ButtonSize.ExtraSmall));
		if (M3Widgets.IconButton("##button_xs_icon", FontAwesomeIcon.Plus, "Add", M3ButtonStyle.Tonal, diameter: M3Widgets.IconButtonSizeFor(M3ButtonSize.ExtraSmall)))
		{
			Pressed("Add");
		}

		Caption("For table rows and toolbars, where the standard 40 height is too tall.");
	}

	private static void DrawSelectionAdditions()
	{
		Heading("Switch icons and checkbox errors", isNew: true);
		_ = M3Widgets.Switch("##gallery_switch_icons", ref _switchIcons, icons: true);
		ImGui.SameLine(0f, M3.Space3);
		_ = M3Widgets.LabeledCheckbox("Required option##gallery_check_error", ref _checkError, error: !_checkError);
		Caption("The switch shows a cross when off. The checkbox draws in the error color until it is checked.");
	}

	private static void DrawInputAdditions(float width)
	{
		Heading("Custom and multi-select combos", isNew: true);
		using (var combo = M3Widgets.BeginCombo("##gallery_custom_combo", _multiItems[_customComboIndex], width))
		{
			if (combo.IsOpen)
			{
				for (var i = 0; i < _multiItems.Length; i++)
				{
					ImGui.PushID(i);
					if (M3Widgets.ComboItem("##item", _multiItems[i], i == _customComboIndex, icon: FontAwesomeIcon.User))
					{
						_customComboIndex = i;
					}

					ImGui.PopID();
				}
			}
		}

		Caption("BeginCombo takes any content. ComboItem draws a standard row.");
		ImGui.Dummy(new Vector2(0f, M3.Space1));
		_ = M3Widgets.MultiCombo("##gallery_multi_combo", _multiItems, _multiSelected, width);
		ImGui.Dummy(new Vector2(0f, M3.Space1));
		_ = M3Widgets.ComboFlags("##gallery_flags_combo", ref _layers, width);
		Caption("Multi-select combos stay open while you pick. The flags combo lists each single-bit enum value.");

		Heading("Text field options", isNew: true);
		_ = M3Widgets.TextField("##gallery_clearable", "Clearable", ref _clearable, width, new M3TextFieldOptions { Clearable = true });
		ImGui.Dummy(new Vector2(0f, M3.Space2));
		_ = M3Widgets.TextField("##gallery_price", "Price", ref _price, width, new M3TextFieldOptions { Suffix = "gil", Flags = ImGuiInputTextFlags.CharsDecimal });
		ImGui.Dummy(new Vector2(0f, M3.Space2));
		_ = M3Widgets.TextField("##gallery_note", "Note", ref _note, width, new M3TextFieldOptions { MaxLength = 40, ShowCounter = true, Supporting = "Shown on the list." });
		ImGui.Dummy(new Vector2(0f, M3.Space2));
		_ = M3Widgets.TextField("##gallery_secret", "Password", ref _password, width, new M3TextFieldOptions { Password = true });

		Heading("Text area", isNew: true);
		_ = M3Widgets.TextArea("##gallery_area", "Description", ref _area, new Vector2(width, 0f), 512, showCounter: true);
	}

	private static void DrawListItems()
	{
		Heading("List items", isNew: true);
		var width = MathF.Min(RowWidth, 420f * M3.Scale);
		for (var i = 0; i < _listItems.Length; i++)
		{
			var result = M3List.Item(_listMeta[i].Id, _listItems[i], i % 2 == 0 ? "Edited today" : null, _listSelected.Contains(i),
				FontAwesomeIcon.Clipboard, trailingText: _listMeta[i].Trailing, width: width);
			_ = M3List.ApplySelection(_listSelected, i, result.Clicked);
			if (result.DoubleClicked)
			{
				Pressed(_listItems[i]);
			}
		}

		Caption("Click selects one item, Ctrl+click adds to the selection, double-click opens it.");
	}
}
