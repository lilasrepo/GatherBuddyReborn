using System.Globalization;
using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public static partial class M3Widgets
{
	public static bool SearchField(string id, string hint, ref string text, float width, int maxLength = 128, bool busy = false, bool enabled = true)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var height = M3.FitText(40f, 8f);
		width = width > 0f ? width : MathF.Max(32f * scale, ImGui.GetContentRegionAvail().X);
		var origin = ImGui.GetCursorScreenPos();
		var drawList = ImGui.GetWindowDrawList();
		var min = origin;
		var max = origin + new Vector2(width, height);
		var effectivelyEnabled = enabled && (ImGuiP.GetItemFlags() & ImGuiItemFlags.Disabled) == 0;
		var hoveringField = effectivelyEnabled && M3Draw.MouseOver(min, max);

		drawList.AddRectFilled(min, max, M3.U32(s.SurfaceContainerHigh, !enabled ? 0.5f : hoveringField ? 1f : 0.92f), height * 0.5f);

		var iconPadding = 14f * scale;
		var iconSize = M3Draw.MeasureIcon(FontAwesomeIcon.Search);
		if (busy)
		{
			var stroke = 2f * scale;
			Spinner(drawList, new Vector2(min.X + iconPadding + (iconSize.X * 0.5f), min.Y + (height * 0.5f)),
				MathF.Max(1f, (iconSize.X - stroke) * 0.5f), s.Primary, stroke);
		}
		else
		{
			M3Draw.Icon(drawList, FontAwesomeIcon.Search,
				new Vector2(min.X + iconPadding, min.Y + ((height - iconSize.Y) * 0.5f)),
				M3.Alpha(s.OnSurfaceVariant, enabled ? 0.9f : M3.DisabledContent));
		}

		var fieldStart = min.X + iconPadding + iconSize.X + (10f * scale);
		var hasText = !string.IsNullOrEmpty(text);
		var clearWidth = hasText ? 32f * scale : 0f;
		var fieldWidth = MathF.Max(24f * scale, max.X - fieldStart - (14f * scale) - clearWidth);

		ImGui.SetCursorScreenPos(new Vector2(fieldStart, min.Y + ((height - ImGui.GetFrameHeight()) * 0.5f)));
		ImGui.SetNextItemWidth(fieldWidth);

		bool changed;
		text ??= string.Empty;
		var hasHiddenId = id.StartsWith("##", StringComparison.Ordinal);
		using (ImRaii.PushId(id, !hasHiddenId))
		using (ImRaii.Disabled(!enabled))
		using (PushClearFrame())
		{
			changed = ImGui.InputTextWithHint(hasHiddenId ? id : "##input", hint, ref text, Math.Max(1, maxLength), ImGuiInputTextFlags.AutoSelectAll);
		}

		var focused = ImGui.IsItemActive();
		if (focused)
		{
			M3.CaptureEscape();
			drawList.AddRect(min, max, M3.U32(s.Primary, 0.85f), height * 0.5f, ImDrawFlags.RoundCornersAll, 1.5f * scale);
		}

		if (hasText)
		{
			using var idScope = ImRaii.PushId(id);
			ImGui.SetCursorScreenPos(new Vector2(max.X - clearWidth - (6f * scale), min.Y + ((height - (26f * scale)) * 0.5f)));
			if (IconButton("##clear", FontAwesomeIcon.Times, "Clear search", diameter: 26f * scale, enabled: enabled))
			{
				text = string.Empty;
				changed = true;
			}
		}

		ImGui.SetCursorScreenPos(min);
		ImGui.Dummy(new Vector2(width, height));
		return changed;
	}

	public static float TextFieldHeight => M3.FitText(48f, 12f);

	public static bool TextField(string id, string label, ref string text, float width, int maxLength = 256, string? supporting = null, bool error = false, FontAwesomeIcon leadingIcon = FontAwesomeIcon.None, ImGuiInputTextFlags flags = ImGuiInputTextFlags.None, bool enabled = true)
	{
		return TextField(id, label, ref text, width, new M3TextFieldOptions
		{
			MaxLength = maxLength,
			Supporting = supporting,
			Error = error,
			LeadingIcon = leadingIcon,
			Flags = flags,
			Enabled = enabled,
		}, out _);
	}

	public static bool TextField(string id, string label, ref string text, float width, in M3TextFieldOptions options)
	{
		return TextField(id, label, ref text, width, options, out _);
	}

	public static bool TextField(string id, string label, ref string text, float width, in M3TextFieldOptions options, out bool trailingPressed)
	{
		trailingPressed = false;
		var maxLength = Math.Max(1, options.MaxLength);
		var supporting = options.Supporting;
		var error = options.Error;
		var leadingIcon = options.LeadingIcon;
		var enabled = options.Enabled;
		var flags = options.Flags | (options.Password ? ImGuiInputTextFlags.Password : ImGuiInputTextFlags.None);
		var s = M3.Scheme;
		var scale = M3.Scale;
		var height = TextFieldHeight;
		width = width > 0f ? width : MathF.Max(32f * scale, ImGui.GetContentRegionAvail().X);
		var paddingX = 16f * scale;
		var framePadding = ImGui.GetStyle().FramePadding.X;
		var bodyFontSize = ImGui.GetFontSize();

		float smallFontSize;
		using (ImRaii.PushFont(M3.LabelSmall))
		{
			smallFontSize = ImGui.GetFontSize();
		}

		var origin = ImGui.GetCursorScreenPos();
		var min = origin + new Vector2(0f, smallFontSize * 0.5f);
		var max = min + new Vector2(width, height);
		var drawList = ImGui.GetWindowDrawList();
		var effectivelyEnabled = enabled && (ImGuiP.GetItemFlags() & ImGuiItemFlags.Disabled) == 0;
		var hovered = effectivelyEnabled && M3Draw.MouseOver(min, max);
		var dim = enabled ? 1f : M3.DisabledContent;

		var textLeft = min.X + paddingX;
		if (leadingIcon != FontAwesomeIcon.None)
		{
			var iconSize = M3Draw.MeasureIcon(leadingIcon);
			M3Draw.Icon(drawList, leadingIcon, new Vector2(textLeft, min.Y + ((height - iconSize.Y) * 0.5f)),
				M3.Alpha(error ? s.Error : s.OnSurfaceVariant, dim));
			textLeft += iconSize.X + (12f * scale);
		}

		var key = ImGui.GetID(id);
		var revealed = options.Password && _revealedFields.TryGet(key, out var shown) && shown;
		if (revealed)
		{
			flags &= ~ImGuiInputTextFlags.Password;
		}

		var errorIconSize = error ? M3Draw.MeasureIcon(FontAwesomeIcon.ExclamationCircle) : Vector2.Zero;
		var actionSize = 26f * scale;
		var showClear = options.Clearable && !string.IsNullOrEmpty(text);
		var trailingIcon = options.Password ? (revealed ? FontAwesomeIcon.EyeSlash : FontAwesomeIcon.Eye) : options.TrailingIcon;
		var actions = (showClear ? 1 : 0) + (trailingIcon != FontAwesomeIcon.None ? 1 : 0);
		var trailingWidth = (error ? errorIconSize.X + (12f * scale) : 0f) + (actions * (actionSize + (4f * scale)));
		var textRight = max.X - paddingX - trailingWidth;

		var prefixWidth = string.IsNullOrEmpty(options.Prefix) ? 0f : ImGui.CalcTextSize(options.Prefix).X + (4f * scale);
		var suffixWidth = string.IsNullOrEmpty(options.Suffix) ? 0f : ImGui.CalcTextSize(options.Suffix).X + (4f * scale);
		var prefixLeft = textLeft;
		textLeft += prefixWidth;
		textRight -= suffixWidth;

		text ??= string.Empty;
		var maxLen = Math.Max(1, maxLength);
		var inputLeft = textLeft - framePadding;
		ImGui.SetCursorScreenPos(new Vector2(inputLeft, min.Y + ((height - ImGui.GetFrameHeight()) * 0.5f)));
		ImGui.SetNextItemWidth(MathF.Max(24f * scale, textRight + framePadding - inputLeft));

		bool changed;
		var hasHiddenId = id.StartsWith("##", StringComparison.Ordinal);
		using (ImRaii.PushId(id, !hasHiddenId))
		using (ImRaii.Disabled(!enabled))
		using (PushClearFrame())
		{
			changed = ImGui.InputText(hasHiddenId ? id : "##input", ref text, maxLen, flags);
		}

		var focused = ImGui.IsItemActive();
		if (focused)
		{
			M3.CaptureEscape();
		}

		var floating = M3Motion.Approach(ImGuiP.GetItemID(), focused || !string.IsNullOrEmpty(text) ? 1f : 0f, M3Motion.FastDuration);

		var accent = M3.Alpha(error ? s.Error : focused ? s.Primary : hovered ? s.OnSurface : s.Outline, dim);
		var labelColor = M3.Alpha(error ? s.Error : focused ? s.Primary : s.OnSurfaceVariant, dim);

		var rounding = M3.ShapeExtraSmall;
		var hasLabel = !string.IsNullOrEmpty(label);
		var floatingX = min.X + paddingX;
		var maxNotchEnd = max.X - rounding;
		var notchStart = MathF.Max(min.X + rounding, floatingX - (4f * scale));
		var labelScale = bodyFontSize > 0f ? smallFontSize / bodyFontSize : 1f;
		var maxLabelWidth = MathF.Max(8f * scale, maxNotchEnd - floatingX - (4f * scale));
		var floatingLabel = hasLabel ? M3Navigation.Truncate(label, maxLabelWidth / MathF.Max(0.1f, labelScale)) : string.Empty;
		var notchEnd = hasLabel
			? MathF.Min(maxNotchEnd, notchStart + (((ImGui.CalcTextSize(floatingLabel).X * labelScale) + (8f * scale)) * floating))
			: notchStart;
		OutlineWithNotch(drawList, min, max, rounding, notchStart, notchEnd, M3.U32(accent), (focused || error ? 2f : 1f) * scale);

		if (hasLabel)
		{
			var restingPosition = new Vector2(prefixLeft, min.Y + ((height - bodyFontSize) * 0.5f));
			var floatingPosition = new Vector2(floatingX, min.Y - (smallFontSize * 0.5f));
			var labelPos = Vector2.Lerp(restingPosition, floatingPosition, floating);
			var currentFontSize = float.Lerp(bodyFontSize, smallFontSize, floating);
			var clipRight = float.Lerp(textRight, maxNotchEnd - (2f * scale), floating);
			drawList.PushClipRect(new Vector2(min.X, origin.Y - (2f * scale)), new Vector2(MathF.Max(min.X + 1f, clipRight), max.Y), true);
			drawList.AddText(ImGui.GetFont(), currentFontSize, labelPos, M3.TextU32(labelColor), floatingLabel);
			drawList.PopClipRect();
		}

		var affixY = min.Y + ((height - bodyFontSize) * 0.5f);
		if (focused || !string.IsNullOrEmpty(text))
		{
			if (prefixWidth > 0f)
			{
				drawList.AddText(new Vector2(prefixLeft, affixY), M3.TextU32(s.OnSurfaceVariant, dim), options.Prefix);
			}

			if (suffixWidth > 0f)
			{
				drawList.AddText(new Vector2(textRight + (4f * scale), affixY), M3.TextU32(s.OnSurfaceVariant, dim), options.Suffix);
			}
		}

		var actionX = max.X - paddingX + (8f * scale);
		if (error)
		{
			actionX -= errorIconSize.X + (8f * scale);
			M3Draw.Icon(drawList, FontAwesomeIcon.ExclamationCircle,
				new Vector2(actionX, min.Y + ((height - errorIconSize.Y) * 0.5f)), M3.Alpha(s.Error, dim));
			actionX -= 4f * scale;
		}

		using (ImRaii.PushId(id))
		{
			if (trailingIcon != FontAwesomeIcon.None)
			{
				actionX -= actionSize + (4f * scale);
				ImGui.SetCursorScreenPos(new Vector2(actionX, min.Y + ((height - actionSize) * 0.5f)));
				var tip = options.Password ? (revealed ? "Hide" : "Show") : options.TrailingTooltip;
				if (IconButton("##trailing", trailingIcon, tip, diameter: actionSize, enabled: enabled))
				{
					if (options.Password)
					{
						_revealedFields.Set(key, !revealed);
					}
					else
					{
						trailingPressed = true;
					}
				}
			}

			if (showClear)
			{
				actionX -= actionSize + (4f * scale);
				ImGui.SetCursorScreenPos(new Vector2(actionX, min.Y + ((height - actionSize) * 0.5f)));
				if (IconButton("##clear", FontAwesomeIcon.TimesCircle, "Clear", diameter: actionSize, enabled: enabled))
				{
					text = string.Empty;
					changed = true;
				}
			}
		}

		var bottom = max.Y;
		if (!string.IsNullOrEmpty(supporting) || options.ShowCounter)
		{
			bottom = DrawFieldFooter(drawList, min, max, width, paddingX, scale, supporting, options.ShowCounter, text.Length, maxLen, error, dim, s);
		}

		ImGui.SetCursorScreenPos(origin);
		ImGui.Dummy(new Vector2(width, bottom - origin.Y));
		return changed;
	}

	private static readonly M3FrameCache<bool> _revealedFields = new(32);

	private static void ResetTextFields()
	{
		_revealedFields.Clear();
	}

	public static bool TextArea(string id, string label, ref string text, Vector2 size, int maxLength = 2048, string? supporting = null, bool error = false, bool enabled = true, bool showCounter = false)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var width = size.X > 0f ? size.X : MathF.Max(32f * scale, ImGui.GetContentRegionAvail().X);
		var height = MathF.Max(size.Y, (ImGui.GetTextLineHeight() * 3f) + (24f * scale));
		var paddingX = 16f * scale;

		float smallFontSize;
		using (ImRaii.PushFont(M3.LabelSmall))
		{
			smallFontSize = ImGui.GetFontSize();
		}

		var hasLabel = !string.IsNullOrEmpty(label);
		var origin = ImGui.GetCursorScreenPos();
		var min = origin + new Vector2(0f, hasLabel ? smallFontSize * 0.5f : 0f);
		var max = min + new Vector2(width, height);
		var drawList = ImGui.GetWindowDrawList();
		var effectivelyEnabled = enabled && (ImGuiP.GetItemFlags() & ImGuiItemFlags.Disabled) == 0;
		var hovered = effectivelyEnabled && M3Draw.MouseOver(min, max);
		var dim = enabled ? 1f : M3.DisabledContent;

		text ??= string.Empty;
		var maxLen = Math.Max(1, maxLength);
		ImGui.SetCursorScreenPos(new Vector2(min.X + paddingX - ImGui.GetStyle().FramePadding.X, min.Y + (10f * scale)));
		bool changed;
		var hasHiddenId = id.StartsWith("##", StringComparison.Ordinal);
		using (ImRaii.PushId(id, !hasHiddenId))
		using (ImRaii.Disabled(!enabled))
		using (PushClearFrame())
		{
			changed = ImGui.InputTextMultiline(hasHiddenId ? id : "##input", ref text, maxLen,
				new Vector2(MathF.Max(24f * scale, width - (paddingX * 2f) + (ImGui.GetStyle().FramePadding.X * 2f)), MathF.Max(8f * scale, height - (16f * scale))));
		}

		var focused = ImGui.IsItemActive();
		if (focused)
		{
			M3.CaptureEscape();
		}

		var accent = M3.Alpha(error ? s.Error : focused ? s.Primary : hovered ? s.OnSurface : s.Outline, dim);
		var rounding = M3.ShapeExtraSmall;
		var notchStart = MathF.Max(min.X + rounding, min.X + paddingX - (4f * scale));
		var maxNotchEnd = max.X - rounding;
		var labelWidth = 0f;
		var shownLabel = string.Empty;
		if (hasLabel)
		{
			using var font = ImRaii.PushFont(M3.LabelSmall);
			var maxLabelWidth = MathF.Max(8f * scale, maxNotchEnd - (min.X + paddingX) - (4f * scale));
			shownLabel = M3Navigation.Truncate(label, maxLabelWidth);
			labelWidth = ImGui.CalcTextSize(shownLabel).X;
			OutlineWithNotch(drawList, min, max, rounding, notchStart, notchStart + labelWidth + (8f * scale), M3.U32(accent), (focused || error ? 2f : 1f) * scale);
			drawList.AddText(new Vector2(min.X + paddingX, min.Y - (smallFontSize * 0.5f)), M3.TextU32(error ? s.Error : focused ? s.Primary : s.OnSurfaceVariant, dim), shownLabel);
		}
		else
		{
			OutlineWithNotch(drawList, min, max, rounding, notchStart, notchStart, M3.U32(accent), (focused || error ? 2f : 1f) * scale);
		}

		var bottom = max.Y;
		if (!string.IsNullOrEmpty(supporting) || showCounter)
		{
			bottom = DrawFieldFooter(drawList, min, max, width, paddingX, scale, supporting, showCounter, text.Length, maxLen, error, dim, s);
		}

		ImGui.SetCursorScreenPos(origin);
		ImGui.Dummy(new Vector2(width, bottom - origin.Y));
		return changed;
	}

	private static float DrawFieldFooter(ImDrawListPtr drawList, Vector2 min, Vector2 max, float width, float paddingX, float scale, string? supporting, bool showCounter, int length, int maxLength, bool error, float dim, M3Scheme s)
	{
		var bottom = max.Y;
		var supportColor = error ? M3.Alpha(s.Error, dim) : M3.Alpha(s.OnSurfaceVariant, dim);
		var counterWidth = 0f;
		if (showCounter)
		{
			Span<char> counterBuffer = stackalloc char[32];
			var written = 0;
			if (length.TryFormat(counterBuffer, out var lenDigits, provider: CultureInfo.InvariantCulture)
				&& lenDigits + 1 < counterBuffer.Length)
			{
				counterBuffer[lenDigits] = '/';
				if (maxLength.TryFormat(counterBuffer[(lenDigits + 1)..], out var maxDigits, provider: CultureInfo.InvariantCulture))
				{
					written = lenDigits + 1 + maxDigits;
				}
			}

			var counterSpan = counterBuffer[..written];
			using var font = ImRaii.PushFont(M3.LabelSmall);
			var measured = ImGui.CalcTextSize(counterSpan).X;
			counterWidth = measured + (16f * scale);
			drawList.AddText(new Vector2(max.X - paddingX - measured, max.Y + (4f * scale)), M3.TextU32(supportColor), counterSpan);
			bottom = MathF.Max(bottom, max.Y + (4f * scale) + ImGui.GetTextLineHeight());
		}

		if (!string.IsNullOrEmpty(supporting))
		{
			using var font = ImRaii.PushFont(M3.SupportingFont);
			bottom = MathF.Max(bottom, M3Draw.WrappedText(supporting, new Vector2(min.X + paddingX, max.Y + (4f * scale)),
				MathF.Max(32f * scale, width - (paddingX * 2f) - counterWidth), supportColor));
		}

		return bottom;
	}

	private static void OutlineWithNotch(ImDrawListPtr drawList, Vector2 min, Vector2 max, float rounding, float notchStart, float notchEnd, uint color, float thickness)
	{
		if (notchEnd - notchStart < 1f || notchEnd > max.X - rounding)
		{
			drawList.AddRect(min, max, color, rounding, ImDrawFlags.None, thickness);
			return;
		}

		drawList.PathLineTo(new Vector2(notchEnd, min.Y));
		drawList.PathArcToFast(new Vector2(max.X - rounding, min.Y + rounding), rounding, 9, 12);
		drawList.PathArcToFast(new Vector2(max.X - rounding, max.Y - rounding), rounding, 0, 3);
		drawList.PathArcToFast(new Vector2(min.X + rounding, max.Y - rounding), rounding, 3, 6);
		drawList.PathArcToFast(new Vector2(min.X + rounding, min.Y + rounding), rounding, 6, 9);
		drawList.PathLineTo(new Vector2(notchStart, min.Y));
		drawList.PathStroke(color, ImDrawFlags.None, thickness);
	}
}

public readonly record struct M3TextFieldOptions()
{
	public int MaxLength { get; init; } = 256;

	public string? Supporting { get; init; }

	public bool Error { get; init; }

	public FontAwesomeIcon LeadingIcon { get; init; } = FontAwesomeIcon.None;

	public ImGuiInputTextFlags Flags { get; init; } = ImGuiInputTextFlags.None;

	public bool Enabled { get; init; } = true;

	public string? Prefix { get; init; }

	public string? Suffix { get; init; }

	public FontAwesomeIcon TrailingIcon { get; init; } = FontAwesomeIcon.None;

	public string? TrailingTooltip { get; init; }

	public bool Clearable { get; init; }

	public bool ShowCounter { get; init; }

	public bool Password { get; init; }
}
