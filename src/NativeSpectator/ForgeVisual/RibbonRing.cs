using System;

namespace ForgeVisual;

internal sealed class RibbonRing<T> where T : struct
{
	private readonly T[] _ring;

	private int _head;

	private float _next;

	internal int Count => _ring.Length;

	internal float Step { get; }

	internal T this[int i] => _ring[(_head - i + _ring.Length * 2) % _ring.Length];

	internal RibbonRing(int points, float step)
	{
		if (points < 2)
		{
			throw new ArgumentOutOfRangeException("points", "A ribbon has at least two points.");
		}
		if (!(step > 0f))
		{
			throw new ArgumentOutOfRangeException("step", "The sample step must be positive.");
		}
		_ring = new T[points];
		Step = step;
	}

	internal void Reset(T start, float now)
	{
		for (int i = 0; i < _ring.Length; i++)
		{
			_ring[i] = start;
		}
		_head = 0;
		_next = now + Step;
	}

	internal void Sample(T position, float now)
	{
		while (now >= _next)
		{
			_head = (_head + 1) % _ring.Length;
			_ring[_head] = position;
			_next += Step;
			if (now - _next > 0.1f)
			{
				_next = now + Step;
			}
		}
		_ring[_head] = position;
	}
}
