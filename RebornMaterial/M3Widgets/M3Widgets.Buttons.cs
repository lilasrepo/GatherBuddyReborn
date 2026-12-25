using Dalamud.Interface.Textures.TextureWraps;

namespace RebornMaterial;

public enum M3ButtonStyle
{
	Filled,

	Tonal,

	Outlined,

	Text,

	Danger,

	Elevated,
}

public enum M3ButtonSize
{
	Small,

	ExtraSmall,
}

public static partial class M3Widgets
{
	public static float ButtonHeight => M3.FitText(40f, 8f);

	public static float ButtonHeightFor(M3ButtonSize size)
	{
		return size == M3ButtonSize.ExtraSmall ? M3.FitText(32f, 4f) : ButtonHeight;
	}

	public static float ButtonWidth(FontAwesomeIcon icon, string label, IDalamudTextureWrap? texture = null)
	{
		return ButtonWidth(icon, label, M3ButtonSize.Small, texture);
	}

	public static float ButtonWidth(FontAwesomeIcon icon, string label, M3ButtonSize size, IDalamudTextureWrap? texture = null)
	{
		var scale = M3.Scale;
		var compact = size == M3ButtonSize.ExtraSmall;
		var width = (compact ? 12f : 24f) * scale * 2f;
		var iconWidth = IconSlotWidth(icon, texture);
		var hasLabel = !string.IsNullOrEmpty(label);
		if (iconWidth > 0f)
		{
			width += iconWidth + (hasLabel ? (compact ? 4f : 8f) * scale : 0f);
		}

		if (hasLabel)
		{
			width += ImGui.CalcTextSize(label).X;
		}

		return MathF.Max(width, (compact ? 32f : 64f) * scale);
	}

	private static (Vector4 Container, Vector4 Content, Vector4? Outline) ButtonColors(M3ButtonStyle style, Vector4? accent)
	{
		var s = M3.Scheme;
		var clear = M3.Alpha(s.Surface, 0f);

		if (accent is { } tone && style != M3ButtonStyle.Danger)
		{
			var roles = M3.CustomColor(tone, harmonize: false);
			return style switch
			{
				M3ButtonStyle.Filled => (roles.Color, roles.OnColor, null),
				M3ButtonStyle.Tonal => (roles.Container, roles.OnContainer, null),
				M3ButtonStyle.Outlined => (clear, roles.Color, M3.Alpha(roles.Color, 0.7f)),
				M3ButtonStyle.Elevated => (s.SurfaceContainerLow, roles.Color, null),
				_ => (clear, roles.Color, null),
			};
		}

		return style switch
		{
			M3ButtonStyle.Filled => (s.Primary, s.OnPrimary, null),
			M3ButtonStyle.Tonal => (s.SecondaryContainer, s.OnSecondaryContainer, null),
			M3ButtonStyle.Outlined => (clear, s.Primary, s.Outline),
			M3ButtonStyle.Danger => (s.ErrorContainer, s.OnErrorContainer, null),
			M3ButtonStyle.Elevated => (s.SurfaceContainerLow, s.Primary, null),
			_ => (clear, s.Primary, null),
		};
	}

	public static bool Button(string id, string label, M3ButtonStyle style = M3ButtonStyle.Tonal, FontAwesomeIcon icon = FontAwesomeIcon.None, float? width = null, bool enabled = true, string? tooltip = null, Vector4? accent = null, IDalamudTextureWrap? texture = null, M3ButtonSize size = M3ButtonSize.Small)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var height = ButtonHeightFor(size);
		var compact = size == M3ButtonSize.ExtraSmall;
		var iconWidth = IconSlotWidth(icon, texture);
		var hasLabel = !string.IsNullOrEmpty(label);
		var textSize = hasLabel ? ImGui.CalcTextSize(label) : Vector2.Zero;
		var gap = iconWidth <= 0f || !hasLabel ? 0f : (compact ? 4f : 8f) * scale;

		var requested = width ?? MathF.Max(((compact ? 12f : 24f) * scale * 2f) + iconWidth + gap + textSize.X, (compact ? 32f : 64f) * scale);
		var extent = new Vector2(float.IsFinite(requested) && requested > 0f ? requested : 1f, height);

		var pressed = DisabledButton(id, extent, enabled);
		var mouseOver = ImGui.IsItemHovered(MouseOverFlags) || M3Tooltip.ItemFocused();
		var hovered = IsHovered(enabled);
		var held = enabled && ImGui.IsItemActive();
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();
		var drawList = ImGui.GetWindowDrawList();
		var rounding = height * 0.5f;

		var (container, content, outline) = ButtonColors(style, accent);

		if (!enabled)
		{
			container = container.W > 0f ? M3.Alpha(s.OnSurface, M3.DisabledContainer) : container;
			content = M3.Alpha(s.OnSurface, M3.DisabledContent);
			outline = outline is null ? null : M3.Alpha(s.OnSurface, M3.DisabledContainer);
		}
		else if (hovered || held)
		{
			container = container.W > 0f
				? M3.StateLayer(container, content, hovered, held)
				: M3.Alpha(content, held ? M3.StatePressed : M3.StateHover);
		}

		if (style == M3ButtonStyle.Elevated && enabled)
		{
			M3Draw.Elevation(drawList, min, max, rounding, hovered ? M3Elevation.Level2 : M3Elevation.Level1);
		}

		M3Draw.Container(drawList, min, max, container, rounding, outline, 1f);

		var contentWidth = iconWidth + gap + textSize.X;

		var cursorX = min.X + MathF.Max(0f, ((max.X - min.X) - contentWidth) * 0.5f);
		drawList.PushClipRect(min, max, true);

		if (iconWidth > 0f)
		{
			DrawIconSlot(drawList, icon, texture, cursorX, min.Y, height, content, enabled ? 1f : M3.DisabledContent);
			cursorX += iconWidth + gap;
		}

		if (hasLabel)
		{
			drawList.AddText(new Vector2(cursorX, min.Y + ((height - textSize.Y) * 0.5f)), M3.TextU32(content), label);
		}

		drawList.PopClipRect();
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

	private static readonly M3FrameCache<float> _holdProgress = new(128);

	private static void ResetButtons()
	{
		_holdProgress.Clear();
	}

	public static bool HoldButton(string id, string label, float seconds = 1f, M3ButtonStyle style = M3ButtonStyle.Danger, FontAwesomeIcon icon = FontAwesomeIcon.None, float? width = null, bool enabled = true, string? tooltip = null, M3ButtonSize size = M3ButtonSize.Small)
	{
		_ = Button(id, label, style, icon, width, enabled, tooltip ?? (enabled ? "Hold to confirm" : null), size: size);
		var key = ImGuiP.GetItemID();
		var active = enabled && ImGui.IsItemActive();

		var held = active && (!ImGui.IsMouseDown(ImGuiMouseButton.Left) || ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem));
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();

		var delta = MathF.Min(ImGui.GetIO().DeltaTime, 0.1f);

		var hadEntry = _holdProgress.TryGet(key, out var progress);
		var done = false;
		var duration = float.IsFinite(seconds) ? MathF.Max(0.05f, seconds) : 1f;

		if (!enabled)
		{
			progress = 0f;
		}
		else if (held && progress >= 0f && !ImGui.IsItemActivated())
		{
			progress += delta / duration;
			if (progress >= 1f)
			{
				done = true;
				progress = -1f;
			}
		}
		else if (!held)
		{
			progress = progress < 0f ? (active ? -1f : 0f) : MathF.Max(0f, progress - (delta * 4f));
		}

		if (progress != 0f || active)
		{
			_holdProgress.Set(key, progress);
		}
		else if (hadEntry)
		{
			_holdProgress.Remove(key);
		}

		var shown = progress < 0f ? 1f : progress;
		if (shown > 0f)
		{
			var content = ButtonColors(style, null).Content;
			var drawList = ImGui.GetWindowDrawList();
			drawList.PushClipRect(min, new Vector2(float.Lerp(min.X, max.X, shown), max.Y), true);
			drawList.AddRectFilled(min, max, M3.U32(content, 0.22f), (max.Y - min.Y) * 0.5f);
			drawList.PopClipRect();
		}

		return done;
	}

	public static float IconButtonSize => 36f * M3.Scale;

	public static float IconButtonSizeFor(M3ButtonSize size)
	{
		return size == M3ButtonSize.ExtraSmall ? 28f * M3.Scale : IconButtonSize;
	}

	public static bool IconButton(string id, FontAwesomeIcon icon, string? tooltip = null, M3ButtonStyle style = M3ButtonStyle.Text, Vector4? tint = null, float? diameter = null, bool enabled = true)
	{
		var s = M3.Scheme;
		var extent = diameter ?? IconButtonSize;
		var size = Vector2.One * (float.IsFinite(extent) && extent > 0f ? extent : 1f);

		var pressed = DisabledButton(id, size, enabled);
		var mouseOver = ImGui.IsItemHovered(MouseOverFlags) || M3Tooltip.ItemFocused();
		var hovered = IsHovered(enabled);
		var held = enabled && ImGui.IsItemActive();
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();
		var drawList = ImGui.GetWindowDrawList();

		var (container, content) = style switch
		{
			M3ButtonStyle.Filled => (s.Primary, s.OnPrimary),
			M3ButtonStyle.Tonal => (s.SecondaryContainer, s.OnSecondaryContainer),
			M3ButtonStyle.Danger => (s.ErrorContainer, s.OnErrorContainer),
			M3ButtonStyle.Elevated => (s.SurfaceContainerLow, s.Primary),
			_ => (M3.Alpha(s.Surface, 0f), s.OnSurfaceVariant),
		};

		if (tint is { } explicitTint)
		{
			content = explicitTint;
		}

		DrawIconButton(drawList, icon, min, max, container, content, style == M3ButtonStyle.Outlined, hovered, held, enabled, style == M3ButtonStyle.Elevated);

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

	private static void DrawIconButton(ImDrawListPtr drawList, FontAwesomeIcon icon, Vector2 min, Vector2 max, Vector4 container, Vector4 content, bool outlined, bool hovered, bool held, bool enabled, bool elevated = false)
	{
		var s = M3.Scheme;
		var center = (min + max) * 0.5f;
		var radius = (max.X - min.X) * 0.5f;

		if (!enabled)
		{
			container = container.W > 0f ? M3.Alpha(s.OnSurface, M3.DisabledContainer) : container;
			content = M3.Alpha(s.OnSurface, M3.DisabledContent);
		}
		else if (elevated)
		{
			M3Draw.Elevation(drawList, min, max, radius, hovered ? M3Elevation.Level2 : M3Elevation.Level1);
		}

		if (container.W > 0f)
		{
			var fill = hovered || held ? M3.StateLayer(container, content, hovered, held) : container;
			drawList.AddCircleFilled(center, radius, M3.U32(fill), 32);
		}
		else if (hovered || held)
		{
			drawList.AddCircleFilled(center, radius, M3.U32(content, held ? M3.StatePressed : M3.StateHover), 32);
		}

		if (outlined)
		{
			drawList.AddCircle(center, radius, M3.U32(enabled ? s.Outline : s.OnSurface, enabled ? 0.8f : M3.DisabledContainer), 32, 1f * M3.Scale);
		}

		M3Draw.IconCentered(drawList, icon, min, max, content);
		M3Draw.FocusRing(min, max, radius);
	}

	public static bool IconToggle(string id, FontAwesomeIcon icon, ref bool selected, string? tooltip = null, M3ButtonStyle style = M3ButtonStyle.Text, FontAwesomeIcon selectedIcon = FontAwesomeIcon.None, float? diameter = null, bool enabled = true)
	{
		var s = M3.Scheme;
		var extent = diameter ?? IconButtonSize;
		var size = Vector2.One * (float.IsFinite(extent) && extent > 0f ? extent : 1f);

		var pressed = DisabledButton(id, size, enabled);
		if (pressed)
		{
			selected = !selected;
		}

		var mouseOver = ImGui.IsItemHovered(MouseOverFlags) || M3Tooltip.ItemFocused();
		var hovered = IsHovered(enabled);
		var held = enabled && ImGui.IsItemActive();
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();

		var (container, content) = (style, selected) switch
		{
			(M3ButtonStyle.Filled, true) => (s.Primary, s.OnPrimary),
			(M3ButtonStyle.Filled, false) => (s.SurfaceContainerHighest, s.Primary),
			(M3ButtonStyle.Tonal, true) => (s.SecondaryContainer, s.OnSecondaryContainer),
			(M3ButtonStyle.Tonal, false) => (s.SurfaceContainerHighest, s.OnSurfaceVariant),
			(M3ButtonStyle.Outlined, true) => (s.InverseSurface, s.InverseOnSurface),
			(M3ButtonStyle.Danger, true) => (s.ErrorContainer, s.OnErrorContainer),
			(M3ButtonStyle.Elevated, true) => (s.Primary, s.OnPrimary),
			(M3ButtonStyle.Elevated, false) => (s.SurfaceContainerLow, s.Primary),
			(_, true) => (M3.Alpha(s.Surface, 0f), s.Primary),
			_ => (M3.Alpha(s.Surface, 0f), s.OnSurfaceVariant),
		};

		var glyph = selected && selectedIcon != FontAwesomeIcon.None ? selectedIcon : icon;
		DrawIconButton(ImGui.GetWindowDrawList(), glyph, min, max, container, content, style == M3ButtonStyle.Outlined && !selected, hovered, held, enabled, style == M3ButtonStyle.Elevated);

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
}
