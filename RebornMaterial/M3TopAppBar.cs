using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public static class M3TopAppBar
{
	public static Scope Begin(string title, string? subtitle, int actionCount, in M3WindowBrand brand, float trailingWidth = 0f, float? gap = null, int minimumActions = 0, bool showClose = true, bool showPinned = false, bool showClickthrough = false, bool showMenu = false)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var width = MathF.Max(64f * scale, ImGui.GetContentRegionAvail().X);

		var shown = M3Widgets.WindowActionsThatFit(actionCount, brand, width - trailingWidth - (96f * scale), minimumActions, showClose, showPinned, showClickthrough, showMenu);
		var barSize = M3Widgets.WindowActionsSize(shown, brand, 0f, showClose, showPinned, showClickthrough, showMenu);
		var textWidth = MathF.Max(32f * scale, width - barSize.X - trailingWidth - (12f * scale));
		var padding = 4f * M3.PaddingScale;
		var lineGap = 2f * M3.PaddingScale;

		var titleFont = M3.HeadlineSmall;
		string clippedTitle;
		Vector2 titleSize;
		float titleFontSize;
		using (ImRaii.PushFont(titleFont))
		{
			clippedTitle = M3Navigation.Truncate(title, textWidth);
			titleSize = ImGui.CalcTextSize(clippedTitle);
			titleFontSize = ImGui.GetFontSize();
		}

		var subtitleFont = M3.SupportingFont;
		var clippedSubtitle = string.Empty;
		var subtitleSize = Vector2.Zero;
		var subtitleFontSize = 0f;
		if (!string.IsNullOrEmpty(subtitle))
		{
			using var font = ImRaii.PushFont(subtitleFont);
			clippedSubtitle = M3Navigation.Truncate(subtitle, textWidth);
			subtitleSize = ImGui.CalcTextSize(clippedSubtitle);
			subtitleFontSize = ImGui.GetFontSize();
		}

		var contentHeight = titleSize.Y + (subtitleSize.Y > 0f ? lineGap + subtitleSize.Y : 0f);

		var height = MathF.Max(barSize.Y + (4f * scale), (padding * 2f) + contentHeight);

		ImGui.Dummy(new Vector2(width, height));
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();
		var drawList = ImGui.GetWindowDrawList();
		var textTop = min.Y + ((height - contentHeight) * 0.5f);

		drawList.AddText(titleFont, titleFontSize, new Vector2(min.X, textTop), M3.TextU32(s.OnSurface, 0.98f), clippedTitle);

		if (clippedTitle != title && M3Draw.MouseOver(new Vector2(min.X, textTop), new Vector2(min.X + textWidth, textTop + titleSize.Y)))
		{
			M3Tooltip.Show(title);
		}

		if (subtitleSize.Y > 0f)
		{
			var subtitleY = textTop + titleSize.Y + lineGap;
			drawList.AddText(subtitleFont, subtitleFontSize, new Vector2(min.X, subtitleY), M3.TextU32(s.OnSurfaceVariant), clippedSubtitle);

			if (clippedSubtitle != subtitle && M3Draw.MouseOver(new Vector2(min.X, subtitleY), new Vector2(min.X + textWidth, subtitleY + subtitleSize.Y)))
			{
				M3Tooltip.Show(subtitle);
			}
		}

		return new Scope(min, max, shown, (height - barSize.Y) * 0.5f, max.X - barSize.X - trailingWidth, gap ?? M3.Space2);
	}

	public readonly struct Scope(Vector2 min, Vector2 max, int shownActions, float barTop, float trailingX, float gap) : IDisposable
	{
		public Vector2 Min => min;

		public Vector2 Max => max;

		public int ShownActions => shownActions;

		public float BarTop => barTop;

		public Vector2 TrailingPosition(float itemHeight)
		{
			return new Vector2(trailingX, min.Y + ((max.Y - min.Y - itemHeight) * 0.5f));
		}

		public void Dispose()
		{
			if (max.X <= min.X)
			{
				return;
			}

			ImGui.SetCursorScreenPos(new Vector2(min.X, max.Y));
			ImGui.GetWindowDrawList().AddLine(new Vector2(min.X, max.Y), max, M3.U32(M3.Scheme.OutlineVariant, 0.5f), 1f * M3.Scale);
			ImGui.Dummy(new Vector2(max.X - min.X, gap));
		}
	}
}
