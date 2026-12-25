using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public readonly record struct M3ListItemResult(bool Clicked, bool DoubleClicked, bool RightClicked, bool Hovered)
{
	public static implicit operator bool(M3ListItemResult result)
	{
		return result.Clicked;
	}
}

public static class M3List
{
	public static float OneLineHeight => M3.FitText(40f, 6f);

	public static float TwoLineHeight => MathF.Max(M3.FitText(56f, 8f), (ImGui.GetTextLineHeight() * 2f) + (12f * M3.Scale));

	public static M3ListItemResult Item(string id, string headline, string? supporting = null, bool selected = false, FontAwesomeIcon leadingIcon = FontAwesomeIcon.None,
		IDalamudTextureWrap? leadingTexture = null, string? trailingText = null, FontAwesomeIcon trailingIcon = FontAwesomeIcon.None, bool enabled = true, bool spanColumns = false,
		float? width = null, string? tooltip = null, Vector4? accent = null)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var twoLine = !string.IsNullOrEmpty(supporting);
		var height = twoLine ? TwoLineHeight : OneLineHeight;
		var start = ImGui.GetCursorScreenPos();
		var available = MathF.Max(1f, width ?? ImGui.GetContentRegionAvail().X);
		var contentRight = start.X + available;
		var dim = enabled ? 1f : M3.DisabledContent;
		var drawList = ImGui.GetWindowDrawList();

		bool clicked;
		Vector2 min;
		Vector2 max;
		bool hovered;
		bool held;
		if (spanColumns)
		{
			var selectedFill = M3.Alpha(accent ?? s.SecondaryContainer, 0.85f);
			using (ImRaii.PushId(id))
			using (ImRaii.PushColor(ImGuiCol.Header, selectedFill)
				.Push(ImGuiCol.HeaderHovered, selected ? M3.StateLayer(selectedFill, s.OnSurface, true, false) : M3.Alpha(s.OnSurface, M3.StateHover))
				.Push(ImGuiCol.HeaderActive, M3.Alpha(s.OnSurface, M3.StatePressed)))
			using (ImRaii.Disabled(!enabled))
			{
				clicked = ImGui.Selectable("##item", selected, ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowItemOverlap, new Vector2(0f, height)) && enabled;
			}

			min = ImGui.GetItemRectMin();
			max = ImGui.GetItemRectMax();
			hovered = enabled && ImGui.IsItemHovered();
			held = enabled && ImGui.IsItemActive();
			M3Draw.FocusRing(min, max, M3.ShapeSmall);
		}
		else
		{
			using (ImRaii.PushStyle(ImGuiStyleVar.DisabledAlpha, 1f, !enabled))
			using (ImRaii.Disabled(!enabled))
			{
				clicked = ImGui.InvisibleButton(id, new Vector2(available, height)) && enabled;
			}

			min = ImGui.GetItemRectMin();
			max = ImGui.GetItemRectMax();
			hovered = enabled && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
			held = enabled && ImGui.IsItemActive();
			var rounding = M3.ShapeSmall;
			if (selected)
			{
				drawList.AddRectFilled(min, max, M3.U32(accent ?? s.SecondaryContainer, 0.85f * dim), rounding);
			}

			if (hovered || held)
			{
				drawList.AddRectFilled(min, max, M3.U32(s.OnSurface, held ? M3.StatePressed : M3.StateHover), rounding);
			}

			M3Draw.FocusRing(min, max, rounding);
		}

		var doubleClicked = hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);
		var rightClicked = enabled && (ImGui.IsItemClicked(ImGuiMouseButton.Right) || (ImGui.IsItemFocused() && ImGui.IsKeyPressed(ImGuiKey.Menu)));
		if (hovered)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		var x = min.X + (12f * scale);
		var right = MathF.Min(max.X, contentRight) - (12f * scale);
		var selectedContent = selected && accent.HasValue ? M3.ContentOn(accent.Value) : s.OnSecondaryContainer;
		var lead = selected ? selectedContent : s.OnSurfaceVariant;
		if (M3Draw.Usable(leadingTexture))
		{
			var size = MathF.Min(height - (8f * scale), twoLine ? 40f * scale : 24f * scale);
			if (M3Draw.Texture(drawList, leadingTexture, new Vector2(x, min.Y + ((height - size) * 0.5f)), size, dim))
			{
				x += size + (12f * scale);
			}
		}
		else if (leadingIcon != FontAwesomeIcon.None)
		{
			var iconSize = M3Draw.MeasureIcon(leadingIcon);
			M3Draw.Icon(drawList, leadingIcon, new Vector2(x, min.Y + ((height - iconSize.Y) * 0.5f)), M3.Alpha(lead, dim));
			x += MathF.Max(iconSize.X, 20f * scale) + (12f * scale);
		}

		if (trailingIcon != FontAwesomeIcon.None)
		{
			var iconSize = M3Draw.MeasureIcon(trailingIcon);
			right -= iconSize.X;
			M3Draw.Icon(drawList, trailingIcon, new Vector2(right, min.Y + ((height - iconSize.Y) * 0.5f)), M3.Alpha(s.OnSurfaceVariant, dim));
			right -= 8f * scale;
		}

		if (!string.IsNullOrEmpty(trailingText))
		{
			var size = ImGui.CalcTextSize(trailingText);
			right -= size.X;
			drawList.AddText(new Vector2(right, min.Y + ((height - size.Y) * 0.5f)), M3.TextU32(s.OnSurfaceVariant, dim), trailingText);
			right -= 12f * scale;
		}

		var room = MathF.Max(8f * scale, right - x);
		var title = M3Navigation.Truncate(headline, room);
		var lineHeight = ImGui.GetTextLineHeight();
		var headColor = selected ? selectedContent : s.OnSurface;
		var subShown = twoLine ? M3Navigation.Truncate(supporting!, room) : string.Empty;
		if (twoLine)
		{
			var gap = 2f * scale;
			var top = min.Y + ((height - (lineHeight * 2f) - gap) * 0.5f);
			drawList.AddText(new Vector2(x, top), M3.TextU32(headColor, dim), title);
			drawList.AddText(new Vector2(x, top + lineHeight + gap), M3.TextU32(s.OnSurfaceVariant, dim), subShown);
		}
		else
		{
			drawList.AddText(new Vector2(x, min.Y + ((height - lineHeight) * 0.5f)), M3.TextU32(headColor, dim), title);
		}

		if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled) || M3Tooltip.ItemFocused())
		{
			if (tooltip != null)
			{
				M3Tooltip.Show(tooltip);
			}
			else if (!ReferenceEquals(title, headline) || (twoLine && !ReferenceEquals(subShown, supporting)))
			{
				if (twoLine)
				{
					M3Tooltip.ShowRich(headline, supporting!);
				}
				else
				{
					M3Tooltip.Show(headline);
				}
			}
		}

		return new M3ListItemResult(clicked, doubleClicked, rightClicked, hovered);
	}

	public static bool ApplySelection<T>(ISet<T> selection, T item, bool clicked, bool allowMultiple = true)
	{
		if (!clicked)
		{
			return false;
		}

		if (allowMultiple && ImGui.GetIO().KeyCtrl)
		{
			if (!selection.Remove(item))
			{
				selection.Add(item);
			}

			return true;
		}

		selection.Clear();
		selection.Add(item);
		return true;
	}
}
