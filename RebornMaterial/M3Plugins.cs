using System.Text;

namespace RebornMaterial;

public readonly record struct M3PluginRequirement(string InternalName, string? DisplayName = null, Version? MinVersion = null)
{
	public string Name => DisplayName ?? InternalName;
}

public static class M3Plugins
{
	private const long SnapshotLifetimeMilliseconds = 1000;
	private static Dictionary<string, Version?>? _loaded;
	private static long _loadedAt;
	private static int _generation;

	public static bool IsLoaded(in M3PluginRequirement plugin)
	{
		return IsLoaded(Loaded(), plugin);
	}

	private static bool IsLoaded(Dictionary<string, Version?> loaded, in M3PluginRequirement plugin)
	{
		return loaded.TryGetValue(plugin.InternalName, out var version) && (plugin.MinVersion == null || version >= plugin.MinVersion);
	}

	public static bool AllLoaded(IReadOnlyList<M3PluginRequirement> plugins)
	{
		var loaded = Loaded();
		for (var i = 0; i < plugins.Count; i++)
		{
			if (!IsLoaded(loaded, plugins[i]))
			{
				return false;
			}
		}

		return true;
	}

	public static bool AnyLoaded(IReadOnlyList<M3PluginRequirement> plugins)
	{
		var loaded = Loaded();
		for (var i = 0; i < plugins.Count; i++)
		{
			if (IsLoaded(loaded, plugins[i]))
			{
				return true;
			}
		}

		return false;
	}

	public static string Describe(IReadOnlyList<M3PluginRequirement> plugins, bool any = false)
	{
		var loaded = Loaded();
		var ready = false;
		if (any)
		{
			for (var i = 0; i < plugins.Count; i++)
			{
				if (IsLoaded(loaded, plugins[i]))
				{
					ready = true;
					break;
				}
			}
		}
		else
		{
			ready = true;
			for (var i = 0; i < plugins.Count; i++)
			{
				if (!IsLoaded(loaded, plugins[i]))
				{
					ready = false;
					break;
				}
			}
		}

		var text = new StringBuilder(any
			? ready ? "Needs one of these plugins, and one is ready:" : "Needs one of these plugins installed and enabled:"
			: ready ? "Everything this needs is installed and enabled:" : "Needs these plugins installed and enabled:");

		for (var i = 0; i < plugins.Count; i++)
		{
			var plugin = plugins[i];
			var state = !loaded.TryGetValue(plugin.InternalName, out var version) ? "not installed or disabled"
				: plugin.MinVersion != null && version < plugin.MinVersion ? "outdated"
				: "ready";

			text.Append("\n• ").Append(plugin.Name);
			if (plugin.MinVersion != null)
			{
				text.Append(' ').Append(plugin.MinVersion).Append('+');
			}

			text.Append(": ").Append(state);
		}

		return text.ToString();
	}

	internal static void Invalidate()
	{
		Interlocked.Increment(ref _generation);
		Volatile.Write(ref _loaded, null);
	}

	private static Dictionary<string, Version?> Loaded()
	{
		var loaded = Volatile.Read(ref _loaded);
		var now = Environment.TickCount64;
		if (loaded != null && now - Volatile.Read(ref _loadedAt) < SnapshotLifetimeMilliseconds)
		{
			return loaded;
		}

		var generation = Volatile.Read(ref _generation);
		loaded = new Dictionary<string, Version?>(StringComparer.Ordinal);
		foreach (var installed in M3.PluginInterface.InstalledPlugins)
		{
			if (!installed.IsLoaded)
			{
				continue;
			}

			var version = installed.Version;
			if (!loaded.TryGetValue(installed.InternalName, out var existing) || version > existing)
			{
				loaded[installed.InternalName] = version;
			}
		}

		if (Volatile.Read(ref _generation) == generation)
		{
			Volatile.Write(ref _loadedAt, now);
			Volatile.Write(ref _loaded, loaded);
		}

		return loaded;
	}
}
