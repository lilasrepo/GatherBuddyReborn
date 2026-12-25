using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace RebornMaterial;

internal sealed class M3FrameCache<T>(int capacity, Func<int>? frameCounter = null)
{
	private readonly Dictionary<uint, (T Value, int Frame)> _entries = [];
	private int _limit;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private int CurrentFrame()
	{
		return frameCounter is null ? ImGui.GetFrameCount() : frameCounter();
	}

	public int Count => _entries.Count;

	public bool TryGet(uint key, out T value)
	{
		ref var entry = ref CollectionsMarshal.GetValueRefOrNullRef(_entries, key);
		if (Unsafe.IsNullRef(ref entry))
		{
			value = default!;
			return false;
		}

		entry.Frame = CurrentFrame();
		value = entry.Value;
		return true;
	}

	public void Set(uint key, T value)
	{
		var frame = CurrentFrame();
		ref var existing = ref CollectionsMarshal.GetValueRefOrNullRef(_entries, key);
		if (!Unsafe.IsNullRef(ref existing))
		{
			existing = (value, frame);
			return;
		}

		if (_entries.Count >= Math.Max(capacity, _limit))
		{
			foreach (var (stale, entry) in _entries)
			{
				if (entry.Frame < frame - 1)
				{
					_ = _entries.Remove(stale);
				}
			}

			_limit = _entries.Count * 2;
		}

		_entries[key] = (value, frame);
	}

	public void Remove(uint key)
	{
		_ = _entries.Remove(key);
	}

	public void Clear()
	{
		_entries.Clear();
		_limit = 0;
	}
}
