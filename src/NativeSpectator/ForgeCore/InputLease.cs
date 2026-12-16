using System;
using Il2CppInterop.Runtime;
using Il2CppSystem;
using UnityEngine;

namespace ForgeCore;

public sealed class InputLease : System.IDisposable
{
	private enum Query
	{
		GetButton,
		GetButtonDown,
		GetButtonUp,
		GetAxis
	}

	private static readonly InputLeaseBook Book = new InputLeaseBook();

	private static InputMapper.DelGetButton? _button;

	private static InputMapper.DelGetButton? _down;

	private static InputMapper.DelGetButton? _up;

	private static InputMapper.DelGetButton? _ownButton;

	private static InputMapper.DelGetButton? _ownDown;

	private static InputMapper.DelGetButton? _ownUp;

	private static InputMapper.DelGetAxis? _axis;

	private static InputMapper.DelGetAxis? _ownAxis;

	private static bool _wrapped;

	private readonly InputLeaseBook.Entry _entry;

	private static bool _watchingDown;

	private static readonly bool[] Off = new bool[3];

	private static readonly bool[] Intent = new bool[3];

	private static bool _writing;

	public string Owner => _entry.Owner;

	public bool IsHeld => Book.Holds(_entry);

	private InputLease(InputLeaseBook.Entry entry)
	{
		_entry = entry;
	}

	public static InputLease Take(string modId)
	{
		WatchDown();
		return new InputLease(Book.Take(modId));
	}

	public void Block(params InputAction[] actions)
	{
		System.Span<int> span = stackalloc int[actions.Length];
		for (int i = 0; i < actions.Length; i++)
		{
			span[i] = (int)actions[i];
		}
		Book.Block(_entry, span);
		Apply();
	}

	public void BlockInteractions(params InteractionSwitch[] switches)
	{
		System.Span<int> span = stackalloc int[switches.Length];
		for (int i = 0; i < switches.Length; i++)
		{
			span[i] = (int)switches[i];
		}
		Book.HoldOff(_entry, span);
		SyncInteractions();
	}

	public void Steer(float sideways, float forward)
	{
		Book.Steer(_entry, steers: true, sideways, forward);
		Apply();
	}

	public void Press(InputAction action)
	{
		Book.Press(_entry, (int)action, Time.frameCount);
		Apply();
	}

	public void Release(InputAction action, bool requireConsumed = true)
	{
		if (Book.ReleaseButton(_entry, (int)action, Time.frameCount) && requireConsumed)
		{
			throw new System.InvalidOperationException("input.press-was-not-consumed-by-game");
		}
	}

	public void SetAxis(InputAction action, float value)
	{
		Book.SetAxis(_entry, (int)action, value);
		Apply();
	}

	public void ReleasePressed(bool requireConsumed = true)
	{
		bool flag = false;
		if (_entry.AxisAction >= 0)
		{
			Book.SetAxis(_entry, _entry.AxisAction, 0f);
		}
		for (int i = 1; i < 128; i++)
		{
			if (_entry.Pressed[i])
			{
				flag |= Book.ReleaseButton(_entry, i, Time.frameCount);
			}
		}
		if (flag && requireConsumed)
		{
			throw new System.InvalidOperationException("input.press-was-not-consumed-by-game");
		}
	}

	public InputButtonState Button(InputAction action)
	{
		return _entry.Buttons[(int)action];
	}

	public void Guard(System.Func<string?> invalid, System.Action<string> ended)
	{
		Book.Guarded(_entry, invalid ?? throw new System.ArgumentNullException("invalid"), ended ?? throw new System.ArgumentNullException("ended"));
	}

	public void Dispose()
	{
		if (Book.Release(_entry))
		{
			Apply();
		}
	}

	public static bool Down(InputAction action)
	{
		return (_wrapped ? _down : InputMapper.GetButtonDown)?.Invoke(action, eFocusState.FPS) ?? false;
	}

	public static bool Held(InputAction action)
	{
		return (_wrapped ? _button : InputMapper.GetButton)?.Invoke(action, eFocusState.FPS) ?? false;
	}

	public static float Axis(InputAction action)
	{
		return (_wrapped ? _axis : InputMapper.GetAxis)?.Invoke(action, eFocusState.FPS) ?? 0f;
	}

	internal static void ReleaseAll()
	{
		Book.ReleaseAll();
		Apply();
	}

	private static void WatchDown()
	{
		if (!_watchingDown)
		{
			GameEvents.LocalPlayerDown += delegate
			{
				ReleaseAll();
			};
			_watchingDown = true;
		}
	}

	private static bool Blocks(InputAction action)
	{
		bool flag = _wrapped && Book.Blocks((int)action);
		if (flag)
		{
			eFocusState focus = Frame.Focus;
			bool flag2 = ((focus == eFocusState.MainMenu || focus == eFocusState.Map || focus == eFocusState.GlobalPopupMessage) ? true : false);
			flag = !flag2;
		}
		return flag;
	}

	private static void Admit(Query query)
	{
		if (!Book.HasGuard())
		{
			return;
		}
		for (int num = Book.Count - 1; num >= 0; num--)
		{
			if (num < Book.Count)
			{
				InputLeaseBook.Entry entry = Book.At(num);
				if (entry.Guard != null)
				{
					string text;
					try
					{
						text = entry.Guard();
					}
					catch (System.Exception ex)
					{
						text = "lifecycle-guard-threw:" + ex;
					}
					if (text != null)
					{
						if (Book.Release(entry))
						{
							Apply();
						}
						try
						{
							entry.Invalidated?.Invoke(text + ";query=" + query);
						}
						catch (System.Exception ex2)
						{
							Plugin.Logger.ErrorOnce("core-input-lease-guards-end-callback-threw", "An input lease guard's end callback threw: " + ex2);
						}
					}
				}
			}
		}
	}

	private static bool Pressed(InputAction action, Query query, out bool value)
	{
		value = false;
		if (!_wrapped || !Book.MayPress((int)action))
		{
			return false;
		}
		int frameCount = Time.frameCount;
		if (!Book.Presses((int)action, frameCount))
		{
			return false;
		}
		Admit(query);
		if (!Book.Presses((int)action, frameCount))
		{
			return false;
		}
		value = query switch
		{
			Query.GetButton => Book.Held((int)action),
			Query.GetButtonDown => Book.Down((int)action, frameCount),
			_ => Book.Up((int)action, frameCount),
		};
		return true;
	}

	private static bool Drives(InputAction action, out float value)
	{
		value = 0f;
		if (!_wrapped || !Book.Drives((int)action))
		{
			return false;
		}
		Admit(Query.GetAxis);
		if (!Book.Drives((int)action))
		{
			return false;
		}
		value = Book.Axis((int)action);
		return true;
	}

	private static float Steered(InputAction action)
	{
		return action switch
		{
			InputAction.MoveVertical => Book.Steered(sideways: false),
			InputAction.MoveHorizontal => Book.Steered(sideways: true),
			_ => 0f,
		};
	}

	private static bool Read(int index)
	{
		return index switch
		{
			0 => PlayerInteraction.CameraRayInteractionEnabled,
			1 => PlayerInteraction.SphereCheckInteractionEnabled,
			_ => PlayerInteraction.LadderInteractionEnabled,
		};
	}

	private static void Write(int index, bool value)
	{
		_writing = true;
		try
		{
			switch (index)
			{
			case 0:
				PlayerInteraction.CameraRayInteractionEnabled = value;
				break;
			case 1:
				PlayerInteraction.SphereCheckInteractionEnabled = value;
				break;
			default:
				PlayerInteraction.LadderInteractionEnabled = value;
				break;
			}
		}
		finally
		{
			_writing = false;
		}
	}

	private static void SyncInteractions()
	{
		for (int i = 0; i < 3; i++)
		{
			bool flag = Book.InteractionOff(i);
			if (flag != Off[i])
			{
				if (flag)
				{
					Patches.Ensure("InputLease.Interactions", typeof(InteractionSwitchHook));
					Intent[i] = Read(i);
					Off[i] = true;
					Write(i, value: false);
				}
				else
				{
					Off[i] = false;
					Write(i, Intent[i]);
				}
			}
		}
	}

	internal static bool InteractionWritten(int index, bool value)
	{
		if (_writing || !Off[index])
		{
			return value;
		}
		Intent[index] = value;
		return false;
	}

	private static void Apply()
	{
		SyncInteractions();
		if (Book.Engaged != _wrapped)
		{
			if (Book.Engaged)
			{
				Wrap();
			}
			else
			{
				Unwrap();
			}
		}
	}

	private static void Wrap()
	{
		_button = InputMapper.GetButton;
		_down = InputMapper.GetButtonDown;
		_up = InputMapper.GetButtonUp;
		_axis = InputMapper.GetAxis;
		if (_button == null || _down == null || _up == null || _axis == null)
		{
			throw new System.InvalidOperationException("The game's input delegates are not available.");
		}
		InputMapper.DelGetButton button = _button;
		InputMapper.DelGetButton down = _down;
		InputMapper.DelGetButton up = _up;
		InputMapper.DelGetAxis axis = _axis;
		_ownButton = DelegateSupport.ConvertDelegate<InputMapper.DelGetButton>((System.Func<InputAction, eFocusState, bool>)((InputAction a, eFocusState f) => (!Pressed(a, Query.GetButton, out var value4)) ? (!Blocks(a) && button.Invoke(a, f)) : value4));
		_ownDown = DelegateSupport.ConvertDelegate<InputMapper.DelGetButton>((System.Func<InputAction, eFocusState, bool>)((InputAction a, eFocusState f) => (!Pressed(a, Query.GetButtonDown, out var value3)) ? (!Blocks(a) && down.Invoke(a, f)) : value3));
		_ownUp = DelegateSupport.ConvertDelegate<InputMapper.DelGetButton>((System.Func<InputAction, eFocusState, bool>)((InputAction a, eFocusState f) => (!Pressed(a, Query.GetButtonUp, out var value2)) ? (!Blocks(a) && up.Invoke(a, f)) : value2));
		_ownAxis = DelegateSupport.ConvertDelegate<InputMapper.DelGetAxis>((System.Func<InputAction, eFocusState, float>)((InputAction a, eFocusState f) => (!Drives(a, out var value)) ? ((!Blocks(a)) ? axis.Invoke(a, f) : Steered(a)) : value));
		InputMapper.GetButton = _ownButton;
		InputMapper.GetButtonDown = _ownDown;
		InputMapper.GetButtonUp = _ownUp;
		InputMapper.GetAxis = _ownAxis;
		_wrapped = true;
	}

	private static void Unwrap()
	{
		_wrapped = false;
		Restore(InputMapper.GetButton, _ownButton, _button, "GetButton", delegate(InputMapper.DelGetButton? v)
		{
			InputMapper.GetButton = v;
		});
		Restore(InputMapper.GetButtonDown, _ownDown, _down, "GetButtonDown", delegate(InputMapper.DelGetButton? v)
		{
			InputMapper.GetButtonDown = v;
		});
		Restore(InputMapper.GetButtonUp, _ownUp, _up, "GetButtonUp", delegate(InputMapper.DelGetButton? v)
		{
			InputMapper.GetButtonUp = v;
		});
		Restore(InputMapper.GetAxis, _ownAxis, _axis, "GetAxis", delegate(InputMapper.DelGetAxis? v)
		{
			InputMapper.GetAxis = v;
		});
		_button = (_down = (_up = (_ownButton = (_ownDown = (_ownUp = null)))));
		_axis = (_ownAxis = null);
	}

	private static void Restore<T>(T? current, T? owned, T? original, string name, System.Action<T?> set) where T : Il2CppSystem.Object
	{
		if (NativeObjects.Same(current, owned))
		{
			set(original);
		}
		else if (!NativeObjects.Same(current, original))
		{
			Plugin.Logger.ErrorOnce("core-input-delegate-wrapped-over-by-another", "Input delegate " + name + " was wrapped over by another mod while input was leased; left as that mod set it (ForgeCore's wrapper now forwards everything).");
		}
	}
}
