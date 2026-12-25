using Dalamud.Interface.FontIdentifier;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;

namespace RebornMaterial;

public enum M3Script : byte
{
	Japanese,
	Korean,
	ChineseSimplified,
	ChineseTraditional,
}

public readonly record struct M3ExtraGlyphs(M3Script Script, string Text);

public static class M3Fonts
{
	private static volatile (int FontNo, ushort[] Ranges)[] _extraGlyphs = [];
	private static string _extraGlyphsKey = string.Empty;

	internal static bool HasExtraGlyphs => _extraGlyphs.Length > 0;
	private const int GameFontCapacity = 12;
	private const int DefaultFontCapacity = 4;
	private const int MonoFontCapacity = 4;

	private sealed class CachedFont(IFontHandle handle, IFontAtlas? ownAtlas = null) : IDisposable
	{
		public IFontHandle Handle { get; } = handle;
		public int LastUsedFrame { get; set; }
		public int ResolvedFrame { get; set; } = -1;
		public ImFontPtr Resolved { get; set; }

		public void Dispose()
		{
			Handle.Dispose();
			ownAtlas?.Dispose();
		}
	}

	private static readonly Dictionary<int, CachedFont> _handles = [];
	private static readonly Dictionary<int, CachedFont> _defaultHandles = [];
	private static readonly Dictionary<int, CachedFont> _monoHandles = [];

	private const int MinFontPx = 1;
	private const int MaxFontPx = 256;

	private static int FontKey(float size)
	{
		return float.IsFinite(size) ? Math.Clamp((int)MathF.Round(size), MinFontPx, MaxFontPx) : MinFontPx;
	}

	public static ImFontPtr GetFont(float size)
	{
		var key = FontKey(size);

		return Resolve(_handles, GameFontCapacity, key, static px => new CachedFont(_extraGlyphs.Length == 0
			? M3.PluginInterface.UiBuilder.FontAtlas.NewGameFontHandle(new GameFontStyle(GameFontFamily.Axis, px))
			: M3.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(e => e.OnPreBuild(tk =>
			{
				var font = tk.AddGameGlyphs(new GameFontStyle(GameFontFamily.Axis, px), null, default);
				AttachExtraGlyphs(tk, font, px);
				tk.Font = font;
			}))));
	}

	public static ImFontPtr GetDefaultFont(float scale)
	{
		var key = FontKey(M3.PluginInterface.UiBuilder.FontDefaultSizePx * scale);

		return Resolve(_defaultHandles, DefaultFontCapacity, key, static px =>
		{
			var atlas = M3.PluginInterface.UiBuilder.CreateFontAtlas(FontAtlasAutoRebuildMode.Async, debugName: $"GatherBuddyReborn:Default{px}");
			return new CachedFont(atlas.NewDelegateFontHandle(e => e.OnPreBuild(tk => AddDefaultFont(tk, px))), atlas);
		});
	}

	private static readonly ushort[] _baseRanges = [0x0020, 0x33FF, 0];
	private static readonly ushort[] _chineseRanges = [0x3400, 0xFFEF, 0];

	// porting-note: TC-only. Dalamud's ImGui never finishes an atlas build, and leaks memory, when a font source starts
	// on a texture with no room for any of its glyphs (Microsoft JhengHei UI at 32px). Each size gets its own atlas and
	// the Chinese glyphs are packed last, so every source starts with free space. Same as Lifestream's BadgeFontHandle.
	private static void AddDefaultFont(IFontAtlasBuildToolkitPreBuild tk, int px)
	{
		if (M3.PluginInterface.UiBuilder.DefaultFontSpec is not SingleFontSpec { FontId: SystemFontId } spec)
		{
			AttachExtraGlyphs(tk, tk.AddDalamudDefaultFont(px), px);
			return;
		}

		var font = (spec with { SizePx = px, GlyphRanges = _baseRanges }).AddToBuildToolkit(tk);
		_ = tk.AddGameSymbol(new SafeFontConfig { SizePx = px, MergeFont = font });
		AttachExtraGlyphs(tk, font, px);
		tk.AttachWindowsDefaultFont(System.Globalization.CultureInfo.GetCultureInfo("zh-TW"), new SafeFontConfig
		{
			SizePx = px,
			GlyphRanges = _chineseRanges,
			MergeFont = font,
			GlyphOffset = new Vector2(0, MathF.Round(px * (spec.LineHeight - 1) / 2)),
		});
		tk.Font = font;
	}

	public static void SetExtraGlyphs(IEnumerable<M3ExtraGlyphs> sets)
	{
		var glyphs = new SortedDictionary<int, SortedSet<char>>();
		foreach (var set in sets)
		{
			if (string.IsNullOrEmpty(set.Text))
			{
				continue;
			}

			var fontNo = FontNumber(set.Script);
			if (!glyphs.TryGetValue(fontNo, out var chars))
			{
				chars = [];
				glyphs[fontNo] = chars;
			}

			foreach (var c in set.Text)
			{
				if (c > '\u007F' && !char.IsSurrogate(c))
				{
					_ = chars.Add(c);
				}
			}
		}

		var keyBuilder = new System.Text.StringBuilder();
		List<(int FontNo, ushort[] Ranges)> extraGlyphs = [];
		foreach (var (fontNo, chars) in glyphs)
		{
			if (chars.Count == 0)
			{
				continue;
			}

			_ = keyBuilder.Append(fontNo).Append(':');
			foreach (var c in chars)
			{
				_ = keyBuilder.Append(c);
			}

			_ = keyBuilder.Append('|');
			extraGlyphs.Add((fontNo, ToRanges(chars)));
		}

		var key = keyBuilder.ToString();
		if (key == _extraGlyphsKey)
		{
			return;
		}

		_extraGlyphsKey = key;
		_extraGlyphs = [.. extraGlyphs];

		if (M3.IsInitialized)
		{
			DisposeAll();
		}
	}

	private static int FontNumber(M3Script script) => script switch
	{
		M3Script.Korean => 1,
		M3Script.ChineseSimplified => 2,
		M3Script.ChineseTraditional => 3,
		_ => 0,
	};

	private static ushort[] ToRanges(SortedSet<char> chars)
	{
		List<ushort> ranges = [];
		var start = -1;
		var end = -1;
		foreach (var c in chars)
		{
			if (start >= 0 && c == end + 1)
			{
				end = c;
				continue;
			}

			if (start >= 0)
			{
				ranges.Add((ushort)start);
				ranges.Add((ushort)end);
			}

			start = end = c;
		}

		if (start >= 0)
		{
			ranges.Add((ushort)start);
			ranges.Add((ushort)end);
		}

		ranges.Add(0);
		return [.. ranges];
	}

	private static void AttachExtraGlyphs(IFontAtlasBuildToolkitPreBuild tk, ImFontPtr font, float px)
	{
		foreach (var (fontNo, ranges) in _extraGlyphs)
		{
			// porting-note(api13): Dalamud 13 ships one Noto Sans file per script instead of the CJK collection, and none for Traditional Chinese.
			var config = new SafeFontConfig
			{
				SizePx = px,
				GlyphRanges = ranges,
				MergeFont = font,
			};
			if (fontNo == FontNumber(M3Script.ChineseTraditional))
			{
				tk.AttachWindowsDefaultFont(System.Globalization.CultureInfo.GetCultureInfo("zh-TW"), config);
				continue;
			}

			_ = tk.AddDalamudAssetFont(
				fontNo == FontNumber(M3Script.Korean) ? Dalamud.DalamudAsset.NotoSansKrRegular
				: fontNo == FontNumber(M3Script.ChineseSimplified) ? Dalamud.DalamudAsset.NotoSansScMedium
				: Dalamud.DalamudAsset.NotoSansJpMedium, config);
		}
	}

	public static ImFontPtr GetMonoFont(float scale)
	{
		if (!M3.IsInitialized || MathF.Abs(scale - 1f) < 0.005f)
		{
			return UiBuilder.MonoFont;
		}

		var key = FontKey(M3.PluginInterface.UiBuilder.FontDefaultSizePx * scale);

		return Resolve(_monoHandles, MonoFontCapacity, key, static px => new CachedFont(M3.PluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(
			e => e.OnPreBuild(tk =>
			{
				var cfg = new SafeFontConfig { SizePx = px };
				tk.AddDalamudAssetFont(Dalamud.DalamudAsset.InconsolataRegular, cfg);
			}))));
	}

	private static ImFontPtr Resolve(Dictionary<int, CachedFont> cache, int capacity, int key, Func<int, CachedFont> create)
	{
		var frame = ImGui.GetFrameCount();
		if (!cache.TryGetValue(key, out var cached))
		{
			Evict(cache, capacity - 1, frame);
			cached = create(key);
			cache[key] = cached;
		}

		cached.LastUsedFrame = frame;
		if (cached.ResolvedFrame == frame)
		{
			return cached.Resolved;
		}

		var font = Loaded(cached.Handle) ?? Nearest(cache, key, frame);
		if (font is not { } found)
		{
			return ImGui.GetFont();
		}

		cached.Resolved = found;
		cached.ResolvedFrame = frame;
		return found;
	}

	private static ImFontPtr? Nearest(Dictionary<int, CachedFont> cache, int key, int frame)
	{
		CachedFont? nearest = null;
		var nearestKey = -1;
		ImFontPtr? fallback = null;
		foreach (var (other, candidate) in cache)
		{
			if (other == key || (fallback != null && Math.Abs(other - key) >= Math.Abs(nearestKey - key)))
			{
				continue;
			}

			if (Loaded(candidate.Handle) is { } ready)
			{
				nearest = candidate;
				nearestKey = other;
				fallback = ready;
			}
		}

		nearest?.LastUsedFrame = frame;

		return fallback;
	}

	private static ImFontPtr? Loaded(IFontHandle handle)
	{
		if (!handle.Available)
		{
			return null;
		}

		try
		{
			using var pushed = handle.Push();
			var font = ImGui.GetFont();
			return font.IsLoaded() ? font : default;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static void Evict(Dictionary<int, CachedFont> cache, int keep, int frame)
	{
		while (cache.Count > keep)
		{
			var oldestKey = -1;
			var oldestFrame = frame;
			foreach (var (key, cached) in cache)
			{
				if (cached.LastUsedFrame < oldestFrame)
				{
					oldestKey = key;
					oldestFrame = cached.LastUsedFrame;
				}
			}

			if (oldestKey < 0)
			{
				return;
			}

			cache[oldestKey].Dispose();
			_ = cache.Remove(oldestKey);
		}
	}

	internal static void InvalidateDefaultFonts()
	{
		foreach (var cached in _defaultHandles.Values)
		{
			cached.Dispose();
		}

		_defaultHandles.Clear();

		foreach (var cached in _monoHandles.Values)
		{
			cached.Dispose();
		}

		_monoHandles.Clear();
	}

	internal static void ResetExtraGlyphs()
	{
		_extraGlyphs = [];
		_extraGlyphsKey = string.Empty;
	}

	public static void DisposeAll()
	{
		foreach (var cached in _handles.Values)
		{
			cached.Dispose();
		}

		_handles.Clear();

		InvalidateDefaultFonts();
	}
}
