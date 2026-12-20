using System;
using System.Collections.Generic;
using ForgeCore;
using UnityEngine;

namespace ForgeUI;

internal static class KeyHandBack
{
	private sealed class Share
	{
		internal KeyAction Action;

		internal KeyCode Key;

		internal InputAction[] Game = Array.Empty<InputAction>();

		internal bool RawHeld;

		internal bool Passing;
	}

	private static readonly List<Share> Shares = new List<Share>();

	private static readonly List<InputAction> Blocked = new List<InputAction>();

	private static InputLease? _lease;

	private static int _bookVersion = -1;

	private static int _gameVersion = int.MinValue;

	internal static void Update()
	{
		if (KeyBinds.Actions.Count == 0)
		{
			return;
		}
		if (!Live())
		{
			End();
			return;
		}
		List<GameKeys.Binding> game = GameKeys.All();
		if (_bookVersion != KeyBinds.Book.Version || _gameVersion != GameKeys.Version)
		{
			Rebuild(game);
		}
		if (Shares.Count == 0)
		{
			End();
			return;
		}
		if (_lease == null || !_lease.IsHeld)
		{
			Reset();
			_lease = InputLease.Take("HawChow.NativeSpectator.Core");
			_lease.Block(Blocked.ToArray());
		}
		foreach (Share share in Shares)
		{
			bool key = UnityEngine.Input.GetKey(share.Key);
			ref KeyGesture pulse = ref share.Action.Pulse;
			if (key && !share.RawHeld && !pulse.Busy)
			{
				share.Passing = true;
				Give(share, down: true);
			}
			else if (!key && share.Passing)
			{
				share.Passing = false;
				Give(share, down: false);
			}
			if (pulse.GiveDown)
			{
				Give(share, down: true);
			}
			if (pulse.GiveUp)
			{
				Give(share, down: false);
			}
			share.RawHeld = key;
		}
	}

	private static void Give(Share share, bool down)
	{
		if (_lease == null)
		{
			return;
		}
		InputAction[] game = share.Game;
		foreach (InputAction action in game)
		{
			if (down)
			{
				_lease.Press(action);
			}
			else
			{
				_lease.Release(action, requireConsumed: false);
			}
		}
	}

	private static bool Live()
	{
		if (!KeyBinds.Capture.Active)
		{
			return UIKitFrame.InPlay();
		}
		return false;
	}

	private static void Rebuild(List<GameKeys.Binding> game)
	{
		_bookVersion = KeyBinds.Book.Version;
		_gameVersion = GameKeys.Version;
		End();
		Shares.Clear();
		Blocked.Clear();
		List<InputAction> list = new List<InputAction>();
		foreach (KeyAction action in KeyBinds.Actions)
		{
			if (action.Code == 0 || !KeyBinds.Book.HandsBack(action.Index))
			{
				continue;
			}
			KeyCode code = (KeyCode)action.Code;
			list.Clear();
			foreach (GameKeys.Binding item in game)
			{
				if (item.Button && item.Key == code && !list.Contains(item.Action))
				{
					list.Add(item.Action);
				}
			}
			if (list.Count == 0)
			{
				continue;
			}
			Shares.Add(new Share
			{
				Action = action,
				Key = code,
				Game = list.ToArray()
			});
			foreach (InputAction item2 in list)
			{
				if (!Blocked.Contains(item2))
				{
					Blocked.Add(item2);
				}
			}
		}
	}

	private static void End()
	{
		if (_lease != null)
		{
			_lease.Dispose();
			_lease = null;
			Reset();
		}
	}

	private static void Reset()
	{
		foreach (Share share in Shares)
		{
			share.Passing = false;
			share.RawHeld = UnityEngine.Input.GetKey(share.Key);
		}
	}
}
