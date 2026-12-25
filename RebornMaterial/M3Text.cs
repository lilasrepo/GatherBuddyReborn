using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public enum M3TextStyle
{
	Body,

	Muted,

	Faint,

	Accent,

	Title,

	Heading,

	Label,

	Error,

	Warning,

	Success,

	Info,

	Mono,
}

public static class M3Text
{
	public static void Draw(string text, M3TextStyle style = M3TextStyle.Body, bool wrap = false)
	{
		using var scope = Push(style);
		if (wrap)
		{
			M3Draw.TextWrapped(text);
		}
		else
		{
			ImGui.TextUnformatted(text);
		}
	}

	public static void SectionHeader(string title, string? subtitle = null, string separator = " — ")
	{
		if (string.IsNullOrEmpty(subtitle))
		{
			Draw(title, M3TextStyle.Body);
			return;
		}

		Draw(title, M3TextStyle.Body);
		ImGui.SameLine(0f, 0f);
		using var scope = Push(M3TextStyle.Muted);
		ImGui.TextUnformatted(separator);
		ImGui.SameLine(0f, 0f);
		ImGui.TextUnformatted(subtitle);
	}

	public static void SubHeader(string title, string? subtitle = null)
	{
		Draw(title, M3TextStyle.Label);
		if (!string.IsNullOrEmpty(subtitle))
		{
			Draw(subtitle, M3TextStyle.Muted);
		}
	}

	public static void Bullet(string text, M3TextStyle style = M3TextStyle.Body, bool wrap = true, Vector4? dot = null)
	{
		var scale = M3.Scale;
		var indent = 22f * scale;

		using var scope = Push(style);
		var origin = ImGui.GetCursorScreenPos();
		ImGui.GetWindowDrawList().AddCircleFilled(
			new Vector2(origin.X + (9f * scale), origin.Y + (ImGui.GetTextLineHeight() * 0.5f)),
			2.5f * scale, dot is { } custom ? M3.U32(custom) : M3.U32(M3.Scheme.Primary, 0.9f), 12);

		ImGui.Indent(indent);
		if (wrap)
		{
			M3Draw.TextWrapped(text);
		}
		else
		{
			ImGui.TextUnformatted(text);
		}

		ImGui.Unindent(indent);
	}

	public static Vector2 Measure(string text, M3TextStyle style = M3TextStyle.Body)
	{
		var font = FontOf(style);
		if (font is { } pushed)
		{
			ImGui.PushFont(pushed);
			try
			{
				return ImGui.CalcTextSize(text);
			}
			finally
			{
				ImGui.PopFont();
			}
		}

		return ImGui.CalcTextSize(text);
	}

	public static Vector4 ColorOf(M3TextStyle style)
	{
		var s = M3.Scheme;
		return style switch
		{
			M3TextStyle.Muted or M3TextStyle.Label => s.OnSurfaceVariant,
			M3TextStyle.Faint => M3.Alpha(s.OnSurfaceVariant, 0.6f),
			M3TextStyle.Accent => s.Primary,
			M3TextStyle.Error => s.Error,
			M3TextStyle.Warning => s.Warning,
			M3TextStyle.Success => s.Success,
			M3TextStyle.Info => s.Info,
			_ => s.OnSurface,
		};
	}

	public static ImFontPtr? FontOf(M3TextStyle style)
	{
		return style switch
		{
			M3TextStyle.Title => M3.TitleMedium,
			M3TextStyle.Heading => M3.TitleLarge,
			M3TextStyle.Label => M3.LabelSmall,
			M3TextStyle.Mono => M3.Mono,
			_ => (ImFontPtr?)null,
		};
	}

	public static void Draw(string text, M3TypeRole role, Vector4? color = null, bool wrap = false)
	{
		using var scope = Push(role, color);
		if (wrap)
		{
			M3Draw.TextWrapped(text);
		}
		else
		{
			ImGui.TextUnformatted(text);
		}
	}

	public static Vector2 Measure(string text, M3TypeRole role)
	{
		ImGui.PushFont(M3.Font(role));
		try
		{
			return ImGui.CalcTextSize(text);
		}
		finally
		{
			ImGui.PopFont();
		}
	}

	public static Scope Push(M3TypeRole role, Vector4? color = null)
	{
		var font = M3.Font(role);
		var textColor = M3.TextColor(color ?? M3.Scheme.OnSurface);
		ImGui.PushFont(font);
		ImGui.PushStyleColor(ImGuiCol.Text, textColor);
		return new Scope(true, true);
	}

	public static Scope Push(M3TextStyle style)
	{
		var font = FontOf(style);
		var textColor = M3.TextColor(ColorOf(style));
		if (font is { } pushed)
		{
			ImGui.PushFont(pushed);
		}

		ImGui.PushStyleColor(ImGuiCol.Text, textColor);
		return new Scope(true, font.HasValue);
	}

	public readonly struct Scope(bool color, bool font) : IDisposable
	{
		public void Dispose()
		{
			if (color)
			{
				ImGui.PopStyleColor();
			}

			if (font)
			{
				ImGui.PopFont();
			}
		}
	}
}
