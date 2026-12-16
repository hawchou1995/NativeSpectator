using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeCore;

public sealed class ColliderQuery
{
	private Il2CppReferenceArray<Collider> _hits;

	private readonly bool _grow;

	private int _count;

	public int Capacity => _hits.Length;

	public int Count => _count;

	public bool Truncated => _count >= _hits.Length;

	public Collider this[int index]
	{
		get
		{
			if ((uint)index >= (uint)_count)
			{
				throw new ArgumentOutOfRangeException("index");
			}
			return _hits[index];
		}
	}

	public ColliderQuery(int capacity, bool grow = false)
	{
		if (capacity <= 0)
		{
			throw new ArgumentOutOfRangeException("capacity", "A query holds at least one collider.");
		}
		_hits = new Il2CppReferenceArray<Collider>(capacity);
		_grow = grow;
	}

	public int Sphere(Vector3 position, float radius, int mask, QueryTriggerInteraction triggers)
	{
		int num = Physics.OverlapSphereNonAlloc(position, radius, _hits, mask, triggers);
		while (_grow && num >= _hits.Length)
		{
			_hits = new Il2CppReferenceArray<Collider>(checked(_hits.Length * 2));
			_count = 0;
			num = Physics.OverlapSphereNonAlloc(position, radius, _hits, mask, triggers);
		}
		for (int i = num; i < _count; i++)
		{
			_hits[i] = null;
		}
		_count = num;
		return num;
	}

	public void Clear()
	{
		for (int i = 0; i < _count; i++)
		{
			_hits[i] = null;
		}
		_count = 0;
	}
}
