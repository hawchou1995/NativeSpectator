using System;

namespace ForgeCore;

public sealed class Pool<T> where T : class
{
	private readonly Func<T> _create;

	private readonly Action<T>? _taken;

	private readonly Action<T>? _returned;

	private readonly T[] _free;

	private int _freeCount;

	public int Capacity => _free.Length;

	public int Created { get; private set; }

	public int Free => _freeCount;

	internal Pool(int capacity, Func<T> create, Action<T>? taken, Action<T>? returned)
	{
		if (capacity <= 0)
		{
			throw new ArgumentOutOfRangeException("capacity", "A pool holds at least one item.");
		}
		_create = create ?? throw new ArgumentNullException("create");
		_taken = taken;
		_returned = returned;
		_free = new T[capacity];
	}

	public void Prewarm(int count)
	{
		count = Math.Min(count, Capacity);
		while (Created < count)
		{
			_free[_freeCount++] = Make();
		}
	}

	public bool TryTake(out T item)
	{
		if (_freeCount > 0)
		{
			item = _free[--_freeCount];
			_free[_freeCount] = null;
		}
		else
		{
			if (Created >= Capacity)
			{
				item = null;
				return false;
			}
			item = Make();
		}
		_taken?.Invoke(item);
		return true;
	}

	public void Return(T item)
	{
		if (item == null)
		{
			throw new ArgumentNullException("item");
		}
		if (_freeCount == _free.Length)
		{
			throw new InvalidOperationException("More items returned than were taken from this pool.");
		}
		_returned?.Invoke(item);
		_free[_freeCount++] = item;
	}

	public void Discard(T item)
	{
		if (item == null)
		{
			throw new ArgumentNullException("item");
		}
		if (Created == _freeCount)
		{
			throw new InvalidOperationException("More items discarded than were taken from this pool.");
		}
		Created--;
	}

	public void Drain(Action<T> release)
	{
		if (release == null)
		{
			throw new ArgumentNullException("release");
		}
		while (_freeCount > 0)
		{
			T obj = _free[--_freeCount];
			_free[_freeCount] = null;
			Created--;
			release(obj);
		}
	}

	private T Make()
	{
		T result = _create() ?? throw new InvalidOperationException("The pool's factory returned nothing.");
		Created++;
		return result;
	}
}
public static class Pool
{
	public static Pool<T> Create<T>(int capacity, Func<T> create, Action<T>? taken = null, Action<T>? returned = null) where T : class
	{
		return new Pool<T>(capacity, create, taken, returned);
	}
}
