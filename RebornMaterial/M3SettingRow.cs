using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility.Raii;
using System.Text;

namespace RebornMaterial;

public static class M3SubGroup
{
	public static Scope Begin(Vector4? accent = null)
	{
		var scale = M3.Scale;
		var indent = 22f * scale;
		var start = ImGui.GetCursorScreenPos();
		ImGui.Indent(indent);
		ImGui.Dummy(new Vector2(0f, 2f * scale));

		return new Scope(start, indent, accent ?? M3.Scheme.OutlineVariant);
	}

	public struct Scope(Vector2 start, float indent, Vector4 accent) : IDisposable
	{
		private bool _disposed;

		public void Dispose()
		{
			if (_disposed || indent <= 0f)
			{
				return;
			}

			_disposed = true;

			var scale = M3.Scale;
			ImGui.Dummy(new Vector2(0f, 2f * scale));
			var end = ImGui.GetCursorScreenPos();
			ImGui.Unindent(indent);

			var x = start.X + (8f * scale);
			if (end.Y > start.Y)
			{
				ImGui.GetWindowDrawList().AddLine(
					new Vector2(x, start.Y + (2f * scale)),
					new Vector2(x, end.Y - (4f * scale)),
					M3.U32(accent, 0.45f), 2f * scale);
			}
		}
	}
}

public readonly struct M3RowInfo
{
	public Vector2 Min { get; init; }
	public Vector2 Max { get; init; }

	public Vector2 ControlPosition { get; init; }

	public float ControlWidth { get; init; }

	public bool Hovered { get; init; }

	public bool ControlBelow { get; init; }

	public string? Tooltip { get; init; }

	public Vector2 AccessoryPosition { get; init; }

	public float AccessorySize { get; init; }
}

public static class M3SettingRow
{
	private static float PaddingX => M3Style.Spacing(12f, 8f);
	private static float PaddingY => M3Style.Spacing(9f, 5f);
	private static float ControlGap => M3Style.Spacing(16f, 10f);
	private static float AccessoryGap => M3Style.Spacing(6f, 4f);

	private static float _reserveNext;

	public static M3RowInfo LastRow { get; private set; }

	public static M3RowInfo ReservedRow { get; private set; }

	public static void ReserveNext(float size)
	{
		_reserveNext = MathF.Max(0f, size);
	}

	private static float MinLabelWidth => 120f * M3.Scale;

	private static float RowWidth => MathF.Max(64f * M3.Scale, ImGui.GetContentRegionAvail().X - (M3Card.Depth > 0 ? M3Card.RightInset : 0f));

	private static float InnerWidth(float rowWidth, float iconWidth)
	{
		return MathF.Max(32f * M3.Scale, rowWidth - (PaddingX * 2f) - iconWidth);
	}

	private static float IconWidth(FontAwesomeIcon icon)
	{
		return icon == FontAwesomeIcon.None ? 0f : M3Draw.MeasureIcon(icon).X + (10f * M3.Scale);
	}

	private static string? TakeDescription(string label, ref string? supporting)
	{
		if (!M3.Settings.UiDescriptionTooltips || string.IsNullOrEmpty(label) || string.IsNullOrEmpty(supporting))
		{
			return null;
		}

		var description = supporting;
		supporting = null;
		return description;
	}

	public static float MaxControlWidth(FontAwesomeIcon leadingIcon = FontAwesomeIcon.None)
	{
		return InnerWidth(RowWidth, IconWidth(leadingIcon));
	}

	public static M3RowInfo Begin(
		string label,
		string? supporting,
		Vector2 controlSize,
		Vector4? labelColor = null,
		FontAwesomeIcon leadingIcon = FontAwesomeIcon.None,
		bool disabled = false,
		bool strikeThrough = false,
		IDalamudTextureWrap? leadingTexture = null,
		float leadingTextureSize = 32f)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var description = TakeDescription(label, ref supporting);
		var accessory = _reserveNext;
		_reserveNext = 0f;
		var accessoryRoom = accessory > 0f ? accessory + AccessoryGap : 0f;

		var min = ImGui.GetCursorScreenPos();
		var width = RowWidth;

		var texture = M3Draw.Usable(leadingTexture) ? leadingTexture : null;
		var textureExtent = texture == null ? 0f : leadingTextureSize * scale;
		var leadingIconSize = texture == null && leadingIcon != FontAwesomeIcon.None ? M3Draw.MeasureIcon(leadingIcon) : Vector2.Zero;
		var iconWidth = texture != null
			? textureExtent + (10f * scale)
			: leadingIcon != FontAwesomeIcon.None ? leadingIconSize.X + (10f * scale) : 0f;
		var textLeft = min.X + PaddingX + iconWidth;
		var innerWidth = InnerWidth(width, iconWidth);

		var hasControl = controlSize.X > 0f && controlSize.Y > 0f;
		var controlBelow = hasControl && innerWidth - controlSize.X - accessoryRoom - ControlGap < MinLabelWidth;
		var labelWidth = hasControl && !controlBelow
			? MathF.Max(32f * scale, innerWidth - controlSize.X - accessoryRoom - ControlGap)
			: MathF.Max(32f * scale, innerWidth - accessoryRoom);

		var labelSize = string.IsNullOrEmpty(label) ? Vector2.Zero : ImGui.CalcTextSize(label, false, labelWidth);

		var supportingHeight = 0f;
		if (!string.IsNullOrEmpty(supporting))
		{
			using var font = ImRaii.PushFont(M3.SupportingFont);
			supportingHeight = ImGui.CalcTextSize(supporting, false, innerWidth).Y + (4f * scale);
		}

		var headlineHeight = hasControl && !controlBelow
			? MathF.Max(labelSize.Y, controlSize.Y)
			: labelSize.Y;
		headlineHeight = MathF.Max(MathF.Max(headlineHeight, textureExtent), accessory);
		var belowHeight = hasControl && controlBelow ? controlSize.Y + (8f * scale) : 0f;
		var height = (PaddingY * 2f) + headlineHeight + supportingHeight + belowHeight;

		ImGui.Dummy(new Vector2(width, height));
		var max = ImGui.GetItemRectMax();
		var isDisabled = disabled || (ImGuiP.GetItemFlags() & ImGuiItemFlags.Disabled) != 0;
		var hovered = M3Draw.MouseOver(min, max);

		var drawList = ImGui.GetWindowDrawList();
		if (hovered && !isDisabled)
		{
			drawList.AddRectFilled(min, max, M3.U32(s.OnSurface, 0.045f), M3.ShapeSmall);
		}

		var contentColor = disabled
			? M3.Alpha(s.OnSurface, M3.DisabledContent)
			: labelColor ?? M3.Alpha(s.OnSurface, 0.95f);

		if (texture != null)
		{
			var textureMin = new Vector2(min.X + PaddingX, min.Y + PaddingY + ((headlineHeight - textureExtent) * 0.5f));
			drawList.AddImage(texture.Handle, textureMin, textureMin + new Vector2(textureExtent, textureExtent),
				Vector2.Zero, Vector2.One, M3.U32(Vector4.One, disabled ? M3.DisabledContent : 1f));
		}
		else if (leadingIcon != FontAwesomeIcon.None)
		{
			M3Draw.Icon(drawList, leadingIcon,
				new Vector2(min.X + PaddingX, min.Y + PaddingY + ((headlineHeight - leadingIconSize.Y) * 0.5f)),
				M3.Alpha(s.Primary, disabled ? M3.DisabledContent : 0.9f));
		}

		if (!string.IsNullOrEmpty(label))
		{
			var labelY = min.Y + PaddingY + ((headlineHeight - labelSize.Y) * 0.5f);
			_ = M3Draw.WrappedText(label, new Vector2(textLeft, labelY), labelWidth, contentColor);

			if (strikeThrough)
			{
				StrikeLines(drawList, label, new Vector2(textLeft, labelY), labelWidth, M3.U32(contentColor, 0.7f), 1f * scale);
			}
		}

		if (!string.IsNullOrEmpty(supporting))
		{
			using var font = ImRaii.PushFont(M3.SupportingFont);
			_ = M3Draw.WrappedText(supporting,
				new Vector2(textLeft, min.Y + PaddingY + headlineHeight + (4f * scale)),
				innerWidth,
				M3.Alpha(s.OnSurfaceVariant, disabled ? M3.DisabledContent : 1f));
		}

		var controlPosition = controlBelow
			? new Vector2(textLeft, min.Y + PaddingY + headlineHeight + supportingHeight + (8f * scale))
			: new Vector2(max.X - PaddingX - controlSize.X, min.Y + PaddingY + ((headlineHeight - controlSize.Y) * 0.5f));

		if (hasControl)
		{
			ImGui.SetCursorScreenPos(controlPosition);
		}

		var accessoryX = hasControl && !controlBelow
			? controlPosition.X - AccessoryGap - accessory
			: max.X - PaddingX - accessory;

		LastRow = new M3RowInfo
		{
			Min = min,
			Max = max,
			ControlPosition = controlPosition,
			ControlWidth = controlSize.X,
			Hovered = hovered,
			ControlBelow = controlBelow,
			Tooltip = description,
			AccessoryPosition = new Vector2(accessoryX, min.Y + PaddingY + ((headlineHeight - accessory) * 0.5f)),
			AccessorySize = accessory,
		};
		if (accessory > 0f)
		{
			ReservedRow = LastRow;
		}

		return LastRow;
	}

	private static void StrikeLines(ImDrawListPtr drawList, string label, Vector2 origin, float wrapWidth, uint color, float thickness)
	{
		var font = ImGui.GetFont();
		var fontScale = ImGui.GetFontSize() / font.FontSize;
		var lineHeight = ImGui.GetTextLineHeight();
		var byteCount = Encoding.UTF8.GetByteCount(label);
		var utf8 = byteCount <= 512 ? stackalloc byte[byteCount] : new byte[byteCount];
		_ = Encoding.UTF8.GetBytes(label, utf8);

		var y = origin.Y + (lineHeight * 0.5f);
		ReadOnlySpan<byte> rest = utf8;
		while (!rest.IsEmpty)
		{
			var newline = rest.IndexOf((byte)'\n');
			var paragraph = newline < 0 ? rest : rest[..newline];
			rest = newline < 0 ? [] : rest[(newline + 1)..];

			do
			{
				var cut = paragraph.IsEmpty ? 0 : font.CalcWordWrapPositionA(fontScale, paragraph, wrapWidth);
				if (!paragraph.IsEmpty && cut <= 0)
				{
					cut = 1;
					while (cut < paragraph.Length && (paragraph[cut] & 0xC0) == 0x80)
					{
						cut++;
					}
				}

				cut = Math.Min(cut, paragraph.Length);
				var lineSpan = cut > 0 ? paragraph[..cut].TrimEnd(" \t"u8) : [];
				var width = lineSpan.Length > 0 ? MathF.Min(ImGui.CalcTextSize(lineSpan).X, wrapWidth) : 0f;
				if (width > 0f)
				{
					drawList.AddLine(new Vector2(origin.X, y), new Vector2(origin.X + width, y), color, thickness);
				}

				paragraph = paragraph[cut..].TrimStart(" \t"u8);
				y += lineHeight;
			}
			while (!paragraph.IsEmpty);
		}
	}

	public static void End(in M3RowInfo row)
	{
		if (row.Hovered && !M3Tooltip.ShownThisFrame)
		{
			M3Tooltip.Show(row.Tooltip);
		}

		ImGui.SetCursorScreenPos(new Vector2(row.Min.X, row.Max.Y));
		ImGui.Dummy(new Vector2(row.Max.X - row.Min.X, 2f * M3.Scale));
	}

	public static bool NavigationRow(string id, string label, string? supporting, FontAwesomeIcon leadingIcon, FontAwesomeIcon trailingIcon, Vector4? accent = null, bool enabled = true)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var tone = accent ?? s.Primary;
		var description = TakeDescription(label, ref supporting);
		var width = RowWidth;

		var leadingIconSize = leadingIcon == FontAwesomeIcon.None ? Vector2.Zero : M3Draw.MeasureIcon(leadingIcon);
		var trailingIconSize = trailingIcon == FontAwesomeIcon.None ? Vector2.Zero : M3Draw.MeasureIcon(trailingIcon);
		var iconWidth = leadingIcon == FontAwesomeIcon.None ? 0f : leadingIconSize.X + (12f * scale);
		var trailingWidth = trailingIcon == FontAwesomeIcon.None ? 0f : trailingIconSize.X + (12f * scale);
		var textWidth = MathF.Max(32f * scale, width - (PaddingX * 2f) - iconWidth - trailingWidth);

		var labelSize = ImGui.CalcTextSize(label, false, textWidth);
		var supportingHeight = 0f;
		if (!string.IsNullOrEmpty(supporting))
		{
			using var font = ImRaii.PushFont(M3.SupportingFont);
			supportingHeight = ImGui.CalcTextSize(supporting, false, textWidth).Y + (4f * scale);
		}

		var height = (PaddingY * 2f) + labelSize.Y + supportingHeight;
		bool pressed;
		using (ImRaii.PushStyle(ImGuiStyleVar.DisabledAlpha, 1f, !enabled))
		using (ImRaii.Disabled(!enabled))
		{
			pressed = ImGui.InvisibleButton(id, new Vector2(width, height)) && enabled;
		}

		var mouseOver = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem | ImGuiHoveredFlags.AllowWhenDisabled);
		var hovered = enabled && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
		var held = enabled && ImGui.IsItemActive();
		var min = ImGui.GetItemRectMin();
		var max = ImGui.GetItemRectMax();
		var drawList = ImGui.GetWindowDrawList();
		var dim = enabled ? 1f : M3.DisabledContent;
		M3Draw.FocusRing(min, max, M3.ShapeSmall);

		if (hovered || held)
		{
			drawList.AddRectFilled(min, max, M3.U32(s.OnSurface, held ? M3.StatePressed : M3.StateHover), M3.ShapeSmall);
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		if (mouseOver || M3Tooltip.ItemFocused())
		{
			M3Tooltip.Show(description);
		}

		var textLeft = min.X + PaddingX + iconWidth;
		if (leadingIcon != FontAwesomeIcon.None)
		{
			M3Draw.Icon(drawList, leadingIcon, new Vector2(min.X + PaddingX, min.Y + PaddingY + ((labelSize.Y - leadingIconSize.Y) * 0.5f)), M3.Alpha(tone, dim));
		}

		_ = M3Draw.WrappedText(label, new Vector2(textLeft, min.Y + PaddingY), textWidth, M3.Alpha(s.OnSurface, 0.95f * dim));

		if (!string.IsNullOrEmpty(supporting))
		{
			using var font = ImRaii.PushFont(M3.SupportingFont);
			_ = M3Draw.WrappedText(supporting, new Vector2(textLeft, min.Y + PaddingY + labelSize.Y + (4f * scale)), textWidth,
				M3.Alpha(s.OnSurfaceVariant, dim));
		}

		if (trailingIcon != FontAwesomeIcon.None)
		{
			M3Draw.Icon(drawList, trailingIcon,
				new Vector2(max.X - PaddingX - trailingIconSize.X, min.Y + ((height - trailingIconSize.Y) * 0.5f)),
				M3.Alpha(s.OnSurfaceVariant, (hovered ? 1f : 0.7f) * dim));
		}

		ImGui.SetCursorScreenPos(new Vector2(min.X, max.Y));
		ImGui.Dummy(new Vector2(width, 2f * scale));
		return pressed;
	}
}
