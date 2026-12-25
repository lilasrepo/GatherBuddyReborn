using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;

namespace RebornMaterial;

public readonly record struct M3WindowAction(string Id, FontAwesomeIcon Icon, string Tooltip);

public readonly record struct M3WindowBrand(IDalamudTextureWrap? Logo, string Label, FontAwesomeIcon FallbackIcon = FontAwesomeIcon.Fire);

public static partial class M3Widgets
{
	private static float WindowActionsPadding => 4f * M3.Scale;
	private static float WindowActionsGap => 2f * M3.Scale;
	private static float WindowActionsDividerGap => 8f * M3.Scale;
	private static float WindowBrandLogoSize => 24f * M3.Scale;

	public static Vector2 WindowActionsSize(int actionCount)
	{
		return WindowActionsSize(actionCount, true, false);
	}

	public static Vector2 WindowActionsSize(int actionCount, bool showClose, bool showPinned = false, bool showClickthrough = false, bool showMenu = false)
	{
		var controls = (showPinned ? 1 : 0) + (showClickthrough ? 1 : 0) + (showMenu ? 1 : 0) + (showClose ? 1 : 0);
		return WindowActionsSize(ActionsWidth(actionCount), controls);
	}

	public static Vector2 WindowActionsSize(int actionCount, in M3WindowBrand brand, float minimized)
	{
		return WindowActionsSize(actionCount, brand, minimized, true, false);
	}

	public static Vector2 WindowActionsSize(int actionCount, in M3WindowBrand brand, float minimized, bool showClose, bool showPinned = false, bool showClickthrough = false, bool showMenu = false)
	{
		return WindowActionsSize(actionCount, 0, brand, minimized, showClose, showPinned, showClickthrough, showMenu);
	}

	public static Vector2 WindowActionsSize(int actionCount, int foldedActionCount, in M3WindowBrand brand, float minimized, bool showClose, bool showPinned = false, bool showClickthrough = false, bool showMenu = false)
	{
		var controls = (showPinned ? 1 : 0) + (showClickthrough ? 1 : 0) + (showMenu ? 1 : 0) + 1 + (showClose ? 1 : 0);
		return WindowActionsSize(LeadingWidth(actionCount, brand, minimized), controls, FoldedWidth(foldedActionCount, minimized));
	}

	public static int WindowActionsThatFit(int actionCount, float available, int minimum = 0)
	{
		return WindowActionsThatFit(actionCount, available, minimum, true, false);
	}

	public static int WindowActionsThatFit(int actionCount, float available, int minimum, bool showClose, bool showPinned = false, bool showClickthrough = false, bool showMenu = false)
	{
		var shown = Math.Max(0, actionCount);
		var floor = Math.Max(0, minimum);
		while (shown > floor && WindowActionsSize(shown, showClose, showPinned, showClickthrough, showMenu).X > available)
		{
			shown--;
		}

		return shown;
	}

	public static int WindowActionsThatFit(int actionCount, in M3WindowBrand brand, float available, int minimum = 0)
	{
		return WindowActionsThatFit(actionCount, brand, available, minimum, true, false);
	}

	public static int WindowActionsThatFit(int actionCount, in M3WindowBrand brand, float available, int minimum, bool showClose, bool showPinned = false, bool showClickthrough = false, bool showMenu = false)
	{
		var shown = Math.Max(0, actionCount);
		var floor = Math.Max(0, minimum);
		while (shown > floor && WindowActionsSize(shown, brand, 0f, showClose, showPinned, showClickthrough, showMenu).X > available)
		{
			shown--;
		}

		return shown;
	}

	public static int WindowActions(string id, Vector2 topRight, ReadOnlySpan<M3WindowAction> actions, out bool closed, Vector4? fill = null, string closeTooltip = "Close")
	{
		return DrawWindowActions(id, topRight, actions, default, null, 0f, true, false, false, false, out _, out closed, out _, out _, out _, fill, closeTooltip);
	}

	public static int WindowActions(string id, Vector2 topRight, ReadOnlySpan<M3WindowAction> actions, in M3WindowBrand brand, float minimized, out bool toggled, out bool closed, Vector4? fill = null, string closeTooltip = "Close")
	{
		return DrawWindowActions(id, topRight, actions, default, brand, minimized, true, false, false, false, out toggled, out closed, out _, out _, out _, fill, closeTooltip);
	}

	public static int WindowActions(string id, Vector2 topRight, ReadOnlySpan<M3WindowAction> actions, ReadOnlySpan<TitleBarButton> titleButtons, in M3WindowBrand brand, float minimized, bool showClose, bool showPinned, bool showClickthrough, bool showMenu, out bool toggled, out bool closed, out bool unpinned, out bool menuClicked, out bool unclickthrough, Vector4? fill = null, string closeTooltip = "Close")
	{
		return DrawWindowActions(id, topRight, actions, titleButtons, default, brand, minimized, showClose, showPinned, showClickthrough, showMenu, out toggled, out closed, out unpinned, out menuClicked, out unclickthrough, out _, fill, closeTooltip);
	}

	public static int WindowActions(string id, Vector2 topRight, ReadOnlySpan<M3WindowAction> actions, ReadOnlySpan<TitleBarButton> titleButtons, ReadOnlySpan<M3WindowAction> foldedActions, in M3WindowBrand brand, float minimized, bool showClose, bool showPinned, bool showClickthrough, bool showMenu, out bool toggled, out bool closed, out bool unpinned, out bool menuClicked, out bool unclickthrough, out int foldedPressed, Vector4? fill = null, string closeTooltip = "Close")
	{
		return DrawWindowActions(id, topRight, actions, titleButtons, foldedActions, brand, minimized, showClose, showPinned, showClickthrough, showMenu, out toggled, out closed, out unpinned, out menuClicked, out unclickthrough, out foldedPressed, fill, closeTooltip);
	}

	private static int DrawWindowActions(string id, Vector2 topRight, ReadOnlySpan<M3WindowAction> actions, ReadOnlySpan<TitleBarButton> titleButtons, M3WindowBrand? brand, float minimized, bool showClose, bool showPinned, bool showClickthrough, bool showMenu, out bool toggled, out bool closed, out bool unpinned, out bool menuClicked, out bool unclickthrough, Vector4? fill, string closeTooltip)
	{
		return DrawWindowActions(id, topRight, actions, titleButtons, default, brand, minimized, showClose, showPinned, showClickthrough, showMenu, out toggled, out closed, out unpinned, out menuClicked, out unclickthrough, out _, fill, closeTooltip);
	}

	private static int DrawWindowActions(string id, Vector2 topRight, ReadOnlySpan<M3WindowAction> actions, ReadOnlySpan<TitleBarButton> titleButtons, ReadOnlySpan<M3WindowAction> foldedActions, M3WindowBrand? brand, float minimized, bool showClose, bool showPinned, bool showClickthrough, bool showMenu, out bool toggled, out bool closed, out bool unpinned, out bool menuClicked, out bool unclickthrough, out int foldedPressed, Vector4? fill, string closeTooltip)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var padding = WindowActionsPadding;
		var gap = WindowActionsGap;
		var buttonSize = IconButtonSize;

		minimized = brand is null ? 0f : Math.Clamp(minimized, 0f, 1f);
		var totalLeading = actions.Length + titleButtons.Length;
		var controls = (showPinned ? 1 : 0) + (showClickthrough ? 1 : 0) + (showMenu ? 1 : 0) + (brand is not null ? 1 : 0) + (showClose ? 1 : 0);
		var leading = brand is { } measured ? LeadingWidth(totalLeading, measured, minimized) : ActionsWidth(totalLeading);
		var foldedWidth = FoldedWidth(foldedActions.Length, minimized);
		var size = WindowActionsSize(leading, controls, foldedWidth);

		var min = new Vector2(topRight.X - size.X, topRight.Y);
		var drawList = ImGui.GetWindowDrawList();
		drawList.AddRectFilled(min, min + size, M3.U32(fill ?? M3.Alpha(s.Surface, 0.72f)), M3.ShapeFull);

		using var idScope = ImRaii.PushId(id);
		var result = -1;
		var x = min.X + padding;
		var y = min.Y + padding;

		var clipPad = 4f * scale;
		ImGui.PushClipRect(new Vector2(x, y - clipPad), new Vector2(x + leading, y + buttonSize + clipPad), true);
		try
		{
			var actionsAlpha = Math.Clamp(1f - (minimized * 2f), 0f, 1f);
			if (actionsAlpha > 0f)
			{
				using var alpha = ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * actionsAlpha);
				var actionX = x;
				for (var i = 0; i < actions.Length; i++)
				{
					var action = actions[i];
					ImGui.SetCursorScreenPos(new Vector2(actionX, y));
					if (IconButton(action.Id, action.Icon, action.Tooltip))
					{
						result = i;
					}

					actionX += buttonSize + gap;
				}

				for (var i = 0; i < titleButtons.Length; i++)
				{
					ImGui.SetCursorScreenPos(new Vector2(actionX, y));
					DrawTitleBarButton(i, titleButtons[i], buttonSize, scale, !showClickthrough);
					actionX += buttonSize + gap;
				}
			}

			if (brand is { } shown && minimized > 0.5f)
			{
				using var alpha = ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * ((minimized * 2f) - 1f));
				DrawWindowBrand(drawList, shown, new Vector2(x, y), buttonSize);
			}
		}
		finally
		{
			ImGui.PopClipRect();
		}

		x += leading;

		var dividerRoom = controls > 0 ? DividerRoom(leading) : 0f;
		if (dividerRoom > 0f)
		{
			x += dividerRoom;
			drawList.AddLine(new Vector2(x, y + (8f * scale)), new Vector2(x, y + buttonSize - (8f * scale)),
				M3.U32(s.OutlineVariant, 0.9f * dividerRoom / WindowActionsDividerGap), 1f * scale);
			x += dividerRoom;
		}

		foldedPressed = -1;
		if (foldedWidth > 0f)
		{
			ImGui.PushClipRect(new Vector2(x, y - clipPad), new Vector2(x + foldedWidth, y + buttonSize + clipPad), true);
			try
			{
				var foldedAlpha = Math.Clamp((minimized * 2f) - 1f, 0f, 1f);
				if (foldedAlpha > 0f)
				{
					using var alpha = ImRaii.PushStyle(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * foldedAlpha);
					var foldedX = x;
					for (var i = 0; i < foldedActions.Length; i++)
					{
						var action = foldedActions[i];
						ImGui.SetCursorScreenPos(new Vector2(foldedX, y));
						if (IconButton(action.Id, action.Icon, action.Tooltip) && !showClickthrough)
						{
							foldedPressed = i;
						}

						foldedX += buttonSize + gap;
					}
				}
			}
			finally
			{
				ImGui.PopClipRect();
			}

			x += foldedWidth;
		}

		unpinned = false;
		if (showPinned)
		{
			ImGui.SetCursorScreenPos(new Vector2(x, y));
			unpinned = IconButton("##unpin", FontAwesomeIcon.Thumbtack, "Unpin window", tint: s.Primary) && !showClickthrough;
			x += buttonSize + gap;
		}

		unclickthrough = false;
		if (showClickthrough)
		{
			var ctMin = new Vector2(x, y);
			var ctMax = ctMin + new Vector2(buttonSize, buttonSize);
			var mouse = ImGui.GetMousePos();
			var touchPad = ImGui.GetStyle().TouchExtraPadding;
			var overCt = mouse.X >= ctMin.X - touchPad.X
				&& mouse.X <= ctMax.X + touchPad.X
				&& mouse.Y >= ctMin.Y - touchPad.Y
				&& mouse.Y <= ctMax.Y + touchPad.Y;
			if (overCt)
			{
				ImGuiP.GetCurrentWindow().Flags &= ~ImGuiWindowFlags.NoInputs;
				if (!ImGuiHelpers.CheckIsWindowOnMainViewport())
				{
					ImGui.GetWindowViewport().Flags &= ~ImGuiViewportFlags.NoInputs;
				}
			}

			ImGui.SetCursorScreenPos(ctMin);
			unclickthrough = IconButton("##disable_ct", FontAwesomeIcon.MousePointer, "Disable clickthrough", tint: s.Primary);
			x += buttonSize + gap;
		}

		menuClicked = false;
		if (showMenu)
		{
			ImGui.SetCursorScreenPos(new Vector2(x, y));
			menuClicked = IconButton("##window_menu", FontAwesomeIcon.EllipsisV, "Window options") && !showClickthrough;
			x += buttonSize + gap;
		}

		toggled = false;
		if (brand is not null)
		{
			ImGui.SetCursorScreenPos(new Vector2(x, y));
			toggled = CaretButton("##minimize", -MathF.PI * 0.5f * minimized, minimized < 0.5f ? "Minimize" : "Restore") && !showClickthrough;
			x += buttonSize + gap;
		}

		closed = false;
		if (showClose)
		{
			ImGui.SetCursorScreenPos(new Vector2(x, y));
			closed = IconButton("##close", FontAwesomeIcon.Times, closeTooltip) && !showClickthrough;
		}

		return showClickthrough ? -1 : result;
	}

	internal static void DrawTitleBarButton(int index, TitleBarButton button, float buttonSize, float scale, bool allowClick = true)
	{
		var s = M3.Scheme;
		var size = new Vector2(buttonSize, buttonSize);
		using var idScope = ImRaii.PushId(index);
		var pressed = ImGui.InvisibleButton("##tb", size);
		var hovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
		var held = ImGui.IsItemActive();
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();
		var center = (min + max) * 0.5f;
		var drawList = ImGui.GetWindowDrawList();

		if (hovered || held)
		{
			drawList.AddCircleFilled(center, buttonSize * 0.5f, M3.U32(s.OnSurfaceVariant, held ? M3.StatePressed : M3.StateHover), 32);
		}

		var offset = button.IconOffset * scale;
		M3Draw.IconCentered(drawList, button.Icon, min + offset, max + offset, s.OnSurfaceVariant);
		M3Draw.FocusRing(min, max, buttonSize * 0.5f);

		if (hovered)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		if (hovered || M3Tooltip.ItemFocused())
		{
			button.ShowTooltip?.Invoke();
		}

		if (allowClick && button.Click != null)
		{
			if (ImGui.IsItemClicked(ImGuiMouseButton.Left) || (pressed && !ImGui.IsMouseReleased(ImGuiMouseButton.Left)))
			{
				button.Click(ImGuiMouseButton.Left);
			}
			else if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
			{
				button.Click(ImGuiMouseButton.Right);
			}
			else if (ImGui.IsItemClicked(ImGuiMouseButton.Middle))
			{
				button.Click(ImGuiMouseButton.Middle);
			}
		}
	}

	private static Vector2 WindowActionsSize(float leading, int controls, float folded = 0f)
	{
		var padding = WindowActionsPadding;
		var divider = controls > 0 ? DividerRoom(leading) * 2f : 0f;
		var width = (padding * 2f) + leading + divider + folded
			+ (IconButtonSize * controls) + (WindowActionsGap * Math.Max(0, controls - 1));
		return new Vector2(width, IconButtonSize + (padding * 2f));
	}

	private static float FoldedWidth(int count, float minimized)
	{
		return count <= 0 ? 0f : (IconButtonSize + WindowActionsGap) * count * Math.Clamp(minimized, 0f, 1f);
	}

	private static float DividerRoom(float leading)
	{
		return WindowActionsDividerGap * Math.Clamp(leading / WindowActionsDividerGap, 0f, 1f);
	}

	private static float ActionsWidth(int count)
	{
		return count <= 0 ? 0f : (IconButtonSize * count) + (WindowActionsGap * (count - 1));
	}

	private static float LeadingWidth(int actionCount, in M3WindowBrand brand, float minimized)
	{
		return minimized <= 0f ? ActionsWidth(actionCount)
			: minimized >= 1f ? BrandWidth(brand)
			: float.Lerp(ActionsWidth(actionCount), BrandWidth(brand), minimized);
	}

	private static float BrandWidth(in M3WindowBrand brand)
	{
		var scale = M3.Scale;
		using var font = ImRaii.PushFont(M3.TitleMedium);
		return (6f * scale) + WindowBrandLogoSize + (8f * scale) + ImGui.CalcTextSize(brand.Label).X + (4f * scale);
	}

	private static void DrawWindowBrand(ImDrawListPtr drawList, in M3WindowBrand brand, Vector2 origin, float height)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var logoSize = WindowBrandLogoSize;
		var logoMin = new Vector2(origin.X + (6f * scale), origin.Y + ((height - logoSize) * 0.5f));
		var logoMax = logoMin + new Vector2(logoSize, logoSize);

		var logoRounding = M3Brand.LogoRounding(logoSize);
		if (!M3ActionIcon.Image(drawList, brand.Logo, logoMin, logoMax, logoRounding))
		{
			drawList.AddRectFilled(logoMin, logoMax, M3.U32(s.PrimaryContainer), logoRounding);
			M3Draw.IconCentered(drawList, brand.FallbackIcon, logoMin, logoMax, s.OnPrimaryContainer);
		}

		using var font = ImRaii.PushFont(M3.TitleMedium);
		var labelSize = ImGui.CalcTextSize(brand.Label);
		drawList.AddText(new Vector2(logoMax.X + (8f * scale), origin.Y + ((height - labelSize.Y) * 0.5f)), M3.TextU32(s.OnSurface), brand.Label);
	}

	private static bool CaretButton(string id, float angle, string? tooltip)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var size = Vector2.One * IconButtonSize;

		var pressed = ImGui.InvisibleButton(id, size);
		var hovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
		var held = ImGui.IsItemActive();
		var center = (ImGui.GetItemRectMin() + ImGui.GetItemRectMax()) * 0.5f;
		var drawList = ImGui.GetWindowDrawList();
		var content = s.OnSurfaceVariant;

		if (hovered || held)
		{
			drawList.AddCircleFilled(center, size.X * 0.5f, M3.U32(content, held ? M3.StatePressed : M3.StateHover), 32);
		}

		var halfWidth = 5f * scale;
		var halfHeight = 3.5f * scale;
		var (sin, cos) = MathF.SinCos(angle);
		Vector2 Turn(float px, float py) => center + new Vector2((px * cos) - (py * sin), (px * sin) + (py * cos));
		drawList.AddTriangleFilled(Turn(0f, halfHeight), Turn(-halfWidth, -halfHeight), Turn(halfWidth, -halfHeight), M3.U32(content));
		M3Draw.FocusRing(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), size.X * 0.5f);

		if (hovered)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		if (hovered || M3Tooltip.ItemFocused())
		{
			M3Tooltip.Show(tooltip);
		}

		return pressed;
	}
}
