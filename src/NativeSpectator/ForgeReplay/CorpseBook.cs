using System;
using System.Collections.Generic;

namespace ForgeReplay;

internal sealed class CorpseBook<T> where T : class
{
	internal const float KeepSeconds = 15f;

	private readonly List<(T Body, float Since)> _bodies = new List<(T, float)>();

	internal int Count => _bodies.Count;

	internal void Add(T body, float now)
	{
		_bodies.Add((body, now));
	}

	internal void Due(float now, Action<T> hide)
	{
		for (int num = _bodies.Count - 1; num >= 0; num--)
		{
			if (!(now - _bodies[num].Since < 15f))
			{
				hide(_bodies[num].Body);
				_bodies.RemoveAt(num);
			}
		}
	}

	internal void All(Action<T> hide)
	{
		foreach (var body in _bodies)
		{
			T item = body.Body;
			hide(item);
		}
		_bodies.Clear();
	}
}
