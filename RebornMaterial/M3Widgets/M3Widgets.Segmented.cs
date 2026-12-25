using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public readonly record struct M3Segment(
	string Label,
	FontAwesomeIcon Icon = FontAwesomeIcon.None,
	string? Tooltip = null,
	Vector4? Accent = null);

public static partial class M3Widgets
{
	public static float SegmentedHeight => M3.FitText(32f, 6f);

	public static float SegmentedWidth(ReadOnlySpan<M3Segment> segments, ImFontPtr? labelFont = null)
	{
		var scale = M3.Scale;
		var widest = 0f;

		using var font = ImRaii.PushFont(labelFont.GetValueOrDefault(), labelFont.HasValue);
		foreach (var segment in segments)
		{
			var width = ImGui.CalcTextSize(segment.Label).X + (14f * scale * 2f);
			if (segment.Icon != FontAwesomeIcon.None)
			{
				width += M3Draw.MeasureIcon(segment.Icon).X + (6f * scale);
			}

			widest = MathF.Max(widest, width);
		}

		return widest * segments.Length;
	}

	public static int SegmentedButtons(string id, ReadOnlySpan<M3Segment> segments, int selectedIndex, float? width = null, ImFontPtr? labelFont = null, bool enabled = true)
	{
		if (segments.Length == 0)
		{
			return -1;
		}

		var s = M3.Scheme;
		var scale = M3.Scale;
		var height = SegmentedHeight;
		var total = MathF.Max(width ?? SegmentedWidth(segments, labelFont), segments.Length);
		var segmentWidth = total / segments.Length;
		var rounding = height * 0.5f;
		var origin = ImGui.GetCursorScreenPos();
		var drawList = ImGui.GetWindowDrawList();
		var dim = enabled ? 1f : M3.DisabledContent;
		var result = -1;

		using var idScope = ImRaii.PushId(id);

		for (var i = 0; i < segments.Length; i++)
		{
			var segment = segments[i];
			var selected = i == selectedIndex;
			var segmentMin = new Vector2(origin.X + (segmentWidth * i), origin.Y);

			ImGui.SetCursorScreenPos(segmentMin);
			ImGui.PushID(i);
			var clicked = DisabledButton("##segment", new Vector2(segmentWidth, height), enabled);
			ImGui.PopID();
			if (clicked && !selected)
			{
				result = i;
			}

			var mouseOver = ImGui.IsItemHovered(MouseOverFlags) || M3Tooltip.ItemFocused();
			var hovered = IsHovered(enabled);
			var held = enabled && ImGui.IsItemActive();
			var segmentMax = segmentMin + new Vector2(segmentWidth, height);
			var hasAccent = segment.Accent.HasValue;
			var customRoles = hasAccent ? M3.CustomColor(segment.Accent!.Value, harmonize: false) : default;
			var selectedFill = hasAccent ? customRoles.Container : s.SecondaryContainer;
			var selectedContent = hasAccent ? customRoles.OnContainer : s.OnSecondaryContainer;
			var tone = enabled ? (hasAccent ? customRoles.Color : s.Primary) : M3.Alpha(s.OnSurface, M3.DisabledContent);

			var corners = segments.Length == 1 ? ImDrawFlags.RoundCornersAll
				: i == 0 ? ImDrawFlags.RoundCornersLeft
				: i == segments.Length - 1 ? ImDrawFlags.RoundCornersRight
				: ImDrawFlags.RoundCornersNone;

			if (selected)
			{
				drawList.AddRectFilled(segmentMin, segmentMax,
					enabled ? M3.U32(selectedFill, 0.95f) : M3.U32(s.OnSurface, M3.DisabledContainer), rounding, corners);
			}

			if (hovered || held)
			{
				drawList.AddRectFilled(segmentMin, segmentMax,
					M3.U32(selected ? tone : s.OnSurface, held ? M3.StatePressed : M3.StateHover), rounding, corners);
			}

			if (hovered)
			{
				ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
			}

			var content = selected ? (enabled ? selectedContent : M3.Alpha(s.OnSurface, M3.DisabledContent))
				: enabled ? (hovered ? s.OnSurface : s.OnSurfaceVariant)
				: M3.Alpha(s.OnSurface, M3.DisabledContent);
			var iconSize = segment.Icon == FontAwesomeIcon.None ? Vector2.Zero : M3Draw.MeasureIcon(segment.Icon);
			var gap = segment.Icon == FontAwesomeIcon.None ? 0f : 6f * scale;
			string label;

			using (ImRaii.PushFont(labelFont.GetValueOrDefault(), labelFont.HasValue))
			{
				var pad = 14f * scale;
				label = M3Navigation.Truncate(segment.Label, MathF.Max(0f, segmentWidth - (pad * 2f) - iconSize.X - gap + 1f));
				var textSize = ImGui.CalcTextSize(label);
				var cursorX = MathF.Max(segmentMin.X + MathF.Min(pad, segmentWidth * 0.5f), segmentMin.X + ((segmentWidth - iconSize.X - gap - textSize.X) * 0.5f));
				drawList.PushClipRect(segmentMin, segmentMax, true);

				if (segment.Icon != FontAwesomeIcon.None)
				{
					M3Draw.Icon(drawList, segment.Icon, new Vector2(cursorX, segmentMin.Y + ((height - iconSize.Y) * 0.5f)), content);
					cursorX += iconSize.X + gap;
				}

				drawList.AddText(new Vector2(cursorX, segmentMin.Y + ((height - textSize.Y) * 0.5f)), M3.TextU32(content), label);
				drawList.PopClipRect();
			}

			if (i > 0)
			{
				drawList.AddLine(segmentMin + new Vector2(0f, 1f * scale), new Vector2(segmentMin.X, segmentMax.Y - (1f * scale)),
					M3.U32(s.Outline, 0.55f * dim), 1f * scale);
			}

			M3Draw.FocusRing(segmentMin, segmentMax, corners == ImDrawFlags.RoundCornersNone ? 0f : rounding, corners);

			if (mouseOver)
			{
				M3Tooltip.Show(segment.Tooltip ?? (label != segment.Label ? segment.Label : null));
			}
		}

		drawList.AddRect(origin, origin + new Vector2(total, height), M3.U32(s.Outline, 0.65f * dim),
			rounding, ImDrawFlags.RoundCornersAll, 1f * scale);

		ImGui.SetCursorScreenPos(origin);
		ImGui.Dummy(new Vector2(total, height));
		return result;
	}
}
