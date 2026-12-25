using Dalamud.Interface.Windowing;

namespace RebornMaterial;

public sealed class M3WindowAppearanceStore
{
	private readonly Dictionary<M3Window, (string Id, float? Opacity, float? Blur)> _known = [];
	private bool _pending;

	public bool Pending => _pending;

	public bool Sync(WindowSystem windowSystem, Dictionary<string, float> opacities, Dictionary<string, float> blurs, bool includeClosed = false)
	{
		var changed = false;
		foreach (var window in windowSystem.Windows)
		{
			if (window is not M3Window m3)
			{
				continue;
			}

			var blurWindow = m3 as IM3BackgroundBlur;
			if (!_known.TryGetValue(m3, out var known))
			{
				var id = StableId(m3.WindowName);
				m3.WindowOpacity = opacities.TryGetValue(id, out var opacity) ? NormalizeOpacity(opacity) : null;
				if (blurWindow != null)
				{
					blurWindow.BackgroundBlur = blurs.TryGetValue(id, out var blur) ? NormalizeBlur(blur) : null;
				}

				_known[m3] = (id, m3.WindowOpacity, blurWindow?.BackgroundBlur);
				continue;
			}

			if (!includeClosed && !m3.IsOpen)
			{
				continue;
			}

			var currentOpacity = m3.WindowOpacity;
			var currentBlur = blurWindow?.BackgroundBlur;
			if (currentOpacity == known.Opacity && currentBlur == known.Blur)
			{
				continue;
			}

			_known[m3] = (known.Id, currentOpacity, currentBlur);
			Store(opacities, known.Id, NormalizeOpacity(currentOpacity));
			if (blurWindow != null)
			{
				Store(blurs, known.Id, NormalizeBlur(currentBlur));
			}

			changed = true;
		}

		return changed;
	}

	public void Update(WindowSystem windowSystem, Dictionary<string, float> opacities, Dictionary<string, float> blurs, Action save)
	{
		if (Sync(windowSystem, opacities, blurs))
		{
			_pending = true;
		}

		if (_pending && !ImGui.IsAnyItemActive())
		{
			_pending = false;
			save();
		}
	}

	public void Flush(WindowSystem windowSystem, Dictionary<string, float> opacities, Dictionary<string, float> blurs, Action save)
	{
		if (Sync(windowSystem, opacities, blurs, includeClosed: true) || _pending)
		{
			_pending = false;
			save();
		}
	}

	public void Forget(Window window)
	{
		if (window is M3Window m3)
		{
			_known.Remove(m3);
		}
	}

	public static Dictionary<string, float> NormalizeOpacities(Dictionary<string, float>? values)
	{
		return Normalize(values, NormalizeOpacity);
	}

	public static Dictionary<string, float> NormalizeBlurs(Dictionary<string, float>? values)
	{
		return Normalize(values, NormalizeBlur);
	}

	public static float? NormalizeOpacity(float? value)
	{
		return value is not { } opacity || float.IsNaN(opacity) || opacity >= 0.995f ? null : Math.Clamp(opacity, 0.1f, 1f);
	}

	public static float? NormalizeBlur(float? value)
	{
		return value is not { } blur || float.IsNaN(blur) || blur <= 0.005f ? null : Math.Clamp(blur, 0f, 1f);
	}

	public static string StableId(string windowName)
	{
		var index = windowName.IndexOf("###", StringComparison.Ordinal);
		return index >= 0 ? windowName[(index + 3)..] : windowName;
	}

	private static Dictionary<string, float> Normalize(Dictionary<string, float>? values, Func<float?, float?> normalize)
	{
		var result = new Dictionary<string, float>();
		if (values == null)
		{
			return result;
		}

		foreach (var (id, value) in values)
		{
			if (!string.IsNullOrEmpty(id) && normalize(value) is { } normalized)
			{
				result[id] = normalized;
			}
		}

		return result;
	}

	private static void Store(Dictionary<string, float> values, string id, float? value)
	{
		if (value is { } stored)
		{
			values[id] = stored;
		}
		else
		{
			values.Remove(id);
		}
	}
}
