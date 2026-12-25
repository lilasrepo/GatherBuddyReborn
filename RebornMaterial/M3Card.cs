using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public static class M3CardHost
{
	private const int MaxTrackedCards = 512;

	private static readonly M3FrameCache<float> _measuredHeights = new(MaxTrackedCards);

	public static float PreviousHeight(string id)
	{
		return PreviousHeight(ImGui.GetID(id));
	}

	public static float PreviousHeight(uint id)
	{
		return _measuredHeights.TryGet(id, out var height) ? height : 0f;
	}

	public static void RecordHeight(string id, float height)
	{
		RecordHeight(ImGui.GetID(id), height);
	}

	public static void RecordHeight(uint id, float height)
	{
		_measuredHeights.Set(id, height);
	}

	public static void Reset()
	{
		_measuredHeights.Clear();
		M3Card.ResetDepth();
	}
}

public enum M3CardStyle
{
	Outlined,

	Filled,

	Elevated,
}

public static class M3Card
{
	internal static int Depth { get; private set; }

	internal static void Enter()
	{
		Depth++;
	}

	internal static void Leave()
	{
		if (Depth > 0)
		{
			Depth--;
		}
	}

	internal static void ResetDepth()
	{
		Depth = 0;
	}

	internal static void RestoreDepth(int depth)
	{
		Depth = Math.Max(0, depth);
	}

	public static float ContentInset => M3Style.Spacing(16f, 10f);
	public static float RightInset => M3Style.Spacing(16f, 10f);
	public static float TopPadding => M3Style.Spacing(14f, 8f);
	public static float BottomPadding => M3Style.Spacing(14f, 8f);
	public static float Gap => M3Style.Spacing(10f, 6f);
	public static float Margin => M3Style.Spacing(8f, 4f);

	public static Scope Begin(string id, string? title = null, FontAwesomeIcon icon = FontAwesomeIcon.None, Vector4? accent = null, M3CardStyle style = M3CardStyle.Filled, string? subtitle = null)
	{
		var scale = M3.Scale;
		var tone = accent ?? M3.Scheme.Primary;

		var key = ImGui.GetID(id);
		var min = ImGui.GetCursorScreenPos();
		var width = MathF.Max(64f * scale, ImGui.GetContentRegionAvail().X);
		var cursorY = min.Y + TopPadding;
		var drawList = ImGui.GetWindowDrawList();
		var split = Depth == 0 && drawList.Splitter.Count <= 1;

		if (split)
		{
			drawList.ChannelsSplit(2);
			drawList.ChannelsSetCurrent(1);
		}
		else
		{
			var previous = M3CardHost.PreviousHeight(key);
			if (previous > 0f)
			{
				var max = new Vector2(min.X + width, min.Y + previous);
				Paint(drawList, min, max, tone, style, M3Draw.MouseOver(min, max, true));
			}
		}

		if (!string.IsNullOrEmpty(title))
		{
			var textX = min.X + ContentInset;

			if (icon != FontAwesomeIcon.None)
			{
				M3Draw.Icon(drawList, icon, new Vector2(textX, cursorY + (1f * scale)), tone);
				textX += M3Draw.MeasureIcon(icon).X + (10f * scale);
			}

			var titleRoom = MathF.Max(24f * scale, min.X + width - RightInset - textX);
			string shownTitle;
			Vector2 titleSize;
			using (ImRaii.PushFont(M3.TitleMedium))
			{
				shownTitle = M3Navigation.Truncate(title, titleRoom);
				titleSize = ImGui.CalcTextSize(shownTitle);
				drawList.AddText(new Vector2(textX, cursorY), M3.TextU32(M3.Scheme.OnSurface, 0.98f), shownTitle);
			}

			if (!ReferenceEquals(shownTitle, title) && M3Draw.MouseOver(new Vector2(textX, cursorY), new Vector2(textX + titleSize.X, cursorY + titleSize.Y)))
			{
				M3Tooltip.Show(title);
			}

			cursorY += titleSize.Y + (4f * scale);

			if (!string.IsNullOrEmpty(subtitle))
			{
				cursorY = M3Draw.WrappedText(subtitle,
					new Vector2(min.X + ContentInset, cursorY),
					MathF.Max(32f * scale, width - ContentInset - RightInset),
					M3.Scheme.OnSurfaceVariant) + (4f * scale);
			}

			cursorY += Gap - (4f * scale);
		}

		var inset = ContentInset;
		if (inset > 0f)
		{
			ImGui.Indent(inset);
		}

		PushContentWrap(min.X + width);
		ImGui.SetCursorScreenPos(new Vector2(min.X + inset, cursorY));
		Enter();
		return new Scope(key, min, width, inset, drawList, tone, style, split);
	}

	public static void PushContentWrap(float cardRightScreenX)
	{
		var localX = cardRightScreenX - RightInset - ImGui.GetWindowPos().X + ImGui.GetScrollX();
		ImGui.PushTextWrapPos(MathF.Max(1f, localX));
	}

	public static void Paint(ImDrawListPtr drawList, Vector2 min, Vector2 max, Vector4 accent, M3CardStyle style, bool hovered)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var rounding = M3.ShapeMedium;

		var fill = style switch
		{
			M3CardStyle.Outlined => M3.Alpha(hovered ? s.SurfaceContainerLow : s.SurfaceContainerLowest, 0.35f),
			M3CardStyle.Elevated => hovered ? s.SurfaceContainer : s.SurfaceContainerLow,
			_ => M3.Alpha(hovered ? s.SurfaceContainer : s.SurfaceContainerLow, 0.92f),
		};

		if (style == M3CardStyle.Elevated)
		{
			M3Draw.Elevation(drawList, min, max, rounding, 2);
		}

		drawList.AddRectFilled(min, max, M3.U32(fill), rounding);
		drawList.AddRect(min, max, M3.U32(s.OutlineVariant, hovered ? 0.85f : 0.55f), rounding, ImDrawFlags.None, 1f * scale);

		var railTop = min.Y + (2f * scale);
		var railBottom = max.Y - (2f * scale);
		M3Draw.AccentRail(drawList, min.X + (2f * scale), 3f * scale, railTop, railBottom,
			M3.Alpha(accent, hovered ? 0.95f : 0.8f),
			M3Draw.ResolveFade(80f, 0.35f, railBottom - railTop));
	}

	public struct Scope(uint id, Vector2 min, float width, float indent, ImDrawListPtr drawList, Vector4 accent, M3CardStyle style, bool split) : IDisposable
	{
		private bool _disposed;

		public void Dispose()
		{
			if (_disposed || width <= 0f)
			{
				return;
			}

			_disposed = true;

			Leave();

			var scale = M3.Scale;
			var contentBottom = ImGui.GetCursorScreenPos().Y;

			ImGui.PopTextWrapPos();
			if (indent > 0f)
			{
				ImGui.Unindent(indent);
			}

			var bottom = MathF.Max(contentBottom + BottomPadding, min.Y + (40f * scale));
			M3CardHost.RecordHeight(id, bottom - min.Y);

			if (split)
			{
				var max = new Vector2(min.X + width, bottom);
				drawList.ChannelsSetCurrent(0);
				Paint(drawList, min, max, accent, style, M3Draw.MouseOver(min, max, true));
				drawList.ChannelsMerge();
			}

			ImGui.SetCursorScreenPos(new Vector2(min.X, bottom + Margin));
			ImGui.Dummy(new Vector2(width, 0f));
		}
	}
}

public static class M3ExpandableCard
{
	public static Scope Begin(string id, string title, ref bool expanded, FontAwesomeIcon icon = FontAwesomeIcon.None, Vector4? accent = null, string? badge = null, Vector4? badgeAccent = null, string? trailing = null)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var tone = accent ?? s.Primary;

		var key = ImGui.GetID(id);
		var min = ImGui.GetCursorScreenPos();
		var width = MathF.Max(64f * scale, ImGui.GetContentRegionAvail().X);
		var headerHeight = M3Style.Density == M3Density.Tight ? M3.FitText(36f, 8f) : M3.FitText(48f, 12f);
		var drawList = ImGui.GetWindowDrawList();
		var split = M3Card.Depth == 0 && drawList.Splitter.Count <= 1;

		bool toggled;
		uint chevronId;
		using (ImRaii.PushId(id))
		{
			toggled = ImGui.InvisibleButton("##header", new Vector2(width, headerHeight));
			chevronId = ImGui.GetID("##chevron");
		}

		if (toggled)
		{
			expanded = !expanded;
		}

		if (split)
		{
			drawList.ChannelsSplit(2);
			drawList.ChannelsSetCurrent(1);
		}
		else
		{
			var previousHeight = expanded ? MathF.Max(M3CardHost.PreviousHeight(key), headerHeight) : headerHeight;
			Paint(drawList, min, new Vector2(min.X + width, min.Y + previousHeight), tone, expanded);
		}

		var hovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
		var held = ImGui.IsItemActive();
		if (hovered)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		var progress = M3Motion.Approach(chevronId, expanded ? 1f : 0f, M3Motion.EmphasisedDuration);

		if (hovered || held)
		{
			drawList.AddRectFilled(min, new Vector2(min.X + width, min.Y + headerHeight),
				M3.U32(s.OnSurface, held ? M3.StatePressed : M3.StateHover), M3.ShapeMedium);
		}

		var textX = min.X + M3Card.ContentInset;
		if (icon != FontAwesomeIcon.None)
		{
			var iconSize = M3Draw.MeasureIcon(icon);
			M3Draw.Icon(drawList, icon, new Vector2(textX, min.Y + ((headerHeight - iconSize.Y) * 0.5f)), tone);
			textX += iconSize.X + (12f * scale);
		}

		var chevronCenter = new Vector2(min.X + width - M3Card.RightInset - (8f * scale), min.Y + (headerHeight * 0.5f));

		var contentRight = chevronCenter.X - (20f * scale);
		var badgePadding = new Vector2(8f, 3f) * scale;
		var badgeSize = Vector2.Zero;
		var badgeFont = M3.LabelSmall;
		var badgeFontSize = 0f;
		if (!string.IsNullOrEmpty(badge))
		{
			using var bf = ImRaii.PushFont(badgeFont);
			badgeFontSize = ImGui.GetFontSize();
			badgeSize = ImGui.CalcTextSize(badge) + (badgePadding * 2f);
		}

		var badgeRoom = badgeSize.X > 0f ? badgeSize.X + (10f * scale) : 0f;
		var trailingSize = string.IsNullOrEmpty(trailing) ? Vector2.Zero : ImGui.CalcTextSize(trailing);
		var trailingRoom = trailingSize.X > 0f ? trailingSize.X + (16f * scale) : 0f;

		string shownTitle;
		Vector2 titlePos;
		Vector2 titleSize;
		using (ImRaii.PushFont(M3.TitleMedium))
		{
			var titleRoom = MathF.Max(0f, contentRight - textX - badgeRoom);
			var fullTitleWidth = ImGui.CalcTextSize(title).X;
			if (fullTitleWidth > titleRoom - trailingRoom)
			{
				trailingRoom = 0f;
			}

			var fitRoom = MathF.Max(0f, titleRoom - trailingRoom);
			shownTitle = fullTitleWidth <= fitRoom ? title : M3Navigation.Truncate(title, fitRoom);
			titleSize = ReferenceEquals(shownTitle, title) ? new Vector2(fullTitleWidth, ImGui.GetTextLineHeight()) : ImGui.CalcTextSize(shownTitle);
			titlePos = new Vector2(textX, min.Y + ((headerHeight - titleSize.Y) * 0.5f));
			drawList.AddText(titlePos, M3.TextU32(expanded ? s.OnSurface : M3.Alpha(s.OnSurface, 0.88f)), shownTitle);
			textX += titleSize.X + (10f * scale);
		}

		if (!ReferenceEquals(shownTitle, title) && M3Draw.MouseOver(titlePos, titlePos + titleSize))
		{
			M3Tooltip.Show(title);
		}

		if (!string.IsNullOrEmpty(badge) && textX + badgeSize.X <= contentRight + (4f * scale))
		{
			var badgeTone = badgeAccent ?? tone;
			var badgeMin = new Vector2(textX, min.Y + ((headerHeight - badgeSize.Y) * 0.5f));
			drawList.AddRectFilled(badgeMin, badgeMin + badgeSize, M3.U32(badgeTone, 0.18f), M3.ShapeFull);
			drawList.AddText(badgeFont, badgeFontSize, badgeMin + badgePadding, M3.TextU32(badgeTone, 0.95f), badge);
		}

		if (trailingRoom > 0f && trailing is not null)
		{
			drawList.AddText(new Vector2(contentRight - trailingSize.X, min.Y + ((headerHeight - trailingSize.Y) * 0.5f)),
				M3.TextU32(s.OnSurfaceVariant, 0.85f), trailing);
		}

		M3Draw.Chevron(drawList, chevronCenter, progress, M3.Alpha(s.OnSurfaceVariant, hovered ? 1f : 0.8f), 5f * scale, 2f * scale);
		M3Draw.FocusRing(min, new Vector2(min.X + width, min.Y + headerHeight), M3.ShapeMedium);

		var indent = 0f;
		if (expanded)
		{
			indent = M3Card.ContentInset;
			if (indent > 0f)
			{
				ImGui.Indent(indent);
			}

			M3Card.PushContentWrap(min.X + width);

			drawList.AddLine(
				new Vector2(min.X + indent, min.Y + headerHeight),
				new Vector2(min.X + width - M3Card.RightInset, min.Y + headerHeight),
				M3.U32(s.OutlineVariant, 0.5f), 1f * scale);

			ImGui.SetCursorScreenPos(new Vector2(min.X + indent, min.Y + headerHeight));
			ImGui.Dummy(new Vector2(0f, M3Card.Gap));
			M3Card.Enter();
		}
		else
		{
			ImGui.SetCursorScreenPos(new Vector2(min.X, min.Y + headerHeight));
		}

		return new Scope(key, min, width, indent, expanded, drawList, tone, split);
	}

	private static void Paint(ImDrawListPtr drawList, Vector2 min, Vector2 max, Vector4 accent, bool expanded)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var rounding = M3.ShapeMedium;
		var hovered = M3Draw.MouseOver(min, max, true);
		var fill = expanded
			? M3.Alpha(s.SurfaceContainerLow, 0.95f)
			: M3.Alpha(s.SurfaceContainerLowest, hovered ? 0.85f : 0.65f);

		drawList.AddRectFilled(min, max, M3.U32(fill), rounding);
		drawList.AddRect(min, max, M3.U32(s.OutlineVariant, expanded ? 0.8f : 0.5f), rounding, ImDrawFlags.None, 1f * scale);

		if (expanded)
		{
			var railTop = min.Y + (2f * scale);
			var railBottom = max.Y - (2f * scale);
			M3Draw.AccentRail(drawList, min.X + (2f * scale), 3f * scale, railTop, railBottom,
				M3.Alpha(accent, 0.9f), M3Draw.ResolveFade(80f, 0.35f, railBottom - railTop));
		}
	}

	public struct Scope(uint id, Vector2 min, float width, float indent, bool expanded, ImDrawListPtr drawList, Vector4 accent, bool split) : IDisposable
	{
		private bool _disposed;

		public readonly bool Expanded => expanded;

		public void Dispose()
		{
			if (_disposed || width <= 0f)
			{
				return;
			}

			_disposed = true;

			var contentBottom = ImGui.GetCursorScreenPos().Y;

			if (expanded)
			{
				M3Card.Leave();
				ImGui.PopTextWrapPos();
			}

			if (indent > 0f)
			{
				ImGui.Unindent(indent);
			}

			var bottom = contentBottom + (expanded ? M3Card.BottomPadding : 0f);
			M3CardHost.RecordHeight(id, bottom - min.Y);

			if (split)
			{
				drawList.ChannelsSetCurrent(0);
				Paint(drawList, min, new Vector2(min.X + width, bottom), accent, expanded);
				drawList.ChannelsMerge();
			}

			ImGui.SetCursorScreenPos(new Vector2(min.X, bottom + M3Card.Margin));
			ImGui.Dummy(new Vector2(width, 0f));
		}
	}
}
