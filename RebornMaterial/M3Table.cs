using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public static class M3Table
{
	public const ImGuiTableFlags StandardFlags = ImGuiTableFlags.BordersInnerH
		| ImGuiTableFlags.RowBg
		| ImGuiTableFlags.SizingFixedFit
		| ImGuiTableFlags.PadOuterX;

	public const string ColumnVisibilityPopupId = "##m3_col_vis";

	public static Scope PushStyle()
	{
		var s = M3.Scheme;
		ImGui.PushStyleColor(ImGuiCol.TableHeaderBg, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor(ImGuiCol.TableBorderStrong, M3.Alpha(s.OutlineVariant, 0.6f));
		ImGui.PushStyleColor(ImGuiCol.TableBorderLight, M3.Alpha(s.OutlineVariant, 0.35f));
		return new Scope(3);
	}

	public static void Header(string text, string? tooltip = null, bool center = true)
	{
		using (ImRaii.PushColor(ImGuiCol.Text, M3.TextColor(M3.Scheme.OnSurfaceVariant)))
		{
			if (center)
			{
				Center(ImGui.CalcTextSize(text).X);
			}

			ImGui.TextUnformatted(text);
		}

		if (tooltip != null)
		{
			M3Tooltip.Hovered(tooltip);
		}
	}

	public static void HeadersRow(float tableMinX, float tableMaxX, string popupId = ColumnVisibilityPopupId)
	{
		var headerMinY = ImGui.GetCursorScreenPos().Y;
		ImGui.TableHeadersRow();
		var headerMaxY = MathF.Max(ImGui.GetCursorScreenPos().Y, headerMinY + ImGui.GetFrameHeight());
		CheckHeaderRightClick(tableMinX, tableMaxX, headerMinY, headerMaxY, popupId);
	}

	public static void OpenColumnVisibility(string popupId = ColumnVisibilityPopupId)
	{
		ImGui.OpenPopup(popupId);
	}

	public static bool ColumnVisibilityButton(string id, bool hasHidden = false, string popupId = ColumnVisibilityPopupId, string tooltip = "Choose columns")
	{
		var pressed = M3Widgets.IconButton(id, FontAwesomeIcon.Columns, tooltip, hasHidden ? M3ButtonStyle.Tonal : M3ButtonStyle.Text);
		if (pressed)
		{
			ImGui.OpenPopup(popupId);
		}

		return pressed;
	}

	public static void CheckHeaderRightClick(float tableMinX, float tableMaxX, float headerMinY, float headerMaxY, string popupId = ColumnVisibilityPopupId)
	{
		if (ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem)
		 && ImGui.IsMouseHoveringRect(new Vector2(tableMinX, headerMinY), new Vector2(tableMaxX, headerMaxY), clip: true)
		 && ImGui.IsMouseClicked(ImGuiMouseButton.Right))
		{
			ImGui.OpenPopup(popupId);
		}
	}

	public static void DrawColumnVisibilityPopup(string tableKey, ReadOnlySpan<(string Key, string Label)> columns,
		M3TableColumnVisibility visibility, string popupId = ColumnVisibilityPopupId)
	{
		if (!ImGui.IsPopupOpen(popupId))
		{
			return;
		}

		DrawColumnVisibilityPopup(columns,
			key => visibility.IsVisible(tableKey, key),
			(key, visible) => visibility.SetVisible(tableKey, key, visible),
			visibility.HasHidden(tableKey),
			() => visibility.Reset(tableKey),
			popupId);
	}

	public static void DrawColumnVisibilityPopup(ReadOnlySpan<(string Key, string Label)> columns, Func<string, bool> isVisible,
		Action<string, bool> setVisible, bool hasHidden, Action? resetAll = null, string popupId = ColumnVisibilityPopupId)
	{
		using var popup = M3Menu.Begin(popupId);
		if (!popup.IsOpen)
		{
			return;
		}

		M3Menu.Heading("Columns");
		foreach (var (key, label) in columns)
		{
			var visible = isVisible(key);
			using var colId = ImRaii.PushId(key);
			if (M3Widgets.LabeledCheckbox(label, ref visible))
			{
				setVisible(key, visible);
			}
		}

		if (hasHidden && resetAll != null)
		{
			M3Menu.Divider();
			if (M3Widgets.MenuItem("##col_show_all", "Show all columns", false, FontAwesomeIcon.Eye))
			{
				resetAll();
				ImGui.CloseCurrentPopup();
			}
		}
	}

	public static void CenteredText(string text, Vector4? color = null)
	{
		Center(ImGui.CalcTextSize(text).X);
		using var textColor = ImRaii.PushColor(ImGuiCol.Text, M3.TextColor(color ?? M3.Scheme.OnSurface));
		ImGui.TextUnformatted(text);
	}

	public static void Progress(float fraction, string? text = null, Vector4? tone = null, float height = 0f)
	{
		var s = M3.Scheme;
		height = float.IsFinite(height) && height > 0f ? height : ImGui.GetTextLineHeight();
		ImGui.Dummy(new Vector2(MathF.Max(1f, ImGui.GetContentRegionAvail().X), height));
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();
		var drawList = ImGui.GetWindowDrawList();
		var rounding = height * 0.5f;
		drawList.AddRectFilled(min, max, M3.U32(s.SurfaceContainerHighest), rounding);

		fraction = float.IsNaN(fraction) ? 0f : Math.Clamp(fraction, 0f, 1f);
		if (fraction > 0f)
		{
			drawList.AddRectFilled(min, new Vector2(float.Lerp(min.X, max.X, fraction), max.Y), M3.U32(tone ?? s.Primary, 0.45f), rounding);
		}

		if (!string.IsNullOrEmpty(text))
		{
			var textSize = ImGui.CalcTextSize(text);
			drawList.PushClipRect(min, max, true);
			drawList.AddText(min + ((max - min - textSize) * 0.5f), M3.TextU32(s.OnSurface), text);
			drawList.PopClipRect();
		}
	}

	private static void Center(float width)
	{
		var offset = (ImGui.GetContentRegionAvail().X - width) * 0.5f;
		if (offset > 0f)
		{
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + offset);
		}
	}

	public readonly struct Scope(int colors) : IDisposable
	{
		public void Dispose()
		{
			if (colors > 0)
			{
				ImGui.PopStyleColor(colors);
			}
		}
	}
}

public sealed class M3TableColumnVisibility(IDictionary<string, HashSet<string>> storage, Action? onChanged = null)
{
	public bool IsVisible(string tableKey, string columnKey)
		=> !storage.TryGetValue(tableKey, out var hidden) || !hidden.Contains(columnKey);

	public void SetVisible(string tableKey, string columnKey, bool visible)
	{
		if (visible)
		{
			if (storage.TryGetValue(tableKey, out var hidden) && hidden.Remove(columnKey))
			{
				if (hidden.Count == 0)
				{
					storage.Remove(tableKey);
				}

				onChanged?.Invoke();
			}
		}
		else
		{
			if (!storage.TryGetValue(tableKey, out var hidden))
			{
				hidden = new HashSet<string>(StringComparer.Ordinal);
				storage[tableKey] = hidden;
			}

			if (hidden.Add(columnKey))
			{
				onChanged?.Invoke();
			}
		}
	}

	public bool HasHidden(string tableKey)
		=> storage.TryGetValue(tableKey, out var hidden) && hidden.Count > 0;

	public void Reset(string tableKey)
	{
		if (storage.Remove(tableKey))
		{
			onChanged?.Invoke();
		}
	}
}
