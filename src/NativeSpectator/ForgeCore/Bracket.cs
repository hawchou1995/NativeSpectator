using System;
using System.Collections.Generic;

namespace ForgeCore;

public sealed class Bracket<TCall>
{
	private interface ITap
	{
		PatchKinds Kinds { get; }

		void Before(TCall call);

		void After(TCall call, bool ran);

		void Faulted(TCall call, Exception error);
	}

	private sealed class Tap<TState> : ITap
	{
		private readonly Bracket<TCall> _owner;

		private readonly Func<TCall, TState>? _before;

		private readonly Action<TCall, TState, bool>? _after;

		private readonly Action<TCall, TState, Exception>? _faulted;

		private readonly Stack<TState>? _states;

		public PatchKinds Kinds { get; }

		internal Tap(Bracket<TCall> owner, Func<TCall, TState>? before, Action<TCall, TState, bool>? after, Action<TCall, TState, Exception>? faulted)
		{
			_owner = owner;
			_before = before;
			_after = after;
			_faulted = faulted;
			if (before != null && (after != null || faulted != null))
			{
				_states = new Stack<TState>();
			}
			Kinds = (PatchKinds)(((before != null) ? 1 : 0) | (int)((after != null || _states != null) ? PatchKinds.Postfix : PatchKinds.None) | (int)((faulted != null || _states != null) ? PatchKinds.Finalizer : PatchKinds.None));
		}

		public void Before(TCall call)
		{
			if (_before != null)
			{
				TState item = default(TState);
				try
				{
					item = _before(call);
				}
				catch (Exception error)
				{
					_owner.Failed("before", error);
				}
				_states?.Push(item);
			}
		}

		private bool Take(out TState state)
		{
			state = default(TState);
			if (_states != null)
			{
				return _states.TryPop(out state);
			}
			return true;
		}

		public void After(TCall call, bool ran)
		{
			if (!Take(out var state))
			{
				return;
			}
			try
			{
				_after?.Invoke(call, state, ran);
			}
			catch (Exception error)
			{
				_owner.Failed("after", error);
			}
		}

		public void Faulted(TCall call, Exception fault)
		{
			if (!Take(out var state))
			{
				return;
			}
			try
			{
				_faulted?.Invoke(call, state, fault);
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

	private Func<TCall, bool>[] _skips = Array.Empty<Func<TCall, bool>>();

	private PatchKinds _on;

	private long _calls;

	public string Module => _module;

	public long Calls => _calls;

	internal bool Active
	{
		get
		{
			if (_taps.Length == 0)
			{
				return _skips.Length != 0;
			}
			return true;
		}
	}

	internal Bracket(string module, Type patches)
	{
		_module = module;
		_patches = patches;
	}

	public IDisposable Before(Action<TCall> before)
	{
		Action<TCall> before2 = before;
		if (before2 == null)
		{
			throw new ArgumentNullException("before");
		}
		return Add(new Tap<bool>(this, delegate(TCall call)
		{
			before2(call);
			return true;
		}, null, null));
	}

	public IDisposable After(Action<TCall, bool> after)
	{
		Action<TCall, bool> after2 = after;
		if (after2 == null)
		{
			throw new ArgumentNullException("after");
		}
		return Add(new Tap<bool>(this, null, delegate(TCall call, bool _, bool ran)
		{
			after2(call, ran);
		}, null));
	}

	public IDisposable Around<TState>(Func<TCall, TState> before, Action<TCall, TState, bool>? after, Action<TCall, TState, Exception>? faulted = null)
	{
		return Add(new Tap<TState>(this, before ?? throw new ArgumentNullException("before"), after, faulted));
	}

	public IDisposable Skip(Func<TCall, bool> skip)
	{
		Func<TCall, bool> skip2 = skip;
		if (skip2 == null)
		{
			throw new ArgumentNullException("skip");
		}
		ITap[] taps = _taps;
		Func<TCall, bool>[] skips = _skips;
		int num = 0;
		Func<TCall, bool>[] array = new Func<TCall, bool>[1 + skips.Length];
		Func<TCall, bool>[] array2 = skips;
		foreach (Func<TCall, bool> func in array2)
		{
			array[num] = func;
			num++;
		}
		array[num] = skip2;
		num++;
		Apply(taps, array);
		return new Subscription(delegate
		{
			Apply(_taps, Array.FindAll(_skips, (Func<TCall, bool> other) => (object)other != skip2));
		});
	}

	private IDisposable Add(ITap tap)
	{
		ITap tap2 = tap;
		ITap[] taps = _taps;
		int num = 0;
		ITap[] array = new ITap[1 + taps.Length];
		ITap[] array2 = taps;
		foreach (ITap tap3 in array2)
		{
			array[num] = tap3;
			num++;
		}
		array[num] = tap2;
		num++;
		Apply(array, _skips);
		return new Subscription(delegate
		{
			Apply(Array.FindAll(_taps, (ITap other) => other != tap2), _skips);
		});
	}

	private void Apply(ITap[] taps, Func<TCall, bool>[] skips)
	{
		PatchKinds patchKinds = ((skips.Length != 0) ? PatchKinds.Prefix : PatchKinds.None);
		foreach (ITap tap in taps)
		{
			patchKinds |= tap.Kinds;
		}
		if ((patchKinds & ~_on) != 0)
		{
			_on = Patches.Set(_module, _patches, _on | patchKinds);
		}
		_taps = taps;
		_skips = skips;
		if ((_on & ~patchKinds) != 0)
		{
			_on = Patches.Set(_module, _patches, patchKinds);
		}
	}

	internal void RunBefore(TCall call)
	{
		_calls++;
		ITap[] taps = _taps;
		for (int i = 0; i < taps.Length; i++)
		{
			taps[i].Before(call);
		}
	}

	internal bool Skipped(TCall call)
	{
		Func<TCall, bool>[] skips = _skips;
		foreach (Func<TCall, bool> func in skips)
		{
			try
			{
				if (func(call))
				{
					return true;
				}
			}
			catch (Exception error)
			{
				Failed("skip", error);
			}
		}
		return false;
	}

	internal void RunAfter(TCall call, bool ran)
	{
		if ((_on & PatchKinds.Prefix) == 0)
		{
			_calls++;
		}
		ITap[] taps = _taps;
		for (int num = taps.Length - 1; num >= 0; num--)
		{
			taps[num].After(call, ran);
		}
	}

	internal void RunFaulted(TCall call, Exception error)
	{
		ITap[] taps = _taps;
		for (int num = taps.Length - 1; num >= 0; num--)
		{
			taps[num].Faulted(call, error);
		}
	}

	private void Failed(string end, Exception error)
	{
		Plugin.Logger.ErrorOnce("core-bracket-handler-failed", "A " + _module + " handler failed (" + end + "): " + error);
	}
}
