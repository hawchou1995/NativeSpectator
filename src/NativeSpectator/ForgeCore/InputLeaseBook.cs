using System;
using System.Collections.Generic;

namespace ForgeCore;

internal sealed class InputLeaseBook
{
	internal sealed class Entry
	{
		internal readonly string Owner;

		internal readonly bool[] Blocked = new bool[128];

		internal bool Steers;

		internal float Sideways;

		internal float Forward;

		internal readonly InputButtonState[] Buttons = new InputButtonState[128];

		internal readonly bool[] Pressed = new bool[128];

		internal readonly bool[] HeldOff = new bool[3];

		internal int AxisAction = -1;

		internal float AxisValue;

		internal Func<string?>? Guard;

		internal Action<string>? Invalidated;

		internal Entry(string owner)
		{
			Owner = owner;
		}
	}

	internal const int Actions = 128;

	internal const int Interactions = 3;

	private readonly List<Entry> _held = new List<Entry>();

	private readonly bool[] _blocked = new bool[128];

	private readonly bool[] _pressed = new bool[128];

	private readonly bool[] _axes = new bool[128];

	private readonly bool[] _interactionsOff = new bool[3];

	internal int Count => _held.Count;

	internal bool Engaged { get; private set; }

	internal Entry Take(string owner)
	{
		if (string.IsNullOrWhiteSpace(owner))
		{
			throw new ArgumentException("Name the mod (its plugin GUID).", "owner");
		}
		Entry entry = new Entry(owner);
		_held.Add(entry);
		return entry;
	}

	internal bool Holds(Entry entry)
	{
		return _held.Contains(entry);
	}

	internal void Block(Entry entry, ReadOnlySpan<int> actions)
	{
		if (!Holds(entry))
		{
			throw new InvalidOperationException("The input lease of " + entry.Owner + " was already released.");
		}
		Array.Clear(entry.Blocked);
		ReadOnlySpan<int> readOnlySpan = actions;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			int num = readOnlySpan[i];
			if (num < 0 || num >= 128)
			{
				throw new ArgumentOutOfRangeException("actions", "Input action " + num + " is outside 0.." + 127 + ".");
			}
			entry.Blocked[num] = true;
		}
		Recompute();
	}

	internal void HoldOff(Entry entry, ReadOnlySpan<int> switches)
	{
		if (!Holds(entry))
		{
			throw new InvalidOperationException("The input lease of " + entry.Owner + " was already released.");
		}
		Array.Clear(entry.HeldOff);
		ReadOnlySpan<int> readOnlySpan = switches;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			int num = readOnlySpan[i];
			if (num < 0 || num >= 3)
			{
				throw new ArgumentOutOfRangeException("switches", "Interaction switch " + num + " is outside 0.." + 2 + ".");
			}
			entry.HeldOff[num] = true;
		}
		Recompute();
	}

	internal bool InteractionOff(int index)
	{
		return _interactionsOff[index];
	}

	internal void Steer(Entry entry, bool steers, float sideways, float forward)
	{
		if (!Holds(entry))
		{
			throw new InvalidOperationException("The input lease of " + entry.Owner + " was already released.");
		}
		entry.Steers = steers;
		entry.Sideways = Math.Clamp(sideways, -1f, 1f);
		entry.Forward = Math.Clamp(forward, -1f, 1f);
		Recompute();
	}

	internal void Press(Entry entry, int action, int frame)
	{
		Check(entry, action);
		entry.Pressed[action] = true;
		entry.Buttons[action] = new InputButtonState
		{
			Held = true,
			DownPending = true,
			PressFrame = frame,
			ReleaseFrame = -1,
			DownQueryFrame = -1,
			UpQueryFrame = -1
		};
		Recompute();
	}

	internal bool ReleaseButton(Entry entry, int action, int frame)
	{
		if (!Holds(entry))
		{
			throw new InvalidOperationException("The input lease of " + entry.Owner + " was already released.");
		}
		if (action < 0 || action >= 128 || !entry.Pressed[action])
		{
			return false;
		}
		ref InputButtonState reference = ref entry.Buttons[action];
		if (!reference.Held && reference.UpPending)
		{
			return false;
		}
		bool result = reference.DownQueryFrame < 0;
		reference.Held = false;
		reference.ReleaseFrame = frame;
		reference.UpPending = true;
		reference.UpQueryFrame = -1;
		return result;
	}

	internal void SetAxis(Entry entry, int action, float value)
	{
		Check(entry, action);
		if (!float.IsFinite(value))
		{
			throw new ArgumentOutOfRangeException("value");
		}
		if (entry.AxisAction >= 0 && entry.AxisAction != action)
		{
			throw new InvalidOperationException("input.axis-already-leased:" + entry.AxisAction);
		}
		entry.AxisAction = action;
		entry.AxisValue = value;
		Recompute();
	}

	internal void Guarded(Entry entry, Func<string?> invalid, Action<string> invalidated)
	{
		if (!Holds(entry))
		{
			throw new InvalidOperationException("The input lease of " + entry.Owner + " was already released.");
		}
		entry.Guard = invalid;
		entry.Invalidated = invalidated;
	}

	internal bool HasGuard()
	{
		foreach (Entry item in _held)
		{
			if (item.Guard != null)
			{
				return true;
			}
		}
		return false;
	}

	internal Entry At(int index)
	{
		return _held[index];
	}

	private void Check(Entry entry, int action)
	{
		if (!Holds(entry))
		{
			throw new InvalidOperationException("The input lease of " + entry.Owner + " was already released.");
		}
		if (action <= 0 || action >= 128)
		{
			throw new ArgumentOutOfRangeException("action", "Input action " + action + " is outside 1.." + 127 + ".");
		}
	}

	internal bool Presses(int action, int frame)
	{
		if (!MayPress(action))
		{
			return false;
		}
		bool flag = false;
		foreach (Entry item in _held)
		{
			if (item.Pressed[action] && !item.Buttons[action].Held && frame > item.Buttons[action].ReleaseFrame + 1)
			{
				item.Pressed[action] = false;
				flag = true;
			}
		}
		if (flag)
		{
			Recompute();
		}
		return _pressed[action];
	}

	internal bool MayPress(int action)
	{
		if (action >= 0 && action < 128)
		{
			return _pressed[action];
		}
		return false;
	}

	internal bool Drives(int action)
	{
		if (action >= 0 && action < 128)
		{
			return _axes[action];
		}
		return false;
	}

	internal bool Held(int action)
	{
		return Newest(action)?.Buttons[action].Held ?? false;
	}

	internal bool Down(int action, int frame)
	{
		Entry entry = Newest(action);
		if (entry == null)
		{
			return false;
		}
		ref InputButtonState reference = ref entry.Buttons[action];
		if (reference.DownQueryFrame >= 0)
		{
			return frame == reference.DownQueryFrame;
		}
		if (!reference.DownPending)
		{
			return false;
		}
		reference.DownPending = false;
		reference.DownQueryFrame = frame;
		return true;
	}

	internal bool Up(int action, int frame)
	{
		Entry entry = Newest(action);
		if (entry == null)
		{
			return false;
		}
		ref InputButtonState reference = ref entry.Buttons[action];
		if (reference.UpQueryFrame >= 0)
		{
			return frame == reference.UpQueryFrame;
		}
		if (!reference.UpPending)
		{
			return false;
		}
		reference.UpPending = false;
		reference.UpQueryFrame = frame;
		return true;
	}

	internal float Axis(int action)
	{
		for (int num = _held.Count - 1; num >= 0; num--)
		{
			if (_held[num].AxisAction == action)
			{
				return _held[num].AxisValue;
			}
		}
		return 0f;
	}

	private Entry? Newest(int action)
	{
		for (int num = _held.Count - 1; num >= 0; num--)
		{
			if (_held[num].Pressed[action])
			{
				return _held[num];
			}
		}
		return null;
	}

	internal bool Release(Entry entry)
	{
		if (!_held.Remove(entry))
		{
			return false;
		}
		Recompute();
		return true;
	}

	internal int ReleaseAll()
	{
		int count = _held.Count;
		_held.Clear();
		Recompute();
		return count;
	}

	internal bool Blocks(int action)
	{
		if (action >= 0 && action < 128)
		{
			return _blocked[action];
		}
		return false;
	}

	internal float Steered(bool sideways)
	{
		for (int num = _held.Count - 1; num >= 0; num--)
		{
			if (_held[num].Steers)
			{
				if (!sideways)
				{
					return _held[num].Forward;
				}
				return _held[num].Sideways;
			}
		}
		return 0f;
	}

	private void Recompute()
	{
		Array.Clear(_blocked);
		Array.Clear(_pressed);
		Array.Clear(_axes);
		Array.Clear(_interactionsOff);
		bool flag = false;
		foreach (Entry item in _held)
		{
			for (int i = 0; i < 3; i++)
			{
				if (item.HeldOff[i])
				{
					_interactionsOff[i] = true;
				}
			}
			flag |= item.Steers;
			if (item.AxisAction >= 0)
			{
				_axes[item.AxisAction] = true;
				flag = true;
			}
			for (int j = 0; j < 128; j++)
			{
				if (item.Pressed[j])
				{
					_pressed[j] = true;
					flag = true;
				}
			}
			for (int k = 0; k < 128; k++)
			{
				if (item.Blocked[k])
				{
					_blocked[k] = true;
					flag = true;
				}
			}
		}
		Engaged = flag;
	}
}
