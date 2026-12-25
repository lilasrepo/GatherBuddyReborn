using System.Runtime.CompilerServices;
using Dalamud.Interface.Textures.TextureWraps;

namespace RebornMaterial;

public static partial class M3Widgets
{
	public static M3Menu.Scope BeginCombo(string id, string preview, float width, bool enabled = true, string? tooltip = null, bool placeholder = false, IDalamudTextureWrap? icon = null, float? popupWidth = null)
	{
		var scale = M3.Scale;
		var key = ImGui.GetID(id);
		if (!_comboPopupIds.TryGet(key, out var entry) || entry.Id != id)
		{
			entry = (id, $"{id}##m3_combo_menu");
			_comboPopupIds.Set(key, entry);
		}

		var popupId = entry.Popup;
		var open = ImGui.IsPopupOpen(popupId);
		var opening = DrawDropdownField(id, preview, width, open, placeholder, icon, enabled, tooltip);
		if (opening)
		{
			ImGui.OpenPopup(popupId);
		}

		if (open || opening)
		{
			var menuWidth = Math.Clamp(popupWidth ?? width, 160f * scale, 560f * scale);
			ImGui.SetNextWindowSizeConstraints(new Vector2(menuWidth, 0f), new Vector2(menuWidth, 460f * scale));
		}

		return M3Menu.Begin(popupId);
	}

	public static bool ComboItem(string id, string label, bool selected, bool closeOnPress = true, FontAwesomeIcon icon = FontAwesomeIcon.None, bool enabled = true, string? tooltip = null, IDalamudTextureWrap? texture = null)
	{
		var pressed = MenuItemCore(id, label, selected, icon, enabled, null, tooltip, texture, true);
		if (pressed && closeOnPress)
		{
			ImGui.CloseCurrentPopup();
		}

		return pressed;
	}

	public static bool MultiCombo(string id, IReadOnlyList<string> items, ISet<int> selected, float width, string emptyText = "None", bool enabled = true, string? tooltip = null)
	{
		var names = PreviewFor(id);
		for (var i = 0; i < items.Count; i++)
		{
			if (selected.Contains(i))
			{
				names.Add(items[i]);
			}
		}

		using var menu = BeginCombo(id, names.Display(emptyText, width), width, enabled, tooltip, names.Count == 0);
		if (!menu.IsOpen)
		{
			return false;
		}

		var changed = false;
		for (var i = 0; i < items.Count; i++)
		{
			var on = selected.Contains(i);
			ImGui.PushID(i);
			if (ComboItem("##item", items[i], on, false))
			{
				if (on)
				{
					selected.Remove(i);
				}
				else
				{
					selected.Add(i);
				}

				changed = true;
			}

			ImGui.PopID();
		}

		return changed;
	}

	public static bool ComboFlags<T>(string id, ref T value, float width, Func<T, string>? itemLabel = null, string emptyText = "None", bool enabled = true, string? tooltip = null)
		where T : struct, Enum
	{
		var values = EnumValues<T>.All;
		var bits = FlagBits(value);
		var names = PreviewFor(id);
		for (var i = 0; i < values.Length; i++)
		{
			var flag = FlagBits(values[i]);
			if (IsSingleFlag(flag) && (bits & flag) == flag)
			{
				names.Add(itemLabel?.Invoke(values[i]) ?? EnumValues<T>.Labels[i]);
			}
		}

		var preview = names.Display(emptyText, width);
		using var menu = BeginCombo(id, preview, width, enabled, tooltip, names.Count == 0);
		if (!menu.IsOpen)
		{
			return false;
		}

		var changed = false;
		for (var i = 0; i < values.Length; i++)
		{
			var flag = FlagBits(values[i]);
			if (!IsSingleFlag(flag))
			{
				continue;
			}

			var on = (bits & flag) == flag;
			ImGui.PushID(i);
			if (ComboItem("##flag", itemLabel?.Invoke(values[i]) ?? EnumValues<T>.Labels[i], on, false))
			{
				bits = on ? bits & ~flag : bits | flag;
				changed = true;
			}

			ImGui.PopID();
		}

		if (changed)
		{
			value = FromFlagBits<T>(bits);
		}

		return changed;
	}

	private static bool IsSingleFlag(ulong flag)
	{
		return flag != 0 && (flag & (flag - 1)) == 0;
	}

	private static ulong FlagBits<T>(T value) where T : struct, Enum
	{
		return Unsafe.SizeOf<T>() switch
		{
			1 => Unsafe.BitCast<T, byte>(value),
			2 => Unsafe.BitCast<T, ushort>(value),
			4 => Unsafe.BitCast<T, uint>(value),
			8 => Unsafe.BitCast<T, ulong>(value),
			_ => throw new NotSupportedException(),
		};
	}

	private static T FromFlagBits<T>(ulong bits) where T : struct, Enum
	{
		return Unsafe.SizeOf<T>() switch
		{
			1 => Unsafe.BitCast<byte, T>((byte)bits),
			2 => Unsafe.BitCast<ushort, T>((ushort)bits),
			4 => Unsafe.BitCast<uint, T>((uint)bits),
			8 => Unsafe.BitCast<ulong, T>(bits),
			_ => throw new NotSupportedException(),
		};
	}

	private static readonly M3FrameCache<(string Id, string Popup)> _comboPopupIds = new(128);
	private static readonly M3FrameCache<ComboPreview> _comboPreviews = new(128);

	private static ComboPreview PreviewFor(string id)
	{
		var key = ImGui.GetID(id);
		if (!_comboPreviews.TryGet(key, out var preview))
		{
			preview = new ComboPreview();
			_comboPreviews.Set(key, preview);
		}

		preview.Count = 0;
		return preview;
	}

	private sealed class ComboPreview
	{
		private readonly List<string> _names = [];
		private string? _joined;
		private string? _summary;
		public int Count;

		public void Add(string name)
		{
			if (Count == _names.Count)
			{
				_names.Add(name);
				_joined = _summary = null;
			}
			else if (_names[Count] != name)
			{
				_names[Count] = name;
				_joined = null;
			}

			Count++;
		}

		public string Display(string emptyText, float width)
		{
			if (Count < _names.Count)
			{
				_names.RemoveRange(Count, _names.Count - Count);
				_joined = _summary = null;
			}

			if (Count == 0)
			{
				return emptyText;
			}

			_joined ??= string.Join(", ", _names);
			var room = width - (ComboTextInset * 2f) - ComboChevronWidth;
			return Count > 1 && ImGui.CalcTextSize(_joined).X > room ? (_summary ??= $"{Count} selected") : _joined;
		}
	}
}
