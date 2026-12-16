using System;
using System.Collections.Generic;

namespace ForgeVisual;

internal sealed class FieldLeases<T> where T : struct
{
	internal sealed class Entry
	{
		internal T Value;

		public bool Alive { get; internal set; }
	}

	private readonly Func<T> _read;

	private readonly Action<T> _write;

	private readonly Func<T, T, float, T> _lerp;

	private readonly Func<T, T, bool>? _equal;

	private readonly List<Entry> _stack = new List<Entry>();

	private FieldReceipt<T> _receipt;

	private T _original;

	private T _from;

	private T _to;

	private float _seconds;

	private float _elapsed;

	private bool _live;

	private bool _moving;

	public bool Live => _live;

	public bool Moving => _moving;

	public T Native
	{
		get
		{
			if (!_live)
			{
				return _read();
			}
			return _original;
		}
	}

	public FieldLeases(Func<T> read, Action<T> write, Func<T, T, float, T> lerp, Func<T, T, bool>? equal = null)
	{
		_read = read;
		_write = write;
		_lerp = lerp;
		_equal = equal;
	}

	public bool Owns(Entry entry)
	{
		if (entry.Alive && _live)
		{
			return _receipt.Release(_read());
		}
		return false;
	}

	public Entry Hold(Entry? entry, T value, float seconds)
	{
		if (entry != null && entry.Alive)
		{
			_stack.Remove(entry);
		}
		else
		{
			entry = new Entry();
		}
		if (!_live)
		{
			_original = _read();
			_receipt = new FieldReceipt<T>(_original, _equal);
			_live = true;
		}
		entry.Value = value;
		entry.Alive = true;
		_stack.Add(entry);
		Go(seconds);
		return entry;
	}

	public void Drop(Entry entry, float seconds)
	{
		if (!entry.Alive)
		{
			return;
		}
		entry.Alive = false;
		_stack.Remove(entry);
		if (!_live)
		{
			return;
		}
		if (_stack.Count == 0 && seconds <= 0f)
		{
			if (_receipt.Release(_read()))
			{
				_write(_original);
			}
			_live = (_moving = false);
		}
		else
		{
			Go(seconds);
		}
	}

	public void Tick(float deltaSeconds)
	{
		if (!_moving)
		{
			return;
		}
		_elapsed += Math.Max(0f, deltaSeconds);
		bool flag = _elapsed >= _seconds;
		Apply(flag ? _to : _lerp(_from, _to, _elapsed / _seconds));
		if (flag && _live)
		{
			_moving = false;
			if (_stack.Count == 0)
			{
				_live = false;
			}
		}
	}

	public void Abandon()
	{
		foreach (Entry item in _stack)
		{
			item.Alive = false;
		}
		_stack.Clear();
		_live = (_moving = false);
	}

	private void Go(float seconds)
	{
		_from = _read();
		T to;
		if (_stack.Count <= 0)
		{
			to = _original;
		}
		else
		{
			List<Entry> stack = _stack;
			to = stack[stack.Count - 1].Value;
		}
		_to = to;
		_seconds = seconds;
		_elapsed = 0f;
		_moving = seconds > 0f;
		if (!_moving)
		{
			Apply(_to);
			if (_live && _stack.Count == 0)
			{
				_live = false;
			}
		}
	}

	private void Apply(T value)
	{
		if (!_receipt.Accepts(_read()))
		{
			Abandon();
			return;
		}
		_write(value);
		_receipt.Written(_read());
	}
}
