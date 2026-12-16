using System;
using Agents;

namespace ForgeCore;

public static class PlayerHits
{
	public delegate HitState HitBefore(Dam_PlayerDamageBase receiver, ref float damage, Agent? source);

	private static (string Owner, Func<Dam_PlayerDamageBase, float, Agent?, float> Redirect)[] _redirects = Array.Empty<(string, Func<Dam_PlayerDamageBase, float, Agent, float>)>();

	private static (string Owner, Func<Dam_PlayerDamageBase, pInfection, bool> Allow)[] _gates = Array.Empty<(string, Func<Dam_PlayerDamageBase, pInfection, bool>)>();

	private static (string Owner, Action<Dam_PlayerDamageBase, float, Agent?> Watcher)[] _watchers = Array.Empty<(string, Action<Dam_PlayerDamageBase, float, Agent>)>();

	private static string? _hitOwner;

	private static string? _infectionOwner;

	internal static HitBefore? HitBeforeCall;

	internal static Action<Dam_PlayerDamageBase, Agent?, HitState>? HitAfter;

	internal static Action<HitState>? HitFaulted;

	internal static Func<Dam_PlayerDamageBase, float>? InfectionBefore;

	internal static Action<Dam_PlayerDamageBase, pInfection, float>? InfectionAfter;

	[ThreadStatic]
	private static int _authored;

	public static bool AuthoredInfection => _authored > 0;

	public static void Redirect(string owner, Func<Dam_PlayerDamageBase, float, Agent?, float>? redirect)
	{
		if (redirect != null)
		{
			Ensure(typeof(PlayerHitRedirectHook));
		}
		_redirects = Replace(_redirects, owner, redirect);
	}

	public static void GateInfection(string owner, Func<Dam_PlayerDamageBase, pInfection, bool>? allow)
	{
		if (allow != null)
		{
			Ensure(typeof(PlayerInfectionHooks));
		}
		_gates = Replace(_gates, owner, allow);
	}

	public static void WriteAuthoredInfection(Dam_PlayerDamageBase damage, pInfection data, bool sync, bool updatePageMap)
	{
		_authored++;
		try
		{
			damage.ModifyInfection(data, sync, updatePageMap);
		}
		finally
		{
			_authored--;
		}
	}

	public static void Observe(string owner, HitBefore? before, Action<Dam_PlayerDamageBase, Agent?, HitState>? after, Action<HitState>? faulted)
	{
		if (before != null)
		{
			if (after == null)
			{
				throw new ArgumentNullException("after");
			}
			if (faulted == null)
			{
				throw new ArgumentNullException("faulted");
			}
			Ensure(typeof(PlayerHitObserveHooks));
		}
		if (Claim(ref _hitOwner, owner, before != null))
		{
			HitBeforeCall = before;
			HitAfter = ((before == null) ? null : after);
			HitFaulted = ((before == null) ? null : faulted);
		}
	}

	public static void Watch(string owner, Action<Dam_PlayerDamageBase, float, Agent?>? watcher)
	{
		if (watcher != null)
		{
			Ensure(typeof(PlayerHitObserveHooks));
		}
		_watchers = Replace(_watchers, owner, watcher);
	}

	internal static void RunWatchers(Dam_PlayerDamageBase receiver, float damage, Agent? source)
	{
		(string, Action<Dam_PlayerDamageBase, float, Agent>)[] watchers = _watchers;
		for (int i = 0; i < watchers.Length; i++)
		{
			watchers[i].Item2(receiver, damage, source);
		}
	}

	public static void ObserveInfection(string owner, Func<Dam_PlayerDamageBase, float>? before, Action<Dam_PlayerDamageBase, pInfection, float>? after)
	{
		if (before != null)
		{
			if (after == null)
			{
				throw new ArgumentNullException("after");
			}
			Ensure(typeof(PlayerInfectionHooks));
		}
		if (Claim(ref _infectionOwner, owner, before != null))
		{
			InfectionBefore = before;
			InfectionAfter = ((before == null) ? null : after);
		}
	}

	private static void Ensure(Type hooks)
	{
		Patches.Ensure("PlayerHits", hooks);
	}

	private static (string, T)[] Replace<T>((string Owner, T Handler)[] list, string owner, T? handler) where T : class
	{
		string owner2 = owner;
		if (owner2 == null)
		{
			throw new ArgumentNullException("owner");
		}
		(string, T)[] array = Array.FindAll(list, ((string Owner, T Handler) entry) => entry.Owner != owner2);
		if (handler == null)
		{
			return array;
		}
		(string, T)[] array2 = array;
		int num = 0;
		(string, T)[] array3 = new(string, T)[1 + array2.Length];
		(string, T)[] array4 = array2;
		foreach ((string, T) tuple in array4)
		{
			array3[num] = tuple;
			num++;
		}
		array3[num] = (owner2, handler);
		num++;
		return array3;
	}

	private static bool Claim(ref string? holder, string owner, bool registering)
	{
		if (owner == null)
		{
			throw new ArgumentNullException("owner");
		}
		if (holder != null && holder != owner)
		{
			if (registering)
			{
				throw new InvalidOperationException("PlayerHits already has an observer from " + holder + ".");
			}
			return false;
		}
		holder = (registering ? owner : null);
		return true;
	}

	internal static float RedirectDamage(Dam_PlayerDamageBase receiver, float damage, Agent? source)
	{
		(string, Func<Dam_PlayerDamageBase, float, Agent, float>)[] redirects = _redirects;
		for (int i = 0; i < redirects.Length; i++)
		{
			damage = redirects[i].Item2(receiver, damage, source);
		}
		return damage;
	}

	internal static bool AllowInfection(Dam_PlayerDamageBase receiver, pInfection data)
	{
		(string, Func<Dam_PlayerDamageBase, pInfection, bool>)[] gates = _gates;
		for (int i = 0; i < gates.Length; i++)
		{
			if (!gates[i].Item2(receiver, data))
			{
				return false;
			}
		}
		return true;
	}
}
