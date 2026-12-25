using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace RebornMaterial;

public enum M3Language : byte
{
	Auto,
	English,
	ChineseSimplified,
	ChineseTraditional,
	Japanese,
	Korean,
	French,
	German,
}

public static class M3Localization
{
	public static readonly M3Language[] Languages =
	[
		M3Language.Auto,
		M3Language.English,
		M3Language.ChineseSimplified,
		M3Language.ChineseTraditional,
		M3Language.Japanese,
		M3Language.Korean,
		M3Language.French,
		M3Language.German,
	];

	private static readonly Dictionary<string[], string[]> _arrays = [];
	private static readonly Dictionary<M3Segment[], M3Segment[]> _segments = [];
	private static Dictionary<string, string>? _table;
	private static Func<string, string>? _translator;
	private static Assembly? _assembly;
	private static string? _resourcePrefix;
	private static M3Language? _setting;
	private static string? _dalamudLanguage;
	private static string[]? _languageLabels;
	private static int _languageLabelsVersion = -1;

	public static M3Language Current { get; private set; } = M3Language.English;

	public static int Version { get; private set; }

	public static string[] LanguageLabels
	{
		get
		{
			if (_languageLabels != null && _languageLabelsVersion == Version)
			{
				return _languageLabels;
			}

			var labels = new string[Languages.Length];
			labels[0] = T("Same as Dalamud");
			for (var i = 1; i < Languages.Length; i++)
			{
				labels[i] = NativeName(Languages[i]);
			}

			_languageLabelsVersion = Version;
			return _languageLabels = labels;
		}
	}

	public static bool Load(Assembly assembly, string resourcePrefix, M3Language setting, string? dalamudLanguage)
	{
		if (ReferenceEquals(assembly, _assembly) && resourcePrefix == _resourcePrefix && setting == _setting && dalamudLanguage == _dalamudLanguage)
		{
			return false;
		}

		_assembly = assembly;
		_resourcePrefix = resourcePrefix;
		_setting = setting;
		_dalamudLanguage = dalamudLanguage;
		Current = setting == M3Language.Auto ? FromDalamud(dalamudLanguage) : setting;
		_table = LoadTable(assembly, resourcePrefix, Code(Current));
		Changed();
		ApplyFonts();
		return true;
	}

	public static void SetTranslator(Func<string, string>? translator)
	{
		_translator = translator;
		Changed();
	}

	public static void Refresh()
	{
		Changed();
	}

	public static void Reset()
	{
		_table = null;
		_translator = null;
		_assembly = null;
		_resourcePrefix = null;
		_setting = null;
		_dalamudLanguage = null;
		Current = M3Language.English;
		Changed();
		M3Fonts.SetExtraGlyphs([]);
	}

	public static string T(string text)
	{
		if (text.Length == 0)
		{
			return text;
		}

		if (_table is { } table && table.TryGetValue(text, out var translated))
		{
			return translated;
		}

		return _translator is { } translator ? translator(text) : text;
	}

	public static string? TOrNull(string? text)
	{
		return text == null ? null : T(text);
	}

	public static string F(string format, params object?[] args)
	{
		var translated = T(format);
		if (!ReferenceEquals(translated, format))
		{
			try
			{
				return string.Format(CultureInfo.CurrentCulture, translated, args);
			}
			catch (FormatException)
			{
			}
		}

		return string.Format(CultureInfo.CurrentCulture, format, args);
	}

	public static string[] T(string[] texts)
	{
		if (_table == null && _translator == null)
		{
			return texts;
		}

		if (!_arrays.TryGetValue(texts, out var translated))
		{
			_arrays[texts] = translated = Array.ConvertAll(texts, static text => T(text));
		}

		return translated;
	}

	public static M3Segment[] T(M3Segment[] segments)
	{
		if (_table == null && _translator == null)
		{
			return segments;
		}

		if (!_segments.TryGetValue(segments, out var translated))
		{
			_segments[segments] = translated = Array.ConvertAll(segments,
				static segment => segment with { Label = T(segment.Label), Tooltip = TOrNull(segment.Tooltip) });
		}

		return translated;
	}

	public static string NativeName(M3Language language)
	{
		return language switch
		{
			M3Language.English => "English",
			M3Language.ChineseSimplified => "简体中文",
			M3Language.ChineseTraditional => "繁體中文",
			M3Language.Japanese => "日本語",
			M3Language.Korean => "한국어",
			M3Language.French => "Français",
			M3Language.German => "Deutsch",
			_ => T("Same as Dalamud"),
		};
	}

	public static string Code(M3Language language)
	{
		return language switch
		{
			M3Language.ChineseSimplified => "zh-Hans",
			M3Language.ChineseTraditional => "zh-Hant",
			M3Language.Japanese => "ja",
			M3Language.Korean => "ko",
			M3Language.French => "fr",
			M3Language.German => "de",
			_ => string.Empty,
		};
	}

	public static M3Language FromDalamud(string? code)
	{
		return code?.ToLowerInvariant() switch
		{
			"zh" or "zh-cn" or "zh-hans" => M3Language.ChineseSimplified,
			"tw" or "zh-tw" or "zh-hant" => M3Language.ChineseTraditional,
			"ja" => M3Language.Japanese,
			"ko" => M3Language.Korean,
			"fr" => M3Language.French,
			"de" => M3Language.German,
			_ => M3Language.English,
		};
	}

	public static M3Script? Script(M3Language language)
	{
		return language switch
		{
			M3Language.ChineseSimplified => M3Script.ChineseSimplified,
			M3Language.ChineseTraditional => M3Script.ChineseTraditional,
			M3Language.Japanese => M3Script.Japanese,
			M3Language.Korean => M3Script.Korean,
			_ => null,
		};
	}

	private static void Changed()
	{
		_arrays.Clear();
		_segments.Clear();
		Version++;
	}

	private static Dictionary<string, string>? LoadTable(Assembly assembly, string resourcePrefix, string code)
	{
		if (code.Length == 0)
		{
			return null;
		}

		try
		{
			using var stream = assembly.GetManifestResourceStream($"{resourcePrefix}{code}.json");
			if (stream == null)
			{
				return null;
			}

			var entries = JsonSerializer.Deserialize<Dictionary<string, string?>>(stream) ?? [];
			var result = new Dictionary<string, string>(entries.Count, StringComparer.Ordinal);
			foreach (var (key, value) in entries)
			{
				if (!string.IsNullOrEmpty(value) && value != key)
				{
					result[key] = value;
				}
			}

			return result.Count > 0 ? result : null;
		}
		catch (Exception ex)
		{
			M3Services.Log?.Error(ex, $"[RebornMaterial] Failed to load the {code} translation");
			return null;
		}
	}

	private static void ApplyFonts()
	{
		var sets = new List<M3ExtraGlyphs>();
		foreach (var language in Languages)
		{
			if (Script(language) is { } nameScript)
			{
				sets.Add(new M3ExtraGlyphs(nameScript, NativeName(language)));
			}
		}

		if (Script(Current) is { } script && _table != null)
		{
			sets.Add(new M3ExtraGlyphs(script, string.Concat(_table.Values)));
		}

		M3Fonts.SetExtraGlyphs(sets);
	}
}
