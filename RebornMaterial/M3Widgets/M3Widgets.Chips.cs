using System.Globalization;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public static partial class M3Widgets
{
	private static readonly string[] BadgeCounts = CreateBadgeCounts();
	private static string? _lastRemoveLabel;
	private static string _lastRemoveTooltip = string.Empty;

	private static string[] CreateBadgeCounts()
	{
		var table = new string[1000];
		for (var i = 0; i < table.Length; i++)
		{
			table[i] = i.ToString(CultureInfo.InvariantCulture);
		}

		return table;
	}
	public static float ChipHeight => M3.FitText(32f, 6f);

	public static float ChipWidth(string label, FontAwesomeIcon icon = FontAwesomeIcon.None, FontAwesomeIcon trailingIcon = FontAwesomeIcon.None, IDalamudTextureWrap? texture = null)
	{
		var scale = M3.Scale;
		var width = ImGui.CalcTextSize(label).X + (16f * scale * 2f);
		var iconWidth = IconSlotWidth(icon, texture);
		if (iconWidth > 0f)
		{
			width += iconWidth + (8f * scale);
		}

		if (trailingIcon != FontAwesomeIcon.None)
		{
			width += M3Draw.MeasureIcon(trailingIcon).X + (8f * scale);
		}

		return width;
	}

	public static bool Chip(string id, string label, bool selected, FontAwesomeIcon icon = FontAwesomeIcon.None, string? tooltip = null, Vector4? accent = null, FontAwesomeIcon trailingIcon = FontAwesomeIcon.None, bool enabled = true, IDalamudTextureWrap? texture = null)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var height = ChipHeight;
		var iconWidth = IconSlotWidth(icon, texture);
		var gap = iconWidth > 0f ? 8f * scale : 0f;
		var trailingSize = trailingIcon == FontAwesomeIcon.None ? Vector2.Zero : M3Draw.MeasureIcon(trailingIcon);
		var trailingWidth = trailingIcon == FontAwesomeIcon.None ? 0f : trailingSize.X + (8f * scale);
		var textSize = ImGui.CalcTextSize(label);
		var width = textSize.X + (16f * scale * 2f) + (iconWidth > 0f ? iconWidth + (8f * scale) : 0f) + trailingWidth;
		var size = new Vector2(width, height);
		var tone = accent ?? s.Primary;

		var pressed = DisabledButton(id, size, enabled);
		var mouseOver = ImGui.IsItemHovered(MouseOverFlags) || M3Tooltip.ItemFocused();
		var hovered = IsHovered(enabled);
		var held = enabled && ImGui.IsItemActive();
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();
		var drawList = ImGui.GetWindowDrawList();
		var rounding = M3.ShapeSmall;

		var container = selected ? s.SecondaryContainer : M3.Alpha(s.Surface, 0f);
		var content = selected ? s.OnSecondaryContainer : s.OnSurfaceVariant;
		var outline = selected ? (Vector4?)null : M3.Alpha(s.Outline, 0.8f);
		if (!enabled)
		{
			container = selected ? M3.Alpha(s.OnSurface, M3.DisabledContainer) : container;
			content = M3.Alpha(s.OnSurface, M3.DisabledContent);
			tone = content;
			outline = selected ? null : M3.Alpha(s.OnSurface, M3.DisabledContainer);
		}
		else if (hovered || held)
		{
			container = container.W > 0f
				? M3.StateLayer(container, content, hovered, held)
				: M3.Alpha(s.OnSurface, held ? M3.StatePressed : M3.StateHover);
		}

		M3Draw.Container(drawList, min, max, container, rounding, outline, 1f);

		var cursorX = min.X + ((size.X - (iconWidth + gap + textSize.X + trailingWidth)) * 0.5f);

		if (iconWidth > 0f)
		{
			DrawIconSlot(drawList, icon, texture, cursorX, min.Y, height, selected ? tone : content, enabled ? 1f : M3.DisabledContent);
			cursorX += iconWidth + gap;
		}

		drawList.AddText(new Vector2(cursorX, min.Y + ((height - textSize.Y) * 0.5f)), M3.TextU32(content), label);

		if (trailingIcon != FontAwesomeIcon.None)
		{
			M3Draw.Icon(drawList, trailingIcon,
				new Vector2(cursorX + textSize.X + (8f * scale), min.Y + ((height - trailingSize.Y) * 0.5f)), content);
		}

		M3Draw.FocusRing(min, max, rounding);

		if (hovered)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		if (mouseOver)
		{
			M3Tooltip.Show(tooltip);
		}

		return pressed;
	}

	public static Vector2 PillSize(string label, FontAwesomeIcon icon = FontAwesomeIcon.None)
	{
		var scale = M3.Scale;
		var width = ImGui.CalcTextSize(label).X + (12f * scale * 2f);
		width += icon == FontAwesomeIcon.None
			? (6f * scale) + (6f * scale)
			: M3Draw.MeasureIcon(icon).X + (6f * scale);
		return new Vector2(width, M3.FitText(24f, 3f));
	}

	public static bool Pill(string id, string label, Vector4 accent, FontAwesomeIcon icon = FontAwesomeIcon.None, string? tooltip = null, bool interactive = false, bool enabled = true)
	{
		var scale = M3.Scale;
		var textSize = ImGui.CalcTextSize(label);
		var iconSize = icon == FontAwesomeIcon.None ? Vector2.Zero : M3Draw.MeasureIcon(icon);
		var width = textSize.X + (12f * scale * 2f) + (icon == FontAwesomeIcon.None ? 12f * scale : iconSize.X + (6f * scale));
		var size = new Vector2(width, M3.FitText(24f, 3f));
		var dim = enabled ? 1f : M3.DisabledContent;

		var clicked = false;
		if (interactive)
		{
			clicked = DisabledButton(id, size, enabled);
		}
		else
		{
			ImGui.Dummy(size);
		}

		var mouseOver = ImGui.IsItemHovered(MouseOverFlags) || (interactive && M3Tooltip.ItemFocused());
		var hovered = enabled && ImGui.IsItemHovered(ActiveHoverFlags);
		var highlight = interactive && hovered;
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();
		var drawList = ImGui.GetWindowDrawList();
		var rounding = size.Y * 0.5f;

		if (highlight)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		drawList.AddRectFilled(min, max, M3.U32(accent, (highlight ? 0.20f : 0.13f) * dim), rounding);
		drawList.AddRect(min, max, M3.U32(accent, (highlight ? 0.62f : 0.40f) * dim), rounding, ImDrawFlags.None, 1f * scale);

		var cursorX = min.X + (12f * scale);
		if (icon == FontAwesomeIcon.None)
		{
			var radius = 3f * scale;
			drawList.AddCircleFilled(new Vector2(cursorX + radius, min.Y + (size.Y * 0.5f)), radius, M3.U32(accent, dim), 12);
			cursorX += (radius * 2f) + (6f * scale);
		}
		else
		{
			M3Draw.Icon(drawList, icon, new Vector2(cursorX, min.Y + ((size.Y - iconSize.Y) * 0.5f)), M3.Alpha(accent, dim));
			cursorX += iconSize.X + (6f * scale);
		}

		drawList.AddText(new Vector2(cursorX, min.Y + ((size.Y - textSize.Y) * 0.5f)), M3.TextU32(M3.Scheme.OnSurface, 0.95f * dim), label);

		if (interactive)
		{
			M3Draw.FocusRing(min, max, rounding);
		}

		if (mouseOver)
		{
			M3Tooltip.Show(tooltip);
		}

		return clicked;
	}

	public static Vector2 PillSize(string label, IDalamudTextureWrap? texture)
	{
		var scale = M3.Scale;
		var height = M3.FitText(24f, 3f);
		var width = ImGui.CalcTextSize(label).X + (12f * scale * 2f);
		width += M3Draw.Usable(texture) ? height - (6f * scale) : 12f * scale;
		return new Vector2(width, height);
	}

	public static bool Pill(string id, string label, Vector4 accent, IDalamudTextureWrap? texture, string? tooltip = null, bool interactive = false, bool enabled = true)
	{
		var scale = M3.Scale;
		var usable = M3Draw.Usable(texture);
		var height = M3.FitText(24f, 3f);
		var textSize = ImGui.CalcTextSize(label);
		var width = textSize.X + (12f * scale * 2f) + (usable ? height - (6f * scale) : 12f * scale);
		var size = new Vector2(width, height);
		var dim = enabled ? 1f : M3.DisabledContent;

		var clicked = false;
		if (interactive)
		{
			clicked = DisabledButton(id, size, enabled);
		}
		else
		{
			ImGui.Dummy(size);
		}

		var mouseOver = ImGui.IsItemHovered(MouseOverFlags) || (interactive && M3Tooltip.ItemFocused());
		var hovered = enabled && ImGui.IsItemHovered(ActiveHoverFlags);
		var highlight = interactive && hovered;
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();
		var drawList = ImGui.GetWindowDrawList();
		var rounding = size.Y * 0.5f;

		if (highlight)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		drawList.AddRectFilled(min, max, M3.U32(accent, (highlight ? 0.20f : 0.13f) * dim), rounding);
		drawList.AddRect(min, max, M3.U32(accent, (highlight ? 0.62f : 0.40f) * dim), rounding, ImDrawFlags.None, 1f * scale);

		var cursorX = min.X + (12f * scale);
		if (!usable)
		{
			var radius = 3f * scale;
			drawList.AddCircleFilled(new Vector2(cursorX + radius, min.Y + (size.Y * 0.5f)), radius, M3.U32(accent, dim), 12);
			cursorX += (radius * 2f) + (6f * scale);
		}
		else
		{
			var iconSize = size.Y - (6f * scale);
			cursorX = min.X + (6f * scale);
			M3Draw.Texture(drawList, texture, new Vector2(cursorX, min.Y + (3f * scale)), iconSize, dim);
			cursorX += iconSize + (6f * scale);
		}

		drawList.AddText(new Vector2(cursorX, min.Y + ((size.Y - textSize.Y) * 0.5f)), M3.TextU32(M3.Scheme.OnSurface, 0.95f * dim), label);

		if (interactive)
		{
			M3Draw.FocusRing(min, max, rounding);
		}

		if (mouseOver)
		{
			M3Tooltip.Show(tooltip);
		}

		return clicked;
	}

	private static float InputChipRemoveWidth => ChipHeight;

	public static float InputChipWidth(string label, FontAwesomeIcon icon = FontAwesomeIcon.None)
	{
		var scale = M3.Scale;
		var width = (12f * scale) + ImGui.CalcTextSize(label).X + InputChipRemoveWidth;
		if (icon != FontAwesomeIcon.None)
		{
			width += M3Draw.MeasureIcon(icon).X + (8f * scale);
		}

		return width;
	}

	public static bool InputChip(string id, string label, out bool removed, FontAwesomeIcon icon = FontAwesomeIcon.None, string? tooltip = null, Vector4? accent = null, bool enabled = true)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var height = ChipHeight;
		var removeWidth = height;
		var textSize = ImGui.CalcTextSize(label);
		var iconSize = icon == FontAwesomeIcon.None ? Vector2.Zero : M3Draw.MeasureIcon(icon);
		var width = (12f * scale) + textSize.X + removeWidth + (icon == FontAwesomeIcon.None ? 0f : iconSize.X + (8f * scale));
		var tone = enabled ? accent ?? s.Primary : M3.Alpha(s.OnSurface, M3.DisabledContent);

		using var idScope = ImRaii.PushId(id);
		ImGui.BeginGroup();
		var pressed = DisabledButton("##body", new Vector2(width - removeWidth, height), enabled);
		var bodyMouseOver = ImGui.IsItemHovered(MouseOverFlags);
		var bodyHovered = IsHovered(enabled);
		var bodyHeld = enabled && ImGui.IsItemActive();
		var bodyFocused = ImGui.IsItemFocused();
		var bodyTipFocus = bodyFocused && M3Tooltip.ItemFocused();
		var min = ImGui.GetItemRectMin();
		var max = min + new Vector2(width, height);

		ImGui.SameLine(0f, 0f);
		removed = DisabledButton("##remove", new Vector2(removeWidth, height), enabled);
		var removeMouseOver = ImGui.IsItemHovered(MouseOverFlags);
		var removeHovered = IsHovered(enabled);
		var removeHeld = enabled && ImGui.IsItemActive();
		var removeMin = ImGui.GetItemRectMin();
		var removeMax = ImGui.GetItemRectMax();
		var removeFocused = ImGui.IsItemFocused();
		var removeTipFocus = removeFocused && M3Tooltip.ItemFocused();
		ImGui.EndGroup();

		var drawList = ImGui.GetWindowDrawList();
		var rounding = M3.ShapeSmall;
		var content = enabled ? s.OnSurfaceVariant : M3.Alpha(s.OnSurface, M3.DisabledContent);
		var outline = enabled ? M3.Alpha(s.Outline, 0.8f) : M3.Alpha(s.OnSurface, M3.DisabledContainer);

		var container = M3.Alpha(s.Surface, 0f);
		if (bodyHovered || bodyHeld)
		{
			container = M3.Alpha(s.OnSurface, bodyHeld ? M3.StatePressed : M3.StateHover);
		}

		M3Draw.Container(drawList, min, max, container, rounding, outline, 1f);

		var cursorX = min.X + (12f * scale);
		if (icon != FontAwesomeIcon.None)
		{
			M3Draw.Icon(drawList, icon, new Vector2(cursorX, min.Y + ((height - iconSize.Y) * 0.5f)), tone);
			cursorX += iconSize.X + (8f * scale);
		}

		drawList.AddText(new Vector2(cursorX, min.Y + ((height - textSize.Y) * 0.5f)), M3.TextU32(content), label);

		var removeCenter = removeMin + (new Vector2(removeWidth, height) * 0.5f);
		if (removeHovered || removeHeld)
		{
			drawList.AddCircleFilled(removeCenter, height * 0.36f, M3.U32(s.OnSurface, removeHeld ? M3.StatePressed : M3.StateHover), 24);
		}

		var arm = 4f * scale;
		var crossColor = M3.U32(removeHovered ? s.OnSurface : content);
		drawList.AddLine(removeCenter - new Vector2(arm, arm), removeCenter + new Vector2(arm, arm), crossColor, 1.5f * scale);
		drawList.AddLine(removeCenter + new Vector2(-arm, arm), removeCenter + new Vector2(arm, -arm), crossColor, 1.5f * scale);

		if (bodyFocused && ImGui.GetIO().NavVisible)
		{
			var gap = 2f * scale;
			drawList.AddRect(min - new Vector2(gap), max + new Vector2(gap), M3.U32(s.Secondary), rounding + gap, ImDrawFlags.RoundCornersAll, 2.5f * scale);
		}
		else if (removeFocused && ImGui.GetIO().NavVisible)
		{
			var gap = 2f * scale;
			drawList.AddRect(removeMin - new Vector2(gap), removeMax + new Vector2(gap), M3.U32(s.Secondary), (height * 0.5f) + gap, ImDrawFlags.RoundCornersAll, 2.5f * scale);
		}

		if (bodyHovered || removeHovered)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		if ((removeMouseOver || removeTipFocus) && enabled)
		{
			if (_lastRemoveLabel != label)
			{
				_lastRemoveLabel = label;
				_lastRemoveTooltip = $"Remove {label}";
			}

			M3Tooltip.Show(_lastRemoveTooltip);
		}
		else if (bodyMouseOver || bodyTipFocus || removeMouseOver)
		{
			M3Tooltip.Show(tooltip);
		}

		return pressed;
	}

	public static Vector2 BadgeSize(string? text)
	{
		var scale = M3.Scale;
		if (string.IsNullOrEmpty(text))
		{
			return new Vector2(6f, 6f) * scale;
		}

		using var font = ImRaii.PushFont(M3.LabelSmall);
		var textSize = ImGui.CalcTextSize(text);
		var height = MathF.Max(16f * scale, textSize.Y + (2f * scale));
		return new Vector2(MathF.Max(height, textSize.X + (8f * scale)), height);
	}

	public static string BadgeCount(int count)
	{
		return count > 999 ? "999+" : count >= 0 ? BadgeCounts[count] : count.ToString(CultureInfo.InvariantCulture);
	}

	public static void Badge(string? text = null, Vector4? color = null)
	{
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();
		var scale = M3.Scale;
		if (string.IsNullOrEmpty(text))
		{
			var dot = new Vector2(6f, 6f) * scale;
			BadgeAtCore(new Vector2(max.X - (dot.X * 0.5f), min.Y + (dot.Y * 0.5f)), text, color, dot, Vector2.Zero);
			return;
		}

		using var font = ImRaii.PushFont(M3.LabelSmall);
		var textSize = ImGui.CalcTextSize(text);
		var height = MathF.Max(16f * scale, textSize.Y + (2f * scale));
		var size = new Vector2(MathF.Max(height, textSize.X + (8f * scale)), height);
		BadgeAtCore(new Vector2(max.X - (size.X * 0.5f), min.Y + (size.Y * 0.5f)), text, color, size, textSize);
	}

	public static void BadgeAt(Vector2 center, string? text = null, Vector4? color = null)
	{
		var scale = M3.Scale;
		if (string.IsNullOrEmpty(text))
		{
			BadgeAtCore(center, text, color, new Vector2(6f, 6f) * scale, Vector2.Zero);
			return;
		}

		using var font = ImRaii.PushFont(M3.LabelSmall);
		var textSize = ImGui.CalcTextSize(text);
		var height = MathF.Max(16f * scale, textSize.Y + (2f * scale));
		var size = new Vector2(MathF.Max(height, textSize.X + (8f * scale)), height);
		BadgeAtCore(center, text, color, size, textSize);
	}

	private static void BadgeAtCore(Vector2 center, string? text, Vector4? color, Vector2 size, Vector2 textSize)
	{
		var s = M3.Scheme;
		var drawList = ImGui.GetWindowDrawList();
		var fill = color ?? s.Error;

		if (string.IsNullOrEmpty(text))
		{
			drawList.AddCircleFilled(center, size.X * 0.5f, M3.U32(fill), 12);
			return;
		}

		var min = center - (size * 0.5f);
		drawList.AddRectFilled(min, min + size, M3.U32(fill), size.Y * 0.5f);
		var onFill = color is null ? s.OnError : M3.ContentOn(fill);
		drawList.AddText(center - (textSize * 0.5f), M3.TextU32(onFill), text);
	}
}
