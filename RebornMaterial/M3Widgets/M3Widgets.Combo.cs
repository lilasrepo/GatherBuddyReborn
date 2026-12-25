using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public static partial class M3Widgets
{
	private const int MaxEnumLabels = 512;

	public static float ComboHeight => M3.FitText(38f, 8f);

	private static float ComboTextInset => 12f * M3.Scale;
	private static float ComboChevronWidth => 24f * M3.Scale;

	private static readonly M3FrameCache<(int Count, float FontSize, float Widest)> _comboWidths = new(128);
	private static readonly M3FrameCache<string> _comboQueries = new(64);
	private static readonly List<int> _comboMatches = [];

	private static void ResetCombos()
	{
		_comboQueries.Clear();
		_comboPopupIds.Clear();
		_comboPreviews.Clear();
		_comboMatches.Clear();
		_comboWidths.Clear();
		_enumLabels.Clear();
		_enumValues.Clear();
	}

	public static float ComboWidthFor(string label)
	{
		return MathF.Ceiling(ImGui.CalcTextSize(label).X) + (ComboTextInset * 2f) + ComboChevronWidth + 1f;
	}

	public static bool Combo(string id, ref int index, IReadOnlyList<string> items, float width, string? emptyText = null, bool search = false, bool enabled = true, string? tooltip = null)
	{
		return ComboCore(id, ref index, items.Count, items, static (list, i) => list[i], width, emptyText, search, enabled, tooltip, null, null, null);
	}

	public static bool Combo(string id, ref int index, int count, Func<int, string> itemLabel, float width, string? emptyText = null, bool search = false, bool enabled = true, string? tooltip = null,
		Func<int, string?>? itemTooltip = null, Func<int, bool>? itemEnabled = null, Func<int, bool>? itemVisible = null)
	{
		return ComboCore(id, ref index, count, (itemLabel, itemTooltip, itemEnabled, itemVisible), static (st, i) => st.itemLabel(i), width, emptyText, search, enabled, tooltip,
			itemTooltip == null ? null : static (st, i) => st.itemTooltip!(i),
			itemEnabled == null ? null : static (st, i) => st.itemEnabled!(i),
			itemVisible == null ? null : static (st, i) => st.itemVisible!(i));
	}

	private static bool ComboCore<TState>(string id, ref int index, int count, TState state, Func<TState, int, string> itemLabel, float width, string? emptyText, bool search, bool enabled, string? tooltip,
		Func<TState, int, string?>? itemTooltip, Func<TState, int, bool>? itemEnabled, Func<TState, int, bool>? itemVisible)
	{
		var scale = M3.Scale;
		var label = index >= 0 && index < count ? itemLabel(state, index) : emptyText ?? string.Empty;

		using var idScope = ImRaii.PushId(id);
		var key = ImGui.GetID("##menu");
		var open = ImGui.IsPopupOpen("##menu");

		var opening = DrawDropdownField("##field", label, width, open, index < 0 || index >= count, null, enabled, tooltip);
		if (opening)
		{
			ImGui.OpenPopup("##menu");
		}

		var popupWidth = MathF.Max(width, 160f * scale);
		if (opening || open)
		{
			var fontSize = ImGui.GetFontSize();
			if (opening || !_comboWidths.TryGet(key, out var measured) || measured.Count != count || measured.FontSize != fontSize)
			{
				var widest = 0f;
				for (var i = 0; i < count; i++)
				{
					widest = MathF.Max(widest, ImGui.CalcTextSize(itemLabel(state, i)).X);
				}

				measured = (count, fontSize, widest);
				_comboWidths.Set(key, measured);
			}

			var scrollbar = count * MenuItemHeight > 360f * scale ? ImGui.GetStyle().ScrollbarSize : 0f;
			popupWidth = MathF.Max(popupWidth, measured.Widest + (56f * scale) + scrollbar);
		}

		popupWidth = MathF.Min(popupWidth, 560f * scale);
		if (open || opening)
		{
			ImGui.SetNextWindowSizeConstraints(new Vector2(popupWidth, 0f), new Vector2(popupWidth, 460f * scale));
		}

		using var menu = M3Menu.Begin("##menu");
		if (!menu.IsOpen)
		{
			return false;
		}

		var query = string.Empty;
		var pickFirst = false;
		if (search)
		{
			_ = _comboQueries.TryGet(key, out query);
			query ??= string.Empty;
			if (ImGui.IsWindowAppearing())
			{
				query = string.Empty;
				ImGui.SetKeyboardFocusHere();
			}

			var typing = ImGuiP.GetActiveID() == ImGui.GetID("##search");
			_ = SearchField("##search", "Search", ref query, ImGui.GetContentRegionAvail().X);
			pickFirst = typing && (ImGui.IsKeyPressed(ImGuiKey.Enter) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter));
			_comboQueries.Set(key, query);
			ImGui.Dummy(new Vector2(0f, M3.Space1));
		}

		_comboMatches.Clear();
		for (var i = 0; i < count; i++)
		{
			if (itemVisible?.Invoke(state, i) == false)
			{
				continue;
			}

			if (query.Length > 0 && !itemLabel(state, i).Contains(query, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}

			_comboMatches.Add(i);
		}

		if (_comboMatches.Count == 0)
		{
			M3Text.Draw(query.Length > 0 ? "No matches" : "Nothing to pick", M3TextStyle.Muted);
			return false;
		}

		if (pickFirst)
		{
			foreach (var match in _comboMatches)
			{
				if (itemEnabled?.Invoke(state, match) != false)
				{
					var changedFirst = index != match;
					index = match;
					ImGui.CloseCurrentPopup();
					return changedFirst;
				}
			}
		}

		var changed = false;

		var rowHeight = MenuItemHeight;
		var listHeight = MathF.Min(_comboMatches.Count * rowHeight, 360f * scale);
		using var list = ImRaii.Child("##items", new Vector2(0f, listHeight), false);
		if (!list)
		{
			return false;
		}

		if (ImGui.IsWindowAppearing() && index >= 0)
		{
			var row = _comboMatches.IndexOf(index);
			if (row >= 0)
			{
				ImGui.SetScrollY(MathF.Max(0f, (row - 2) * rowHeight));
			}
		}

		var clipper = ImGui.ImGuiListClipper();
		try
		{
			clipper.Begin(_comboMatches.Count, rowHeight);
			while (clipper.Step())
			{
				for (var row = clipper.DisplayStart; row < clipper.DisplayEnd; row++)
				{
					var i = _comboMatches[row];
					ImGui.PushID(i);
					var picked = MenuItemCore("##item", itemLabel(state, i), i == index, FontAwesomeIcon.None, itemEnabled?.Invoke(state, i) ?? true, null, itemTooltip?.Invoke(state, i), null, true);
					ImGui.PopID();
					if (picked)
					{
						if (i != index)
						{
							index = i;
							changed = true;
						}

						ImGui.CloseCurrentPopup();
					}
				}
			}
		}
		finally
		{
			clipper.End();
			clipper.Destroy();
		}

		return changed;
	}

	public static bool Combo<T>(string id, ref T value, float width, Func<T, string>? itemLabel = null, bool search = false, bool enabled = true, string? tooltip = null,
		Func<T, string?>? itemTooltip = null, Func<T, bool>? itemVisible = null)
		where T : struct, Enum
	{
		var values = EnumValues<T>.All;
		var index = Array.IndexOf(values, value);
		var unlisted = index < 0 ? itemLabel?.Invoke(value) ?? EnumLabel(value) : null;
		if (!ComboCore(id, ref index, values.Length, (values, itemLabel, itemTooltip, itemVisible),
			static (st, i) => st.itemLabel == null ? EnumValues<T>.Labels[i] : st.itemLabel(st.values[i]),
			width, unlisted, search, enabled, tooltip,
			itemTooltip == null ? null : static (st, i) => st.itemTooltip!(st.values[i]),
			null,
			itemVisible == null ? null : static (st, i) => st.itemVisible!(st.values[i])))
		{
			return false;
		}

		value = values[index];
		return true;
	}

	public static bool Combo(string id, Type enumType, ref Enum value, float width, Func<Enum, string>? itemLabel = null, bool search = false, bool enabled = true, string? tooltip = null)
	{
		var values = EnumValuesOf(enumType);
		var index = Array.IndexOf(values, value);
		var unlisted = index < 0 ? itemLabel?.Invoke(value) ?? EnumLabel(value) : null;
		if (!ComboCore(id, ref index, values.Length, (values, itemLabel), static (st, i) => st.itemLabel?.Invoke(st.values[i]) ?? EnumLabel(st.values[i]), width, unlisted, search, enabled, tooltip, null, null, null))
		{
			return false;
		}

		value = values[index];
		return true;
	}

	internal static bool DrawDropdownField(string id, string label, float width, bool open, bool placeholder, IDalamudTextureWrap? icon, bool enabled, string? tooltip)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var height = ComboHeight;

		var clicked = DisabledButton(id, new Vector2(MathF.Max(1f, width), height), enabled);
		var mouseOver = ImGui.IsItemHovered(MouseOverFlags) || M3Tooltip.ItemFocused();
		var hovered = IsHovered(enabled);
		var held = enabled && ImGui.IsItemActive();
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();
		var drawList = ImGui.GetWindowDrawList();
		var rounding = M3.ShapeSmall;
		var dim = enabled ? 1f : M3.DisabledContent;

		var fill = M3.Alpha(s.SurfaceContainerHighest, enabled ? 0.55f : 0.25f);
		if (hovered || held)
		{
			fill = M3.StateLayer(fill, s.OnSurface, hovered, held);
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		drawList.AddRectFilled(min, max, M3.U32(fill), rounding);
		drawList.AddRect(min, max, M3.U32(open ? s.Primary : s.Outline, (open ? 1f : 0.75f) * dim), rounding, ImDrawFlags.None, (open ? 2f : 1f) * scale);

		var x = min.X + ComboTextInset;
		if (icon != null)
		{
			var iconSize = MathF.Min(height - (12f * scale), ImGui.GetTextLineHeight() + (4f * scale));
			if (M3Draw.Texture(drawList, icon, new Vector2(x, min.Y + ((height - iconSize) * 0.5f)), iconSize, dim))
			{
				x += iconSize + (8f * scale);
			}
		}

		var display = M3Navigation.Truncate(label, MathF.Max(8f * scale, max.X - x - ComboChevronWidth - ComboTextInset));
		var textSize = ImGui.CalcTextSize(display);
		var textColor = placeholder ? s.OnSurfaceVariant : s.OnSurface;
		drawList.AddText(new Vector2(x, min.Y + ((height - textSize.Y) * 0.5f)), M3.TextU32(textColor, 0.95f * dim), display);

		var chevron = new Vector2(max.X - (16f * scale), min.Y + (height * 0.5f));
		var arm = 4.5f * scale;
		var chevronColor = M3.U32(s.OnSurfaceVariant, (hovered || open ? 1f : 0.8f) * dim);
		drawList.AddLine(chevron + new Vector2(-arm, -arm * 0.5f), chevron + new Vector2(0f, arm * 0.6f), chevronColor, 2f * scale);
		drawList.AddLine(chevron + new Vector2(0f, arm * 0.6f), chevron + new Vector2(arm, -arm * 0.5f), chevronColor, 2f * scale);
		M3Draw.FocusRing(min, max, rounding);

		if (mouseOver)
		{
			M3Tooltip.Show(tooltip ?? (display != label ? label : null));
		}

		return clicked;
	}

	private static class EnumValues<T> where T : struct, Enum
	{
		public static readonly T[] All = Enum.GetValues<T>();

		public static readonly string[] Labels = Array.ConvertAll(All, value => EnumLabel(value));
	}

	private static readonly Dictionary<Type, Enum[]> _enumValues = [];
	private static readonly Dictionary<Enum, string> _enumLabels = [];

	private static Enum[] EnumValuesOf(Type type)
	{
		if (!_enumValues.TryGetValue(type, out var values))
		{
			var raw = Enum.GetValues(type);
			values = new Enum[raw.Length];
			for (var i = 0; i < raw.Length; i++)
			{
				values[i] = (Enum)raw.GetValue(i)!;
			}

			_enumValues[type] = values;
		}

		return values;
	}

	public static string EnumLabel(Enum value)
	{
		if (_enumLabels.TryGetValue(value, out var cached))
		{
			return cached;
		}

		if (_enumLabels.Count >= MaxEnumLabels)
		{
			_enumLabels.Clear();
		}

		var name = value.ToString();
		var builder = new System.Text.StringBuilder(name.Length + 4);
		for (var i = 0; i < name.Length; i++)
		{
			var c = name[i];
			if (c == '_')
			{
				builder.Append(' ');
				continue;
			}

			if (i > 0 && builder.Length > 0 && builder[^1] != ' ')
			{
				var previous = name[i - 1];
				var nextIsLower = i + 1 < name.Length && char.IsLower(name[i + 1]);
				var wordStart = char.IsUpper(c) && (char.IsLower(previous) || char.IsDigit(previous) || (char.IsUpper(previous) && nextIsLower));
				var numberStart = char.IsDigit(c) && char.IsLetter(previous);
				if (wordStart || numberStart)
				{
					builder.Append(' ');
				}
			}

			builder.Append(c);
		}

		var label = builder.ToString();
		_enumLabels[value] = label;
		return label;
	}
}
