using System;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace ForgeCore;

public sealed class SweepQuery
{
	private Il2CppStructArray<RaycastHit> _hits;

	private int _count;

	public int Count => _count;

	public RaycastHit this[int rank]
	{
		get
		{
			if ((uint)rank >= (uint)_count)
			{
				throw new ArgumentOutOfRangeException("rank");
			}
			return _hits[rank];
		}
	}

	public SweepQuery(int capacity)
	{
		if (capacity <= 0)
		{
			throw new ArgumentOutOfRangeException("capacity", "A sweep holds at least one hit.");
		}
		_hits = new Il2CppStructArray<RaycastHit>(capacity);
	}

	public int Cast(Vector3 start, float radius, Vector3 direction, float distance, int mask, QueryTriggerInteraction triggers = QueryTriggerInteraction.UseGlobal)
	{
		int num;
		for (num = Run(start, radius, direction, distance, mask, triggers); num >= _hits.Length; num = Run(start, radius, direction, distance, mask, triggers))
		{
			_hits = new Il2CppStructArray<RaycastHit>(checked(_hits.Length * 2));
		}
		for (int i = 0; i < num; i++)
		{
			RaycastHit value = _hits[i];
			if (radius > 0f && value.distance <= 0f && value.collider != null)
			{
				value.point = ClosestTo(value.collider, start);
				_hits[i] = value;
			}
		}
		for (int j = 1; j < num; j++)
		{
			RaycastHit value2 = _hits[j];
			int num2 = j;
			while (num2 > 0 && _hits[num2 - 1].distance > value2.distance)
			{
				_hits[num2] = _hits[num2 - 1];
				num2--;
			}
			_hits[num2] = value2;
		}
		_count = num;
		return num;
	}

	private static Vector3 ClosestTo(Collider collider, Vector3 start)
	{
		MeshCollider meshCollider = collider.TryCast<MeshCollider>();
		if (!(meshCollider != null) || meshCollider.convex)
		{
			return collider.ClosestPoint(start);
		}
		return start;
	}

	private int Run(Vector3 start, float radius, Vector3 direction, float distance, int mask, QueryTriggerInteraction triggers)
	{
		if (!(radius > 0f))
		{
			return Physics.RaycastNonAlloc(start, direction, _hits, distance, mask, triggers);
		}
		return Physics.SphereCastNonAlloc(start, radius, direction, _hits, distance, mask, triggers);
	}
}
