using System;
using Player;
using UnityEngine;

namespace ForgeCore;

public static class PlayerStats
{
	private static Func<PlayerAgent, Vector3, Vector3>[] _walk = Array.Empty<Func<PlayerAgent, Vector3, Vector3>>();

	private static Func<bool>[] _unslowed = Array.Empty<Func<bool>>();

	private static Func<bool>[] _noFlinch = Array.Empty<Func<bool>>();

	private static Func<PlayerAgent?, float>[] _jump = Array.Empty<Func<PlayerAgent, float>>();

	private static Func<PlayerAgent?, bool>[] _noStamina = Array.Empty<Func<PlayerAgent, bool>>();

	internal static bool Walking => _walk.Length != 0;

	internal static bool Jumping => _jump.Length != 0;

	public static IDisposable Walk(Func<PlayerAgent, Vector3, Vector3> velocity)
	{
		Func<PlayerAgent, Vector3, Vector3> velocity2 = velocity;
		if (velocity2 == null)
		{
			throw new ArgumentNullException("velocity");
		}
		Patches.Ensure("PlayerStats.Walk", typeof(PlayerWalkHook));
		Func<PlayerAgent, Vector3, Vector3>[] walk = _walk;
		int num = 0;
		Func<PlayerAgent, Vector3, Vector3>[] array = new Func<PlayerAgent, Vector3, Vector3>[1 + walk.Length];
		Func<PlayerAgent, Vector3, Vector3>[] array2 = walk;
		foreach (Func<PlayerAgent, Vector3, Vector3> func in array2)
		{
			array[num] = func;
			num++;
		}
		array[num] = velocity2;
		num++;
		_walk = array;
		return new Subscription(delegate
		{
			_walk = Without<Func<PlayerAgent, Vector3, Vector3>>(_walk, velocity2);
		});
	}

	public static IDisposable CarryUnslowed(Func<bool> unslowed)
	{
		Func<bool> unslowed2 = unslowed;
		if (unslowed2 == null)
		{
			throw new ArgumentNullException("unslowed");
		}
		Patches.Ensure("PlayerStats.Walk", typeof(PlayerWalkHook));
		Func<bool>[] unslowed3 = _unslowed;
		int num = 0;
		Func<bool>[] array = new Func<bool>[1 + unslowed3.Length];
		Func<bool>[] array2 = unslowed3;
		foreach (Func<bool> func in array2)
		{
			array[num] = func;
			num++;
		}
		array[num] = unslowed2;
		num++;
		_unslowed = array;
		return new Subscription(delegate
		{
			_unslowed = Without(_unslowed, unslowed2);
		});
	}

	public static IDisposable Jump(Func<PlayerAgent?, float> speed)
	{
		Func<PlayerAgent?, float> speed2 = speed;
		if (speed2 == null)
		{
			throw new ArgumentNullException("speed");
		}
		Patches.Ensure("PlayerStats.Jump", typeof(PlayerJumpHook));
		Patches.Ensure("PlayerStats.Rise", typeof(PlayerRiseHook));
		Func<PlayerAgent, float>[] jump = _jump;
		int num = 0;
		Func<PlayerAgent, float>[] array = new Func<PlayerAgent, float>[1 + jump.Length];
		Func<PlayerAgent, float>[] array2 = jump;
		foreach (Func<PlayerAgent, float> func in array2)
		{
			array[num] = func;
			num++;
		}
		array[num] = speed2;
		num++;
		_jump = array;
		return new Subscription(delegate
		{
			_jump = Without<Func<PlayerAgent, float>>(_jump, speed2);
		});
	}

	public static IDisposable NoStamina(Func<PlayerAgent?, bool> free)
	{
		Func<PlayerAgent?, bool> free2 = free;
		if (free2 == null)
		{
			throw new ArgumentNullException("free");
		}
		Patches.Ensure("PlayerStats.Stamina", typeof(PlayerStaminaHook));
		Func<PlayerAgent, bool>[] noStamina = _noStamina;
		int num = 0;
		Func<PlayerAgent, bool>[] array = new Func<PlayerAgent, bool>[1 + noStamina.Length];
		Func<PlayerAgent, bool>[] array2 = noStamina;
		foreach (Func<PlayerAgent, bool> func in array2)
		{
			array[num] = func;
			num++;
		}
		array[num] = free2;
		num++;
		_noStamina = array;
		return new Subscription(delegate
		{
			_noStamina = Without<Func<PlayerAgent, bool>>(_noStamina, free2);
		});
	}

	public static IDisposable NoFlinch(Func<bool> calm)
	{
		Func<bool> calm2 = calm;
		if (calm2 == null)
		{
			throw new ArgumentNullException("calm");
		}
		Patches.Ensure("PlayerStats.Flinch", typeof(PlayerFlinchHook));
		Func<bool>[] noFlinch = _noFlinch;
		int num = 0;
		Func<bool>[] array = new Func<bool>[1 + noFlinch.Length];
		Func<bool>[] array2 = noFlinch;
		foreach (Func<bool> func in array2)
		{
			array[num] = func;
			num++;
		}
		array[num] = calm2;
		num++;
		_noFlinch = array;
		return new Subscription(delegate
		{
			_noFlinch = Without(_noFlinch, calm2);
		});
	}

	private static T[] Without<T>(T[] sources, T source) where T : class
	{
		T source2 = source;
		return Array.FindAll(sources, (T other) => other != source2);
	}

	internal static bool Unslowed()
	{
		return AnyOf(_unslowed);
	}

	internal static bool Calm()
	{
		return AnyOf(_noFlinch);
	}

	internal static bool StaminaFree(PlayerAgent? owner)
	{
		Func<PlayerAgent, bool>[] noStamina = _noStamina;
		foreach (Func<PlayerAgent, bool> func in noStamina)
		{
			try
			{
				if (func(owner))
				{
					return true;
				}
			}
			catch (Exception error)
			{
				Failed("stamina", error);
			}
		}
		return false;
	}

	internal static Vector3 Walked(PlayerAgent owner, Vector3 velocity)
	{
		Func<PlayerAgent, Vector3, Vector3>[] walk = _walk;
		foreach (Func<PlayerAgent, Vector3, Vector3> func in walk)
		{
			try
			{
				velocity = func(owner, velocity);
			}
			catch (Exception error)
			{
				Failed("walk", error);
			}
		}
		return velocity;
	}

	internal static float JumpSpeed(PlayerAgent? owner)
	{
		float num = 1f;
		Func<PlayerAgent, float>[] jump = _jump;
		foreach (Func<PlayerAgent, float> func in jump)
		{
			try
			{
				num *= func(owner);
			}
			catch (Exception error)
			{
				Failed("jump", error);
			}
		}
		return num;
	}

	private static bool AnyOf(Func<bool>[] sources)
	{
		foreach (Func<bool> func in sources)
		{
			try
			{
				if (func())
				{
					return true;
				}
			}
			catch (Exception error)
			{
				Failed("player stat", error);
			}
		}
		return false;
	}

	private static void Failed(string what, Exception error)
	{
		Plugin.Logger.ErrorOnce("core-source-failed", "A " + what + " source failed: " + error);
	}
}
