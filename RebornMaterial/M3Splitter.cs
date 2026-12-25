using System.Runtime.InteropServices;
using Dalamud.Interface.Utility.Raii;

namespace RebornMaterial;

public enum M3SplitLayout
{
	Columns,
	Rows,
}

public static class M3Splitter
{
	private static readonly List<Frame> _stack = [];
	private static readonly M3FrameCache<float> _grab = new(32);

	public static float HandleThickness => 8f * M3.Scale;

	public static Scope Begin(string id, ref float ratio, M3SplitLayout layout = M3SplitLayout.Columns, float minFirst = 0f, float minSecond = 0f,
		Vector2 size = default, bool framed = false, float resetRatio = float.NaN, bool scrollFirst = true, bool scrollSecond = true)
	{
		var columns = layout == M3SplitLayout.Columns;
		var available = ImGui.GetContentRegionAvail();
		var total = new Vector2(Extent(size.X, available.X), Extent(size.Y, available.Y));
		var thickness = HandleThickness;
		var length = MathF.Max(0f, (columns ? total.X : total.Y) - thickness);
		var origin = ImGui.GetCursorScreenPos();

		ImGui.PushID(id);

		var current = float.IsFinite(ratio) ? Math.Clamp(ratio, 0f, 1f) : 0.5f;
		var first = ClampFirst(length * current, length, minFirst, minSecond);

		var handleMin = columns ? new Vector2(origin.X + first, origin.Y) : new Vector2(origin.X, origin.Y + first);
		var handleSize = columns ? new Vector2(thickness, total.Y) : new Vector2(total.X, thickness);
		ImGui.SetCursorScreenPos(handleMin);
		_ = ImGui.InvisibleButton("##handle", Vector2.Max(handleSize, Vector2.One));
		var key = ImGuiP.GetItemID();
		var hovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem);
		var active = ImGui.IsItemActive();
		var mouse = ImGui.GetIO().MousePos;
		var mouseAxis = columns ? mouse.X : mouse.Y;
		var originAxis = columns ? origin.X : origin.Y;

		if (ImGui.IsItemActivated())
		{
			_grab.Set(key, mouseAxis - (originAxis + first));
		}

		var target = first;
		if (hovered && float.IsFinite(resetRatio) && ImGui.IsMouseDoubleClicked(ImGuiMouseButton.Left))
		{
			target = ClampFirst(length * Math.Clamp(resetRatio, 0f, 1f), length, minFirst, minSecond);
			_grab.Set(key, float.NaN);
		}
		else if (active)
		{
			var hasGrab = _grab.TryGet(key, out var stored);
			if (!hasGrab || float.IsFinite(stored))
			{
				var grab = hasGrab ? stored : thickness * 0.5f;
				target = ClampFirst(mouseAxis - originAxis - grab, length, minFirst, minSecond);
			}
		}

		var changed = false;
		if (target != first && length > 0f)
		{
			first = target;
			ratio = first / length;
			changed = true;
			handleMin = columns ? new Vector2(origin.X + first, origin.Y) : new Vector2(origin.X, origin.Y + first);
		}

		DrawHandle(key, handleMin, handleSize, columns, framed, hovered, active);

		var firstSize = columns ? new Vector2(first, total.Y) : new Vector2(total.X, first);
		var secondSize = columns ? new Vector2(length - first, total.Y) : new Vector2(total.X, length - first);
		var secondOrigin = columns ? new Vector2(origin.X + first + thickness, origin.Y) : new Vector2(origin.X, origin.Y + first + thickness);

		ImGui.SetCursorScreenPos(origin);
		var visible = BeginPane("##first", firstSize, framed, scrollFirst);
		_stack.Add(new Frame(origin, total, secondOrigin, secondSize, framed, scrollSecond, false));
		return new Scope(true, visible, changed, active);
	}

	public static bool Next()
	{
		var index = _stack.Count - 1;
		if (index < 0)
		{
			throw new InvalidOperationException("M3Splitter.Next called outside M3Splitter.Begin.");
		}

		ref var frame = ref CollectionsMarshal.AsSpan(_stack)[index];
		if (frame.Second)
		{
			throw new InvalidOperationException("M3Splitter.Next called twice for one splitter.");
		}

		ImGui.EndChild();
		if (frame.Framed)
		{
			ImGui.PopStyleColor();
		}

		frame.Second = true;
		ImGui.SetCursorScreenPos(frame.SecondOrigin);
		return BeginPane("##second", frame.SecondSize, frame.Framed, frame.ScrollSecond);
	}

	internal static void Reset()
	{
		_stack.Clear();
		_grab.Clear();
	}

	private static void End()
	{
		var index = _stack.Count - 1;
		if (index < 0)
		{
			return;
		}

		var frame = _stack[index];
		_stack.RemoveAt(index);
		ImGui.EndChild();
		if (frame.Framed)
		{
			ImGui.PopStyleColor();
		}

		ImGui.SetCursorScreenPos(frame.Origin);
		ImGui.Dummy(frame.Total);
		ImGui.PopID();
	}

	private static float Extent(float requested, float available)
	{
		var value = requested > 0f ? requested : requested < 0f ? available + requested : available;
		return MathF.Max(1f, value);
	}

	private static float ClampFirst(float value, float length, float minFirst, float minSecond)
	{
		if (length <= 0f)
		{
			return 0f;
		}

		minFirst = MathF.Max(0f, minFirst);
		minSecond = MathF.Max(0f, minSecond);
		if (minFirst + minSecond > length)
		{
			return MathF.Round(length * minFirst / (minFirst + minSecond));
		}

		return MathF.Round(Math.Clamp(value, minFirst, length - minSecond));
	}

	private static bool BeginPane(string id, Vector2 size, bool framed, bool scroll)
	{
		var flags = scroll ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
		var paneSize = Vector2.Max(size, Vector2.One);
		if (!framed)
		{
			return ImGui.BeginChild(id, paneSize, false, flags);
		}

		var s = M3.Scheme;
		ImGui.PushStyleColor(ImGuiCol.Border, M3.Alpha(s.OutlineVariant, 0.6f));
		try
		{
			using (ImRaii.PushColor(ImGuiCol.ChildBg, M3.Alpha(s.SurfaceContainerLow, 0.88f)))
			using (ImRaii.PushStyle(ImGuiStyleVar.ChildBorderSize, 1f * M3.Scale).Push(ImGuiStyleVar.ChildRounding, M3.ShapeMedium))
			{
				return ImGui.BeginChild(id, paneSize, true, flags);
			}
		}
		catch
		{
			ImGui.PopStyleColor();
			throw;
		}
	}

	private static void DrawHandle(uint key, Vector2 min, Vector2 size, bool columns, bool framed, bool hovered, bool active)
	{
		var s = M3.Scheme;
		var scale = M3.Scale;
		var max = min + size;
		var center = min + (size * 0.5f);
		var drawList = ImGui.GetWindowDrawList();
		var emphasis = M3Motion.Approach(key, hovered || active ? 1f : 0f, M3Motion.FastDuration);

		if (!framed)
		{
			var line = 1f * scale;
			if (columns)
			{
				drawList.AddRectFilled(new Vector2(center.X - (line * 0.5f), min.Y), new Vector2(center.X + (line * 0.5f), max.Y), M3.U32(s.OutlineVariant, 0.6f));
			}
			else
			{
				drawList.AddRectFilled(new Vector2(min.X, center.Y - (line * 0.5f)), new Vector2(max.X, center.Y + (line * 0.5f)), M3.U32(s.OutlineVariant, 0.6f));
			}
		}

		if (emphasis > 0f)
		{
			drawList.AddRectFilled(min, max, M3.U32(s.OnSurface, (active ? M3.StatePressed : M3.StateHover) * emphasis), M3.ShapeExtraSmall);
		}

		var gripLength = 32f * scale;
		var gripWidth = 4f * scale;
		if ((columns ? size.Y : size.X) >= gripLength + (16f * scale))
		{
			var half = columns ? new Vector2(gripWidth, gripLength) * 0.5f : new Vector2(gripLength, gripWidth) * 0.5f;
			var color = active ? s.Primary : M3.Alpha(s.OnSurfaceVariant, float.Lerp(0.45f, 1f, emphasis));
			drawList.AddRectFilled(center - half, center + half, M3.U32(color), gripWidth * 0.5f);
		}

		if (hovered || active)
		{
			ImGui.SetMouseCursor(columns ? ImGuiMouseCursor.ResizeEw : ImGuiMouseCursor.ResizeNs);
		}

		M3Draw.FocusRing(min, max, M3.ShapeExtraSmall);
	}

	private struct Frame(Vector2 origin, Vector2 total, Vector2 secondOrigin, Vector2 secondSize, bool framed, bool scrollSecond, bool second)
	{
		public readonly Vector2 Origin = origin;
		public readonly Vector2 Total = total;
		public readonly Vector2 SecondOrigin = secondOrigin;
		public readonly Vector2 SecondSize = secondSize;
		public readonly bool Framed = framed;
		public readonly bool ScrollSecond = scrollSecond;
		public bool Second = second;
	}

	public struct Scope(bool active, bool visible, bool changed, bool dragging) : IDisposable
	{
		private bool _disposed;

		public readonly bool Visible => visible;

		public readonly bool Changed => changed;

		public readonly bool Dragging => dragging;

		public static implicit operator bool(Scope scope)
		{
			return scope.Visible;
		}

		public void Dispose()
		{
			if (_disposed || !active)
			{
				return;
			}

			_disposed = true;
			End();
		}
	}
}
