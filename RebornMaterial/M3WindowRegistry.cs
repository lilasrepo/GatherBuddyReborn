using Dalamud.Interface.Windowing;

namespace RebornMaterial;

public sealed class M3WindowRegistry(WindowSystem windowSystem) : IDisposable
{
	private readonly List<Window> _detached = [];
	private readonly List<Window> _closing = [];

	public WindowSystem WindowSystem { get; } = windowSystem;

	public M3WindowAppearanceStore Appearance { get; } = new();

	public T Add<T>(T window) where T : Window
	{
		if (Find(window.WindowName) != null)
		{
			throw new InvalidOperationException($"A window named {window.WindowName} is already registered.");
		}

		WindowSystem.AddWindow(window);
		return window;
	}

	public Window OpenDetached(Window window)
	{
		if (Find(window.WindowName) is { } existing)
		{
			if (!ReferenceEquals(existing, window) && window is IDisposable disposable)
			{
				disposable.Dispose();
			}

			Focus(existing);
			return existing;
		}

		WindowSystem.AddWindow(window);
		_detached.Add(window);
		Focus(window);
		return window;
	}

	public Window? Find(string windowName)
	{
		var id = M3WindowAppearanceStore.StableId(windowName);
		foreach (var window in WindowSystem.Windows)
		{
			if (M3WindowAppearanceStore.StableId(window.WindowName) == id)
			{
				return window as Window;
			}
		}

		return null;
	}

	public void Remove(Window window, bool dispose = false)
	{
		WindowSystem.RemoveWindow(window);
		_detached.Remove(window);
		Appearance.Forget(window);
		if (dispose && window is IDisposable disposable)
		{
			disposable.Dispose();
		}
	}

	public void Draw()
	{
		WindowSystem.Draw();
		if (_detached.Count == 0)
		{
			return;
		}

		foreach (var window in _detached)
		{
			if (!window.IsOpen)
			{
				_closing.Add(window);
			}
		}

		foreach (var window in _closing)
		{
			Remove(window, true);
		}

		_closing.Clear();
	}

	public void Dispose()
	{
		_closing.AddRange(_detached);
		foreach (var window in _closing)
		{
			Remove(window, true);
		}

		_closing.Clear();
		WindowSystem.RemoveAllWindows();
	}

	private static void Focus(Window window)
	{
		if (window is M3FoldWindow fold)
		{
			fold.OpenAndRestore();
			return;
		}

		window.IsOpen = true;
		window.BringToFront();
	}
}
