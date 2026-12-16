using System;

namespace ForgeCore;

internal sealed class Observers<T> where T : class
{
	private T[] _items = Array.Empty<T>();

	public bool Any { get; private set; }

	public T[] Items => _items;

	public IDisposable Add(T observer)
	{
		T observer2 = observer;
		if (observer2 == null)
		{
			throw new ArgumentNullException("observer");
		}
		T[] items = _items;
		int num = 0;
		T[] array = new T[1 + items.Length];
		T[] array2 = items;
		foreach (T val in array2)
		{
			array[num] = val;
			num++;
		}
		array[num] = observer2;
		num++;
		_items = array;
		Any = true;
		return new Subscription(delegate
		{
			Remove(observer2);
		});
	}

	private void Remove(T observer)
	{
		int num = Array.IndexOf(_items, observer);
		if (num >= 0)
		{
			T[] array = new T[_items.Length - 1];
			Array.Copy(_items, 0, array, 0, num);
			Array.Copy(_items, num + 1, array, num, array.Length - num);
			_items = array;
			Any = array.Length != 0;
		}
	}
}
