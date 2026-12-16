using System;
using System.Collections.Generic;

namespace ForgeUI;

internal sealed class ScreenArbiter
{
	private sealed class Claim
	{
		internal object Key;

		internal string Id = "";

		internal int Priority;

		internal float Since;

		internal float Last;

		internal Action? Preempted;
	}

	public const float WaitWindow = 0.5f;

	private readonly List<Claim> _waiting = new List<Claim>();

	private Claim? _holder;

	public string? Holder => _holder?.Id;

	public string? Other { get; private set; }

	public ScreenGrant Request(object key, string id, int priority, float now, Action? preempted)
	{
		Other = null;
		if (_holder != null && _holder.Key == key)
		{
			_holder.Last = now;
			return ScreenGrant.Granted;
		}
		Claim claim = Waiter(key) ?? new Claim
		{
			Key = key,
			Id = id,
			Since = now
		};
		claim.Priority = priority;
		claim.Last = now;
		claim.Preempted = preempted;
		if (_holder != null)
		{
			if (priority > _holder.Priority)
			{
				Claim holder = _holder;
				Other = holder.Id;
				Take(claim);
				holder.Preempted?.Invoke();
				return ScreenGrant.Preempted;
			}
			Wait(claim);
			Other = _holder.Id;
			return ScreenGrant.Waiting;
		}
		for (int i = 0; i < _waiting.Count; i++)
		{
			Claim claim2 = _waiting[i];
			if (claim2 != claim && !(now - claim2.Last > 0.5f) && (claim2.Priority > priority || (claim2.Priority == priority && claim2.Since < claim.Since)))
			{
				Wait(claim);
				Other = claim2.Id;
				return ScreenGrant.Waiting;
			}
		}
		Take(claim);
		return ScreenGrant.Granted;
	}

	public void Release(object key)
	{
		if (_holder != null && _holder.Key == key)
		{
			_holder = null;
		}
		for (int num = _waiting.Count - 1; num >= 0; num--)
		{
			if (_waiting[num].Key == key)
			{
				_waiting.RemoveAt(num);
			}
		}
	}

	private Claim? Waiter(object key)
	{
		foreach (Claim item in _waiting)
		{
			if (item.Key == key)
			{
				return item;
			}
		}
		return null;
	}

	private void Wait(Claim claim)
	{
		if (!_waiting.Contains(claim))
		{
			_waiting.Add(claim);
		}
	}

	private void Take(Claim claim)
	{
		_waiting.Remove(claim);
		_holder = claim;
	}
}
