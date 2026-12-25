using Dalamud.Interface.Textures.TextureWraps;

namespace RebornMaterial;

public static class M3Tree
{
	private static readonly M3FrameCache<bool> _open = new(2048);

	public static float RowHeight => M3.FitText(32f, 6f);

	private static float ChevronSlot => 20f * M3.Scale;

	public static Scope Node(string id, string label, bool selected = false, bool leaf = false, FontAwesomeIcon icon = FontAwesomeIcon.None,
		IDalamudTextureWrap? texture = null, Vector4? color = null, bool defaultOpen = false, string? tooltip = null, string? trailing = null)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var height = RowHeight;
		var width = MathF.Max(32f * scale, ImGui.GetContentRegionAvail().X);
		var key = ImGui.GetID(id);
		var open = false;
		if (!leaf && !_open.TryGet(key, out open) && defaultOpen)
		{
			open = true;
			_open.Set(key, true);
		}

		var clicked = ImGui.InvisibleButton(id, new Vector2(width, height));
		var hovered = ImGui.IsItemHovered();
		var held = ImGui.IsItemActive();
		var doubleClicked = hovered && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left);
		var rightClicked = ImGui.IsItemClicked(ImGuiMouseButton.Right);
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();

		if (!leaf)
		{
			var io = ImGui.GetIO();
			var toggle = clicked && !(io.MouseReleased[0] && io.MouseClickedLastCount[0] >= 2);
			if (ImGui.IsItemFocused())
			{
				toggle |= (!open && (ImGui.IsKeyPressed(ImGuiKey.RightArrow) || ImGui.IsKeyPressed(ImGuiKey.GamepadDpadRight)))
					|| (open && (ImGui.IsKeyPressed(ImGuiKey.LeftArrow) || ImGui.IsKeyPressed(ImGuiKey.GamepadDpadLeft)));
			}

			if (toggle)
			{
				open = !open;
				_open.Set(key, open);
			}
		}

		var drawList = ImGui.GetWindowDrawList();
		if (selected)
		{
			drawList.AddRectFilled(min, max, M3.U32(s.SecondaryContainer, 0.85f), M3.ShapeSmall);
		}

		if (hovered || held)
		{
			drawList.AddRectFilled(min, max, M3.U32(s.OnSurface, held ? M3.StatePressed : M3.StateHover), M3.ShapeSmall);
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		var content = selected ? s.OnSecondaryContainer : s.OnSurfaceVariant;
		var chevronCenter = new Vector2(min.X + (ChevronSlot * 0.5f) + (2f * scale), min.Y + (height * 0.5f));
		if (!leaf)
		{
			var turn = M3Motion.Approach(key ^ 0x9E3779B9u, open ? 1f : 0f, M3Motion.FastDuration);
			M3Draw.Chevron(drawList, chevronCenter, turn, M3.Alpha(content, hovered ? 1f : 0.8f));
		}

		var x = min.X + ChevronSlot + (6f * scale);
		var lineHeight = ImGui.GetTextLineHeight();
		var iconSlot = MathF.Max(18f * scale, lineHeight);
		if (texture != null && M3Draw.Texture(drawList, texture, new Vector2(x, min.Y + ((height - iconSlot) * 0.5f)), iconSlot))
		{
			x += iconSlot + (8f * scale);
		}
		else if (icon != FontAwesomeIcon.None)
		{
			var iconSize = M3Draw.MeasureIcon(icon);
			M3Draw.Icon(drawList, icon, new Vector2(x, min.Y + ((height - iconSize.Y) * 0.5f)), color ?? (selected ? s.OnSecondaryContainer : s.Primary));
			x += iconSize.X + (8f * scale);
		}

		var trailingSize = string.IsNullOrEmpty(trailing) ? Vector2.Zero : ImGui.CalcTextSize(trailing);
		var available = max.X - x - (8f * scale);
		var showTrailing = trailingSize.X > 0f && available - trailingSize.X - (12f * scale) >= 24f * scale;
		var room = available - (showTrailing ? trailingSize.X + (12f * scale) : 0f);
		var text = M3Navigation.Truncate(label, MathF.Max(8f * scale, room));
		drawList.AddText(new Vector2(x, min.Y + ((height - lineHeight) * 0.5f)),
			M3.TextU32(color ?? (selected ? s.OnSecondaryContainer : s.OnSurface), 0.95f), text);

		if (showTrailing && trailing is not null)
		{
			drawList.AddText(new Vector2(max.X - (8f * scale) - trailingSize.X, min.Y + ((height - trailingSize.Y) * 0.5f)),
				M3.TextU32(s.OnSurfaceVariant, 0.85f), trailing);
		}

		M3Draw.FocusRing(min, max, M3.ShapeSmall);

		if (hovered)
		{
			M3Tooltip.Show(tooltip ?? (!ReferenceEquals(text, label) ? label : null));
		}

		ImGui.PushID(id);
		var branchOpen = open && !leaf;
		var indent = ChevronSlot;
		if (branchOpen)
		{
			ImGui.Indent(indent);
		}

		return new Scope(true, branchOpen, clicked, doubleClicked, rightClicked, indent, chevronCenter.X, max.Y);
	}

	public static void SetOpen(string id, bool open)
	{
		_open.Set(ImGui.GetID(id), open);
	}

	public static bool IsOpen(string id)
	{
		return _open.TryGet(ImGui.GetID(id), out var open) && open;
	}

	internal static void Reset()
	{
		_open.Clear();
	}

	public readonly struct Scope(bool active, bool open, bool clicked, bool doubleClicked, bool rightClicked, float indent, float guideX, float guideTop) : IDisposable
	{
		public bool Open => open;

		public bool Clicked => clicked;

		public bool DoubleClicked => doubleClicked;

		public bool RightClicked => rightClicked;

		public void Dispose()
		{
			if (!active)
			{
				return;
			}

			if (open)
			{
				ImGui.Unindent(indent);

				var bottom = ImGui.GetCursorScreenPos().Y - (4f * M3.Scale);
				if (bottom > guideTop)
				{
					ImGui.GetWindowDrawList().AddLine(new Vector2(guideX, guideTop), new Vector2(guideX, bottom),
						M3.U32(M3.Scheme.OutlineVariant, 0.6f), 1f * M3.Scale);
				}
			}

			ImGui.PopID();
		}
	}
}
