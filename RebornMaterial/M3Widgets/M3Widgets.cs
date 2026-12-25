using System.Globalization;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public static partial class M3Widgets
{
	private const ImGuiHoveredFlags ActiveHoverFlags = ImGuiHoveredFlags.AllowWhenBlockedByActiveItem;
	private const ImGuiHoveredFlags MouseOverFlags = ActiveHoverFlags | ImGuiHoveredFlags.AllowWhenDisabled;

	private static bool IsHovered(bool enabled)
	{
		return enabled && ImGui.IsItemHovered(ActiveHoverFlags);
	}

	private static float TextureIconSize => MathF.Max(18f * M3.Scale, ImGui.GetTextLineHeight());

	private static bool DisabledButton(string id, Vector2 size, bool enabled, ImGuiButtonFlags flags = ImGuiButtonFlags.None)
	{
		using (ImRaii.PushStyle(ImGuiStyleVar.DisabledAlpha, 1f, !enabled))
		using (ImRaii.Disabled(!enabled))
		{
			return ImGui.InvisibleButton(id, size, flags) && enabled;
		}
	}

	private static bool DisabledButton(ReadOnlySpan<char> id, Vector2 size, bool enabled, ImGuiButtonFlags flags = ImGuiButtonFlags.None)
	{
		using (ImRaii.PushStyle(ImGuiStyleVar.DisabledAlpha, 1f, !enabled))
		using (ImRaii.Disabled(!enabled))
		{
			return ImGui.InvisibleButton(id, size, flags) && enabled;
		}
	}

	private static float IconSlotWidth(FontAwesomeIcon icon, IDalamudTextureWrap? texture)
	{
		return M3Draw.Usable(texture) ? TextureIconSize : icon == FontAwesomeIcon.None ? 0f : M3Draw.MeasureIcon(icon).X;
	}

	private static void DrawIconSlot(ImDrawListPtr drawList, FontAwesomeIcon icon, IDalamudTextureWrap? texture, float x, float top, float height, Vector4 color, float alpha = 1f)
	{
		if (texture != null)
		{
			var size = TextureIconSize;
			if (M3Draw.Texture(drawList, texture, new Vector2(x, top + ((height - size) * 0.5f)), size, alpha))
			{
				return;
			}
		}

		if (icon != FontAwesomeIcon.None)
		{
			var iconSize = M3Draw.MeasureIcon(icon);
			M3Draw.Icon(drawList, icon, new Vector2(x, top + ((height - iconSize.Y) * 0.5f)), color);
		}
	}

	private static ImRaii.Color PushClearFrame()
	{
		return ImRaii.PushColor(ImGuiCol.FrameBg, new Vector4(0f, 0f, 0f, 0f))
			.Push(ImGuiCol.FrameBgHovered, new Vector4(0f, 0f, 0f, 0f))
			.Push(ImGuiCol.FrameBgActive, new Vector4(0f, 0f, 0f, 0f));
	}

	private static (string Label, string Id) SplitLabel(string label)
	{
		var hidden = label.IndexOf("##", StringComparison.Ordinal);
		if (hidden < 0)
		{
			return (label, label);
		}

		var visible = label[..hidden];
		if (hidden + 2 < label.Length && label[hidden + 2] == '#')
		{
			var trailing = label[(hidden + 3)..];
			return (visible, string.IsNullOrEmpty(trailing) ? visible : trailing);
		}

		return (visible, label);
	}

	private static ReadOnlySpan<char> SplitLabelSpan(string label, out ReadOnlySpan<char> id)
	{
		id = label;
		var hidden = label.IndexOf("##", StringComparison.Ordinal);
		return hidden < 0 ? label : label.AsSpan(0, hidden);
	}

	private readonly record struct NumericFormat(int Start, int End, char Specifier, int Width, int Precision, bool Left, bool Zero, char Sign);

	private static bool TryParseFormat(string? format, out NumericFormat parsed)
	{
		parsed = default;
		if (string.IsNullOrEmpty(format) || format.Contains('\0'))
		{
			return false;
		}

		for (var i = 0; i < format.Length; i++)
		{
			if (format[i] != '%')
			{
				continue;
			}

			var start = i++;
			if (i < format.Length && format[i] == '%')
			{
				continue;
			}

			if (parsed.End != 0)
			{
				return false;
			}

			var left = false;
			var zero = false;
			var sign = '\0';
			while (i < format.Length && format[i] is '-' or '+' or ' ' or '0')
			{
				left |= format[i] == '-';
				zero |= format[i] == '0';
				if (format[i] == '+' || (format[i] == ' ' && sign == '\0'))
				{
					sign = format[i];
				}

				i++;
			}

			var width = 0;
			while (i < format.Length && char.IsAsciiDigit(format[i]))
			{
				width = (width * 10) + (format[i++] - '0');
				if (width > 64)
				{
					return false;
				}
			}

			var precision = 6;
			if (i < format.Length && format[i] == '.')
			{
				i++;
				precision = 0;
				while (i < format.Length && char.IsAsciiDigit(format[i]))
				{
					precision = (precision * 10) + (format[i++] - '0');
					if (precision > 15)
					{
						return false;
					}
				}
			}

			if (i >= format.Length || i - start >= 16 || format[i] is not ('f' or 'F' or 'g' or 'G' or 'e' or 'E' or 'd' or 'i' or 'u'))
			{
				return false;
			}

			parsed = new(start, i + 1, format[i], width, precision, left, zero, sign);
		}

		return parsed.End != 0;
	}

	private static string NativeFloatFormat(string? format)
	{
		return TryParseFormat(format, out var parsed) && parsed.Specifier is not ('d' or 'i' or 'u') ? format! : "%.2f";
	}

	internal static string FormatValue(string format, float value)
	{
		if (!float.IsFinite(value))
		{
			return "-";
		}

		if (!TryParseFormat(format, out var parsed))
		{
			return value.ToString("F2", CultureInfo.InvariantCulture);
		}

		Span<char> buffer = stackalloc char[64];
		int length;
		if (parsed.Specifier == 'u')
		{
			var clamped = (uint)Math.Clamp(Math.Truncate((double)value), 0d, uint.MaxValue);
			_ = clamped.TryFormat(buffer, out length, provider: CultureInfo.InvariantCulture);
		}
		else if (parsed.Specifier is 'd' or 'i')
		{
			var clamped = (int)Math.Clamp(Math.Truncate((double)value), int.MinValue, int.MaxValue);
			_ = clamped.TryFormat(buffer, out length, provider: CultureInfo.InvariantCulture);
		}
		else
		{
			Span<char> spec = stackalloc char[3];
			spec[0] = parsed.Specifier;
			var precision = parsed.Specifier is 'g' or 'G' ? Math.Max(1, parsed.Precision) : parsed.Precision;
			_ = precision.TryFormat(spec[1..], out var digits, provider: CultureInfo.InvariantCulture);
			if (!value.TryFormat(buffer, out length, spec[..(digits + 1)], CultureInfo.InvariantCulture))
			{
				return value.ToString("F2", CultureInfo.InvariantCulture);
			}

			if (parsed.Specifier is 'e' or 'E' && buffer[length - 3] == '0')
			{
				buffer[(length - 2)..length].CopyTo(buffer[(length - 3)..]);
				length--;
			}
		}

		var sign = buffer[0] == '-' ? '-' : parsed.Sign;
		var number = buffer[(buffer[0] == '-' ? 1 : 0)..length];
		var signLength = sign == '\0' ? 0 : 1;
		var padding = Math.Max(0, parsed.Width - number.Length - signLength);
		Span<char> result = stackalloc char[64];
		result.Fill(' ');
		var offset = parsed.Left || parsed.Zero ? 0 : padding;
		if (signLength != 0)
		{
			result[offset++] = sign;
		}

		if (parsed.Zero && !parsed.Left)
		{
			result.Slice(offset, padding).Fill('0');
			offset += padding;
		}

		number.CopyTo(result[offset..]);
		var formatted = result[..(number.Length + signLength + padding)];
		var prefix = format.AsSpan(0, parsed.Start);
		var suffix = format.AsSpan(parsed.End);
		var totalMax = prefix.Length + formatted.Length + suffix.Length;
		Span<char> output = totalMax <= 128 ? stackalloc char[totalMax] : new char[totalMax];
		var pos = CopyUnescaped(prefix, output);
		formatted.CopyTo(output[pos..]);
		pos += formatted.Length;
		pos += CopyUnescaped(suffix, output[pos..]);
		return new string(output[..pos]);
	}

	private static int CopyUnescaped(ReadOnlySpan<char> source, Span<char> destination)
	{
		var written = 0;
		for (var i = 0; i < source.Length; i++)
		{
			var c = source[i];
			destination[written++] = c;
			if (c == '%' && i + 1 < source.Length && source[i + 1] == '%')
			{
				i++;
			}
		}

		return written;
	}

	internal static void Reset()
	{
		ResetButtons();
		ResetColorSwatch();
		ResetCombos();
		ResetRows();
		ResetSliders();
		ResetNumberFields();
		ResetStructure();
		ResetHotkeys();
		ResetReorder();
		ResetRange();
		ResetCopy();
		ResetTextFields();
	}
}
