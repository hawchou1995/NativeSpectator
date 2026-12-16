using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForgeCore;

public sealed class RayBracket
{
	public delegate TState RayEnter<TState>(Transform transform, ref Weapon.WeaponHitData data, Vector3 origin);

	public delegate void RayExit<TState>(TState state, Transform transform, ref Weapon.WeaponHitData data, Vector3 origin, ref bool result, bool ran);

	public delegate void RayFaulted<TState>(TState state);

	private interface ITap
	{
		PatchKinds Kinds { get; }

		void Enter(Transform transform, ref Weapon.WeaponHitData data, Vector3 origin);

		void Exit(Transform transform, ref Weapon.WeaponHitData data, Vector3 origin, ref bool result, bool ran);

		void Faulted();
	}

	private sealed class Tap<TState> : ITap
	{
		private readonly RayBracket _owner;

		private readonly RayEnter<TState> _enter;

		private readonly RayExit<TState>? _exit;

		private readonly RayFaulted<TState>? _faulted;

		private readonly Stack<TState>? _states;

		public PatchKinds Kinds { get; }

		internal Tap(RayBracket owner, RayEnter<TState> enter, RayExit<TState>? exit, RayFaulted<TState>? faulted)
		{
			_owner = owner;
			_enter = enter;
			_exit = exit;
			_faulted = faulted;
			if (exit != null || faulted != null)
			{
				_states = new Stack<TState>();
			}
			Kinds = ((_states == null) ? PatchKinds.Prefix : (PatchKinds.Prefix | PatchKinds.Postfix | PatchKinds.Finalizer));
		}

		public void Enter(Transform transform, ref Weapon.WeaponHitData data, Vector3 origin)
		{
			TState item = default(TState);
			try
			{
				item = _enter(transform, ref data, origin);
			}
			catch (Exception error)
			{
				_owner.Failed("enter", error);
			}
			_states?.Push(item);
		}

		public void Exit(Transform transform, ref Weapon.WeaponHitData data, Vector3 origin, ref bool result, bool ran)
		{
			if (_states == null || !_states.TryPop(out var result2))
			{
				return;
			}
			try
			{
				_exit?.Invoke(result2, transform, ref data, origin, ref result, ran);
			}
			catch (Exception error)
			{
				_owner.Failed("exit", error);
			}
		}

		public void Faulted()
		{
			if (_states == null || !_states.TryPop(out var result))
			{
				return;
			}
			try
			{
				_faulted?.Invoke(result);
			}
			catch (Exception error)
			{
				_owner.Failed("faulted", error);
			}
		}
	}

	private readonly string _module;

	private readonly Type _patches;

	private ITap[] _taps = Array.Empty<ITap>();

	private PatchKinds _on;

	private long _calls;

	internal bool Active => _taps.Length != 0;

	public string Module => _module;

	public long Calls => _calls;

	internal RayBracket(string module, Type patches)
	{
		_module = module;
		_patches = patches;
	}

	public IDisposable Around<TState>(RayEnter<TState> enter, RayExit<TState>? exit, RayFaulted<TState>? faulted = null)
	{
		ITap tap = new Tap<TState>(this, enter ?? throw new ArgumentNullException("enter"), exit, faulted);
		ITap[] taps = _taps;
		int num = 0;
		ITap[] array = new ITap[1 + taps.Length];
		ITap[] array2 = taps;
		foreach (ITap tap2 in array2)
		{
			array[num] = tap2;
			num++;
		}
		array[num] = tap;
		num++;
		Apply(array);
		return new Subscription(delegate
		{
			Apply(Array.FindAll(_taps, (ITap other) => other != tap));
		});
	}

	private void Apply(ITap[] taps)
	{
		PatchKinds patchKinds = PatchKinds.None;
		foreach (ITap tap in taps)
		{
			patchKinds |= tap.Kinds;
		}
		if ((patchKinds & ~_on) != 0)
		{
			_on = Patches.Set(_module, _patches, _on | patchKinds);
		}
		_taps = taps;
		if ((_on & ~patchKinds) != 0)
		{
			_on = Patches.Set(_module, _patches, patchKinds);
		}
	}

	internal void RunEnter(Transform transform, ref Weapon.WeaponHitData data, Vector3 origin)
	{
		_calls++;
		ITap[] taps = _taps;
		for (int i = 0; i < taps.Length; i++)
		{
			taps[i].Enter(transform, ref data, origin);
		}
	}

	internal void RunExit(Transform transform, ref Weapon.WeaponHitData data, Vector3 origin, ref bool result, bool ran)
	{
		ITap[] taps = _taps;
		for (int num = taps.Length - 1; num >= 0; num--)
		{
			taps[num].Exit(transform, ref data, origin, ref result, ran);
		}
	}

	internal void RunFaulted()
	{
		ITap[] taps = _taps;
		for (int num = taps.Length - 1; num >= 0; num--)
		{
			taps[num].Faulted();
		}
	}

	private void Failed(string end, Exception error)
	{
		Plugin.Logger.ErrorOnce("core-game-hooks-handler-failed", "A " + _module + " handler failed (" + end + "): " + error);
	}
}
