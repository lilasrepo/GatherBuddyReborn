namespace RebornMaterial;

public sealed class M3SettingsEntry(string search, Action draw, Func<bool>? visible = null)
{
	private readonly Func<bool>? _visible = visible;
	private readonly Func<string>? _search;

	public M3SettingsEntry(Func<string> search, Action draw, Func<bool>? visible = null)
		: this(string.Empty, draw, visible)
	{
		_search = search;
	}

	public string Search => _search?.Invoke() ?? search;

	public Action Draw { get; } = draw;

	public bool IsVisible => _visible?.Invoke() ?? true;

	public bool Matches(string text)
	{
		return Search.Contains(text, StringComparison.OrdinalIgnoreCase);
	}
}

public sealed class M3SettingsGroup(string id, string title, FontAwesomeIcon icon, string? subtitle, params M3SettingsEntry[] entries)
{
	public string Id { get; } = id;

	public string Title => M3Localization.T(title);

	public FontAwesomeIcon Icon { get; } = icon;

	public string? Subtitle => M3Localization.TOrNull(subtitle);

	public M3SettingsEntry[] Entries { get; } = entries;
}

public sealed class M3SettingsPage(string id, string label, FontAwesomeIcon icon, string description, params M3SettingsGroup[] groups)
{
	private readonly string[] _cardIds = CreateCardIds(id, groups);

	private static string[] CreateCardIds(string pageId, M3SettingsGroup[] groups)
	{
		var ids = new string[groups.Length];
		for (var i = 0; i < groups.Length; i++)
		{
			ids[i] = $"settings_{pageId}_{groups[i].Id}";
		}

		return ids;
	}

	public string Id { get; } = id;

	public string Label => M3Localization.T(label);

	public FontAwesomeIcon Icon { get; } = icon;

	public string Description => M3Localization.T(description);

	public M3SettingsGroup[] Groups { get; } = groups;

	public void Draw()
	{
		var accent = 0;
		for (var i = 0; i < Groups.Length; i++)
		{
			var group = Groups[i];
			var anyVisible = false;
			foreach (var entry in group.Entries)
			{
				if (entry.IsVisible)
				{
					anyVisible = true;
					break;
				}
			}

			if (!anyVisible)
			{
				continue;
			}

			using var card = M3Card.Begin(_cardIds[i], group.Title, group.Icon, M3.AccentFor(accent++), M3CardStyle.Filled, group.Subtitle);
			foreach (var entry in group.Entries)
			{
				if (entry.IsVisible)
				{
					entry.Draw();
				}
			}
		}
	}
}

public sealed class M3SettingsSearchResult(M3SettingsPage page, M3SettingsGroup group, bool wholeGroup)
{
	private string? _cardId;
	private string? _cardTitle;
	private string? _openId;
	private string? _openLabel;

	public M3SettingsPage Page { get; } = page;

	public M3SettingsGroup Group { get; } = group;

	public bool WholeGroup { get; } = wholeGroup;

	public List<M3SettingsEntry> Entries { get; } = [];

	internal string CardId => _cardId ??= $"search_{Page.Id}_{Group.Id}";

	internal string CardTitle => Localized(ref _cardTitle) ?? (_cardTitle = $"{Page.Label} › {Group.Title}");

	internal string OpenId => _openId ??= $"##search_open_{Page.Id}_{Group.Id}";

	internal string OpenLabel => Localized(ref _openLabel) ?? (_openLabel = string.Format(M3Localization.T("Open {0}"), Page.Label));

	private int _localizationVersion = M3Localization.Version;

	private string? Localized(ref string? cache)
	{
		if (_localizationVersion != M3Localization.Version)
		{
			_localizationVersion = M3Localization.Version;
			_cardTitle = null;
			_openLabel = null;
		}

		return cache;
	}
}

public static class M3SettingsSearch
{
	private const int MaxResults = 40;
	private static string? _lastEmptyQuery;
	private static string _lastEmptyMessage = string.Empty;
	private static int _lastOverflowCount = -1;
	private static string _lastOverflowMessage = string.Empty;

	public static void Find(IEnumerable<M3SettingsPage> pages, string text, List<M3SettingsSearchResult> results)
	{
		results.Clear();
		text = text.Trim();
		if (text.Length == 0)
		{
			return;
		}

		foreach (var page in pages)
		{
			var pageMatches = page.Label.Contains(text, StringComparison.OrdinalIgnoreCase);
			foreach (var group in page.Groups)
			{
				var whole = pageMatches || group.Title.Contains(text, StringComparison.OrdinalIgnoreCase);
				M3SettingsSearchResult? result = null;
				foreach (var entry in group.Entries)
				{
					if (!entry.IsVisible)
					{
						continue;
					}

					if (whole || entry.Matches(text))
					{
						result ??= new M3SettingsSearchResult(page, group, whole);
						result.Entries.Add(entry);
					}
				}

				if (result != null)
				{
					results.Add(result);
				}
			}
		}
	}

	public static M3SettingsPage? Draw(IReadOnlyList<M3SettingsSearchResult> results, string text)
	{
		if (results.Count == 0)
		{
			if (_lastEmptyQuery != text)
			{
				_lastEmptyQuery = text;
				_lastEmptyMessage = string.Format(M3Localization.T("Nothing matches \"{0}\". Try a shorter or different word."), text.Trim());
			}

			M3Widgets.EmptyState("##m3_settings_search_empty", M3Localization.T("No settings found"), _lastEmptyMessage,
				FontAwesomeIcon.Search);
			return null;
		}

		M3SettingsPage? open = null;
		for (var i = 0; i < results.Count; i++)
		{
			if (i >= MaxResults)
			{
				if (_lastOverflowCount != results.Count)
				{
					_lastOverflowCount = results.Count;
					_lastOverflowMessage = string.Format(M3Localization.T("Showing the first {0} of {1} groups. Refine the search to see the rest."), MaxResults, results.Count);
				}

				M3Text.Draw(_lastOverflowMessage, M3TextStyle.Muted, true);
				break;
			}

			var result = results[i];
			using var card = M3Card.Begin(result.CardId, result.CardTitle, result.Group.Icon, M3.AccentFor(i), M3CardStyle.Outlined);
			foreach (var entry in result.Entries)
			{
				if (entry.IsVisible)
				{
					entry.Draw();
				}
			}

			if (M3SettingRow.NavigationRow(result.OpenId, result.OpenLabel, null,
				FontAwesomeIcon.ExternalLinkAlt, FontAwesomeIcon.ChevronRight, M3.Scheme.Tertiary))
			{
				open = result.Page;
			}
		}

		return open;
	}
}
