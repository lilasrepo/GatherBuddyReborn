using System.Globalization;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public readonly record struct M3Cooldown(bool IsCoolingDown, float RecastTime, float Elapsed, int CurrentCharges = 0, int MaxCharges = 0);

public static class M3ActionIcon
{
	private static readonly string[] CooldownLabels = CreateCooldownLabels();

	private static string[] CreateCooldownLabels()
	{
		var labels = new string[301];
		for (var i = 0; i < labels.Length; i++)
		{
			labels[i] = i.ToString(CultureInfo.InvariantCulture);
		}

		return labels;
	}
	public static float Rounding(float size)
	{
		return MathF.Min(M3.ShapeSmall, size * 0.18f);
	}

	public static bool Draw(string id, uint iconId, float size, M3Cooldown? cooldown = null, bool enabled = true, string? tooltip = null)
	{
		return Draw(id, GameIcon(iconId), size, cooldown, enabled, tooltip);
	}

	public static bool Draw(string id, IDalamudTextureWrap? texture, float size, M3Cooldown? cooldown = null, bool enabled = true, string? tooltip = null)
	{
		var s = M3.Scheme;

		size = float.IsFinite(size) ? MathF.Max(size, 1f) : 1f;
		var extent = new Vector2(size, size);

		bool pressed;
		using (ImRaii.PushStyle(ImGuiStyleVar.DisabledAlpha, 1f, !enabled))
		using (ImRaii.Disabled(!enabled))
		{
			pressed = ImGui.InvisibleButton(id, extent) && enabled;
		}

		var mouseOver = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem | ImGuiHoveredFlags.AllowWhenDisabled);
		var hovered = enabled && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
		var held = enabled && ImGui.IsItemActive();
		var min = ImGui.GetItemRectMin();
		var max = min + extent;
		var drawList = ImGui.GetWindowDrawList();
		var rounding = Rounding(size);

		if (!Image(drawList, texture, min, max, rounding, enabled ? 1f : M3.DisabledContent))
		{
			EmptySlot(drawList, min, max, rounding);
		}
		else
		{
			if (cooldown is { } recast && enabled)
			{
				Cooldown(drawList, recast, min, max, rounding);
			}

			drawList.AddRect(min, max, M3.U32(s.OutlineVariant, 0.8f), rounding, ImDrawFlags.None, 1f * M3.Scale);
		}

		if (hovered || held)
		{
			drawList.AddRectFilled(min, max, M3.U32(s.OnSurface, held ? M3.StatePressed : M3.StateHover), rounding);
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
		}

		M3Draw.FocusRing(min, max, rounding);

		if (mouseOver)
		{
			M3Tooltip.Show(tooltip);
		}

		return pressed;
	}

	public static IDalamudTextureWrap? GameIcon(uint iconId, bool highResolution = true, bool hq = false)
	{
		if (iconId == 0 || !M3Services.TextureProvider.TryGetFromGameIcon(new GameIconLookup(iconId, hq, highResolution), out var icon))
		{
			return null;
		}

		return icon.GetWrapOrDefault();
	}

	public static bool Image(ImDrawListPtr drawList, IDalamudTextureWrap? texture, Vector2 min, Vector2 max, float rounding, float alpha = 1f)
	{
		if (!M3Draw.Usable(texture))
		{
			return false;
		}

		drawList.AddImageRounded(texture.Handle, min, max, Vector2.Zero, Vector2.One, M3.U32(Vector4.One, alpha), rounding);
		return true;
	}

	public static void EmptySlot(ImDrawListPtr drawList, Vector2 min, Vector2 max, float rounding)
	{
		var s = M3.Scheme;
		drawList.AddRectFilled(min, max, M3.U32(s.SurfaceContainerLowest, 0.55f), rounding);
		drawList.AddRect(min, max, M3.U32(s.OutlineVariant, 0.6f), rounding, ImDrawFlags.None, 1f * M3.Scale);
	}

	private static void Cooldown(ImDrawListPtr drawList, M3Cooldown cooldown, Vector2 min, Vector2 max, float rounding)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var size = max.X - min.X;
		var center = (min + max) * 0.5f;

		if (cooldown.IsCoolingDown)
		{
			var recast = float.IsFinite(cooldown.RecastTime) ? cooldown.RecastTime : 0f;
			var rawElapsed = float.IsFinite(cooldown.Elapsed) ? MathF.Max(0f, cooldown.Elapsed) : 0f;
			var elapsed = recast <= 0f ? 0f
				: cooldown.MaxCharges > 1 ? rawElapsed % recast
				: Math.Clamp(rawElapsed, 0f, recast);

			var usable = cooldown.MaxCharges > 1 && cooldown.CurrentCharges > 0;
			drawList.AddRectFilled(min, max, M3.U32(s.Scrim, usable ? 0.25f : 0.6f), rounding);

			if (recast > 0f && size >= 28f * scale)
			{
				var thickness = MathF.Max(2f * scale, size * 0.06f);
				var radius = (size * 0.5f) - thickness - (3f * scale);
				drawList.AddCircle(center, radius, M3.U32(s.OnSurface, 0.2f), 32, thickness);
				M3Draw.Arc(drawList, center, radius, 0f, elapsed / recast, s.Primary, thickness);
			}

			var remaining = recast <= 0f ? 0 : Math.Max(1, (int)MathF.Ceiling(recast - elapsed));
			var text = remaining < CooldownLabels.Length ? CooldownLabels[remaining] : remaining.ToString(CultureInfo.InvariantCulture);
			var textSize = ImGui.CalcTextSize(text);
			var textPosition = center - (textSize * 0.5f);
			drawList.AddText(textPosition + (new Vector2(1f, 1f) * scale), M3.TextU32(s.Scrim, 0.8f), text);
			drawList.AddText(textPosition, M3.TextU32(s.OnSurface), text);
		}

		if (cooldown.MaxCharges > 1)
		{
			Charges(drawList, cooldown.CurrentCharges, cooldown.MaxCharges, min, max);
		}
	}

	private static void Charges(ImDrawListPtr drawList, int current, int maximum, Vector2 min, Vector2 max)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var size = max.X - min.X;
		var inset = 4f * scale;
		var usableWidth = size - (inset * 2f);
		if (usableWidth <= 2f)
		{
			return;
		}

		var radius = MathF.Max(1f, MathF.Min(MathF.Max(2f * scale, size * 0.045f), usableWidth / (maximum * 3.2f)));
		var gap = radius * 1.2f;
		var rowWidth = (maximum * radius * 2f) + ((maximum - 1) * gap);
		var y = max.Y - radius - inset;
		var x = ((min.X + max.X) * 0.5f) - (rowWidth * 0.5f) + radius;

		var pad = 2f * scale;
		drawList.AddRectFilled(
			new Vector2(x - radius - pad, y - radius - pad),
			new Vector2(x - radius + rowWidth + pad, y + radius + pad),
			M3.U32(s.Scrim, 0.55f), radius + pad);

		for (var i = 0; i < maximum; i++)
		{
			var pip = new Vector2(x + (i * ((radius * 2f) + gap)), y);
			if (i < current)
			{
				drawList.AddCircleFilled(pip, radius, M3.U32(s.Primary), 12);
			}
			else
			{
				drawList.AddCircle(pip, MathF.Max(0.5f, radius - (0.5f * scale)), M3.U32(s.OnSurface, 0.6f), 12, 1f * scale);
			}
		}
	}
}
