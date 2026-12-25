using Dalamud.Interface.Utility.Raii;
using System.Runtime.InteropServices;
using System.Text;

namespace RebornMaterial;

public static class M3Layout
{
	public static Vector4 PanelBackground
		=> M3.Alpha(M3.Scheme.SurfaceContainerLowest, 0.92f);

	public static Vector4 SurfaceBackground
		=> M3.Alpha(M3.Scheme.SurfaceContainerLow, 0.88f);

	public static PanelScope PushPanelTheme()
	{
		var s = M3.Scheme;
		ImGui.PushStyleColor(ImGuiCol.ChildBg, SurfaceBackground);
		ImGui.PushStyleColor(ImGuiCol.Border, M3.Alpha(s.OutlineVariant, 0.6f));
		ImGui.PushStyleVar(ImGuiStyleVar.ChildBorderSize, 1f * M3.Scale);
		return new PanelScope(2, 1);
	}

	public struct PanelScope(int colors, int styleVars) : IDisposable
	{
		private bool _disposed;

		public void Dispose()
		{
			if (_disposed)
			{
				return;
			}

			_disposed = true;
			if (styleVars > 0)
			{
				ImGui.PopStyleVar(styleVars);
			}

			if (colors > 0)
			{
				ImGui.PopStyleColor(colors);
			}
		}
	}

	public readonly struct Row(float height)
	{
		private readonly float _top = ImGui.GetCursorScreenPos().Y;

		public void Place(float itemHeight)
			=> ImGui.SetCursorScreenPos(new Vector2(ImGui.GetCursorScreenPos().X, _top + ((height - itemHeight) * 0.5f)));

		public void Next(float itemHeight, float gap = -1f)
		{
			ImGui.SameLine(0f, gap < 0f ? M3.Space1 : gap);
			Place(itemHeight);
		}
	}

	public static void CenterInRow(float rowHeight, float itemHeight)
		=> ImGui.SetCursorPosY(ImGui.GetCursorPosY() + MathF.Max(0f, (rowHeight - itemHeight) * 0.5f));

	public static void RowText(string text, float rowHeight)
	{
		var size = ImGui.CalcTextSize(text);
		var min = ImGui.GetCursorScreenPos();
		ImGui.Dummy(new Vector2(size.X, rowHeight));
		ImGui.GetWindowDrawList().AddText(min + new Vector2(0f, (rowHeight - size.Y) * 0.5f), ImGui.GetColorU32(ImGuiCol.Text), text);
	}

	public static void RowText(string text, float rowHeight, M3TextStyle style)
	{
		using var scope = M3Text.Push(style);
		RowText(text, rowHeight);
	}

	public static void RowText(string text, float rowHeight, Vector4 color)
	{
		using var c = ImRaii.PushColor(ImGuiCol.Text, M3.TextColor(color));
		RowText(text, rowHeight);
	}

	public static void RowTextFixed(string text, float width, float rowHeight, Vector4? color = null)
	{
		var shown = M3Navigation.Truncate(text, MathF.Max(0f, width));
		var size = ImGui.CalcTextSize(shown);
		var min = ImGui.GetCursorScreenPos();
		ImGui.Dummy(new Vector2(width, rowHeight));
		ImGui.GetWindowDrawList().AddText(
			new Vector2(min.X, min.Y + ((rowHeight - size.Y) * 0.5f)),
			color.HasValue ? M3.TextU32(color.Value) : ImGui.GetColorU32(ImGuiCol.Text),
			shown);
	}

	public static void RowTextFixed(string text, float width, float rowHeight, M3TextStyle style)
	{
		using var scope = M3Text.Push(style);
		RowTextFixed(text, width, rowHeight);
	}

	public static void CenteredFixed(string text, float width, float rowHeight, Vector4? color = null)
	{
		var shown = M3Navigation.Truncate(text, MathF.Max(0f, width));
		var size = ImGui.CalcTextSize(shown);
		var min = ImGui.GetCursorScreenPos();
		ImGui.Dummy(new Vector2(width, rowHeight));
		ImGui.GetWindowDrawList().AddText(
			new Vector2(min.X + MathF.Max(0f, (width - size.X) * 0.5f), min.Y + ((rowHeight - size.Y) * 0.5f)),
			color.HasValue ? M3.TextU32(color.Value) : ImGui.GetColorU32(ImGuiCol.Text),
			shown);
	}

	public static void RightAlignedFixed(string text, float width, float rowHeight)
	{
		var shown = M3Navigation.Truncate(text, MathF.Max(0f, width));
		var size = ImGui.CalcTextSize(shown);
		var min = ImGui.GetCursorScreenPos();
		ImGui.Dummy(new Vector2(width, rowHeight));
		ImGui.GetWindowDrawList().AddText(
			new Vector2(min.X + MathF.Max(0f, width - size.X), min.Y + ((rowHeight - size.Y) * 0.5f)),
			ImGui.GetColorU32(ImGuiCol.Text),
			shown);
	}

	public static void ClippedDraw<T>(IReadOnlyList<T> items, Action<T> draw, float rowHeight)
	{
		var clipper = ImGui.ImGuiListClipper();
		try
		{
			clipper.Begin(items.Count, rowHeight);
			while (clipper.Step())
			{
				var end = Math.Min(clipper.DisplayEnd, items.Count);
				for (var i = clipper.DisplayStart; i < end; ++i)
				{
					draw(items[i]);
				}
			}
		}
		finally
		{
			clipper.End();
			clipper.Destroy();
		}
	}

	public static bool IconListRow(string id, uint iconId, string label, bool selected, float iconSize, string? trailing = null,
		Vector4? trailingColor = null)
	{
		var s = M3.Scheme;
		var height = iconSize + M3.Space2;
		var width = MathF.Max(1f, ImGui.GetContentRegionAvail().X);
		var min = ImGui.GetCursorScreenPos();
		var clicked = ImGui.InvisibleButton(id, new Vector2(width, height));
		var hovered = ImGui.IsItemHovered();
		var max = min + new Vector2(width, height);
		var drawList = ImGui.GetWindowDrawList();
		if (selected)
		{
			drawList.AddRectFilled(min, max, M3.U32(s.SecondaryContainer), M3.ShapeSmall);
		}
		else if (hovered)
		{
			drawList.AddRectFilled(min, max, M3.U32(s.OnSurface, M3.StateHover), M3.ShapeSmall);
		}

		if (hovered)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		M3Draw.FocusRing(min, max, M3.ShapeSmall);

		var iconMin = min + new Vector2(M3.Space1, (height - iconSize) * 0.5f);
		if (iconId > 0)
		{
			M3ActionIcon.Image(drawList, M3ActionIcon.GameIcon(iconId), iconMin, iconMin + new Vector2(iconSize), M3.ShapeExtraSmall);
		}

		var textY = min.Y + ((height - ImGui.GetTextLineHeight()) * 0.5f);
		var trailingSize = string.IsNullOrEmpty(trailing) ? 0f : ImGui.CalcTextSize(trailing).X;
		if (trailingSize > 0f)
		{
			drawList.AddText(new Vector2(max.X - M3.Space2 - trailingSize, textY), M3.TextU32(trailingColor ?? s.OnSurfaceVariant), trailing);
		}

		var textX = iconMin.X + iconSize + M3.Space2;
		var shown = M3Navigation.Truncate(label, MathF.Max(8f, max.X - textX - M3.Space2 - (trailingSize > 0f ? trailingSize + M3.Space2 : 0f)));
		drawList.AddText(new Vector2(textX, textY), M3.TextU32(selected ? s.OnSecondaryContainer : s.OnSurface), shown);
		if (!ReferenceEquals(shown, label) && (hovered || M3Tooltip.ItemFocused()))
		{
			M3Tooltip.Show(label);
		}

		return clicked;
	}

	public static string ReadClipboard()
	{
		try
		{
			return ImGui.GetClipboardText() ?? string.Empty;
		}
		catch
		{
			return string.Empty;
		}
	}

	public static string? GetActiveInputText(uint id)
	{
		if (id == 0 || ImGuiP.GetActiveID() != id)
		{
			return null;
		}

		var state = ImGuiP.GetInputTextState(id);
		if (state.IsNull)
		{
			return null;
		}

		if (state.CurLenW > 0)
		{
			var len = Math.Min(state.CurLenW, state.TextW.Size);
			if (len > 0)
			{
				return new string(MemoryMarshal.Cast<ushort, char>(state.TextW.AsSpan().Slice(0, len)));
			}
		}

		if (state.TextAIsValid && state.CurLenA > 0)
		{
			var len = Math.Min(state.CurLenA, state.TextA.Size);
			if (len > 0)
			{
				return Encoding.UTF8.GetString(state.TextA.AsSpan().Slice(0, len));
			}
		}

		return null;
	}

	public static float ActiveNumberFieldWidth(ref uint activeId, float currentWidth, bool steppers, string? unit = null)
	{
		var activeText = GetActiveInputText(activeId);
		if (activeText != null)
		{
			return MathF.Max(currentWidth, M3Widgets.NumberFieldWidth(activeText, steppers, unit));
		}

		if (activeId != 0)
		{
			activeId = 0;
		}

		return currentWidth;
	}

	public static void TrackActiveInput(ref uint activeId, uint prevActiveId)
	{
		var currentActiveId = ImGuiP.GetActiveID();
		if (currentActiveId != 0 && currentActiveId != prevActiveId && !ImGuiP.GetInputTextState(currentActiveId).IsNull)
		{
			activeId = currentActiveId;
		}
	}

	public static void DetailsPane(string label, Action drawHeader, Action drawDetails)
	{
		using var id = ImRaii.PushId(label);
		using var panel = M3Panel.Begin("##details", ImGui.GetContentRegionAvail(), false);
		if (!panel)
		{
			return;
		}

		using (ImRaii.Group())
		{
			drawHeader();
		}

		M3Widgets.Divider(4f);
		using var content = ImRaii.Child("##content", new Vector2(-1f, -1f), false, ImGuiWindowFlags.HorizontalScrollbar);
		if (content)
		{
			drawDetails();
		}
	}
}
