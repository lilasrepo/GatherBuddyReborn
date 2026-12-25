using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public static class M3Menu
{
	private const int StyleVars = 3;
	private const int MaxTrackedSubs = 64;

	private static readonly M3FrameCache<Vector2> _subSizes = new(MaxTrackedSubs);
	private static uint _keyboardSub;
	private static int _depth;
	private static bool _closeAll;

	public static void Open(string id)
	{
		ImGui.OpenPopup(id);
	}

	public static Scope Begin(string id)
	{
		PushStyle();
		return Finish(ImGui.BeginPopup(id));
	}

	internal static Scope Begin(ImU8String id)
	{
		PushStyle();
		return Finish(ImGui.BeginPopup(id));
	}

	public static Scope BeginContext(string id)
	{
		if (M3Gamepad.ContextMenuRequested())
		{
			ImGui.OpenPopup(id);
		}

		PushStyle();
		return Finish(ImGui.BeginPopupContextItem(id));
	}

	public static Scope BeginSub(string id, string label, FontAwesomeIcon icon = FontAwesomeIcon.None, bool enabled = true, IDalamudTextureWrap? texture = null)
	{
		var scale = M3.Scale;
		var parentMin = ImGui.GetWindowPos();
		var parentMax = parentMin + ImGui.GetWindowSize();

		ImGui.PushID(id);
		var key = ImGui.GetID("##sub");
		var open = ImGui.IsPopupOpen("##sub");

		bool pressed;
		bool rowHovered;
		Vector2 rowMin;
		Vector2 rowMax;
		try
		{
			pressed = M3Widgets.MenuItemCore("##item", label, false, icon, enabled, null, null, texture, false, true, open);
			rowHovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
			rowMin = ImGui.GetItemRectMin();
			rowMax = ImGui.GetItemRectMax();
		}
		catch
		{
			ImGui.PopID();
			throw;
		}

		if (enabled && !open && (pressed || rowHovered))
		{
			ImGui.OpenPopup("##sub");
			if (pressed && !rowHovered)
			{
				_keyboardSub = key;
			}
			else if (_keyboardSub == key)
			{
				_keyboardSub = 0;
			}
		}

		var size = _subSizes.TryGet(key, out var known) ? known : new Vector2(200f * scale, 0f);
		var viewport = ImGui.GetWindowViewport();
		var viewMin = viewport.WorkPos;
		var viewMax = viewMin + viewport.WorkSize;
		var x = parentMax.X + (2f * scale);
		if (x + size.X > viewMax.X)
		{
			x = MathF.Max(viewMin.X, parentMin.X - size.X - (2f * scale));
		}

		var y = Math.Clamp(rowMin.Y - (6f * scale), viewMin.Y, MathF.Max(viewMin.Y, viewMax.Y - size.Y));

		ImGui.SetNextWindowPos(new Vector2(x, y));
		PushStyle();
		var scope = Finish(ImGui.BeginPopup("##sub"), popId: true);
		if (!scope.IsOpen)
		{
			ImGui.PopID();
			if (_keyboardSub == key)
			{
				_keyboardSub = 0;
			}

			return scope;
		}

		if (!ImGui.IsWindowAppearing())
		{
			_subSizes.Set(key, ImGui.GetWindowSize());
		}

		if (_keyboardSub == key && ImGui.GetIO().MouseDelta.LengthSquared() > 0f)
		{
			_keyboardSub = 0;
		}

		if (_keyboardSub != key)
		{
			var mouse = ImGui.GetMousePos();
			var overParent = mouse.X >= parentMin.X && mouse.X <= parentMax.X && mouse.Y >= parentMin.Y && mouse.Y <= parentMax.Y;
			var overRow = mouse.Y >= rowMin.Y && mouse.Y <= rowMax.Y;
			if (overParent && !overRow && !ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows))
			{
				ImGui.CloseCurrentPopup();
			}
		}

		return scope;
	}

	public static bool Item(string id, string label, FontAwesomeIcon icon = FontAwesomeIcon.None, bool enabled = true, bool selected = false, string? shortcut = null, string? tooltip = null, IDalamudTextureWrap? texture = null)
	{
		if (!M3Widgets.MenuItem(id, label, selected, icon, enabled, shortcut, tooltip, texture))
		{
			return false;
		}

		Close();
		return true;
	}

	public static void Close()
	{
		if (_depth > 0)
		{
			_closeAll = true;
		}

		ImGui.CloseCurrentPopup();
	}

	public static void Heading(string text)
	{
		var scale = M3.Scale;
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + (12f * scale));
		M3Text.Draw(text, M3TextStyle.Label);
	}

	public static void Divider()
	{
		M3Widgets.Divider(4f);
	}

	private static void PushStyle()
	{
		var scale = M3.Scale;
		ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(4f, 6f) * scale);
		ImGui.PushStyleVar(ImGuiStyleVar.PopupRounding, M3.ShapeSmall);
		ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, ImGui.GetStyle().ItemSpacing with { Y = 0f });
		ImGui.PushStyleColor(ImGuiCol.PopupBg, M3.Scheme.SurfaceContainer);
	}

	private static void PopStyle()
	{
		ImGui.PopStyleColor();
		ImGui.PopStyleVar(StyleVars);
	}

	private static Scope Finish(bool open, bool popId = false)
	{
		if (!open)
		{
			PopStyle();
			return default;
		}

		M3.CaptureEscape();
		_depth++;
		return new Scope(true, popId);
	}

	internal static void Reset()
	{
		_subSizes.Clear();
		_keyboardSub = 0;
		_depth = 0;
		_closeAll = false;
	}

	public struct Scope(bool open, bool popId = false) : IDisposable
	{
		private bool _disposed;

		public readonly bool IsOpen => open;

		public void Dispose()
		{
			if (_disposed || !open)
			{
				return;
			}

			_disposed = true;
			if (_closeAll)
			{
				ImGui.CloseCurrentPopup();
			}

			ImGui.EndPopup();
			PopStyle();
			if (popId)
			{
				ImGui.PopID();
			}

			_depth--;
			if (_depth <= 0)
			{
				_depth = 0;
				_closeAll = false;
			}
		}
	}
}
