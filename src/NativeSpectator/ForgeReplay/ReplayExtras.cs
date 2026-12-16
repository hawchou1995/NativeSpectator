using System;
using System.Collections.Generic;

namespace ForgeReplay;

internal static class ReplayExtras
{
	internal static bool Gun(WorldState state, int slot, out PlayerGun gun)
	{
		gun = default(PlayerGun);
		if (!state.Extras.TryGetValue((Kind: (ushort)62, Key: (ulong)slot), out byte[] value))
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		int num = (int)payloadReader.U();
		int clipSize = (int)payloadReader.U();
		ulong num2 = payloadReader.U();
		int num3 = (int)payloadReader.U();
		gun = new PlayerGun(num - 1, clipSize, (num2 & 1) != 0, num3 - 1);
		return true;
	}

	internal static bool Aim(WorldState state, int slot, out bool aiming)
	{
		aiming = false;
		if (!state.Extras.TryGetValue((Kind: (ushort)108, Key: (ulong)slot), out byte[] value))
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		aiming = payloadReader.U() != 0;
		return true;
	}

	internal static bool AnimLayer(WorldState state, int slot, int layer, out BodyLayer played)
	{
		played = default(BodyLayer);
		if (!state.Extras.TryGetValue((Kind: (ushort)113, Key: BodyStates.Key(slot, layer)), out byte[] value))
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		played = new BodyLayer((int)payloadReader.S(), payloadReader.S(), (int)payloadReader.U(), (int)payloadReader.U());
		return true;
	}

	internal static bool MeleeCharging(WorldState state, int slot)
	{
		if (!state.Extras.TryGetValue((Kind: (ushort)63, Key: (ulong)slot), out byte[] value))
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		return payloadReader.U() != 0;
	}

	internal static bool Holding(WorldState state, int slot, out float x, out float y, out float z)
	{
		x = (y = (z = 0f));
		if (!state.Extras.TryGetValue((Kind: (ushort)87, Key: (ulong)slot), out byte[] value))
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		if (payloadReader.U() == 0L)
		{
			return false;
		}
		(x, y, z) = payloadReader.Pos();
		return true;
	}

	internal static bool Place(WorldState state, int slot, out PlayerPlace place)
	{
		place = default(PlayerPlace);
		if (!state.Extras.TryGetValue((Kind: (ushort)88, Key: (ulong)slot), out byte[] value))
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		place = new PlayerPlace((int)payloadReader.U(), (int)payloadReader.U() - 1, (int)payloadReader.U());
		return true;
	}

	internal static List<(uint Id, int Uses, List<(uint Effect, float Value)> Effects)> Boosters(WorldState state, int slot)
	{
		List<(uint, int, List<(uint, float)>)> list = new List<(uint, int, List<(uint, float)>)>();
		if (!state.Extras.TryGetValue((Kind: (ushort)86, Key: (ulong)slot), out byte[] value))
		{
			return list;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		for (ulong num = payloadReader.U(); num != 0; num--)
		{
			uint item = (uint)payloadReader.U();
			int item2 = (int)payloadReader.U();
			List<(uint, float)> list2 = new List<(uint, float)>();
			for (ulong num2 = payloadReader.U(); num2 != 0; num2--)
			{
				list2.Add(((uint)payloadReader.U(), (float)payloadReader.S() / 1000f));
			}
			list.Add((item, item2, list2));
		}
		return list;
	}

	internal static bool Mind(WorldState state, int entity, out EnemyMind mind)
	{
		mind = default(EnemyMind);
		if (!state.Extras.TryGetValue((Kind: (ushort)69, Key: (ulong)entity), out byte[] value))
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		int target = (int)payloadReader.U() - 1;
		ulong num = payloadReader.U();
		mind = new EnemyMind(target, (num & 1) != 0, (num & 2) != 0, (int)payloadReader.U());
		return true;
	}

	internal static bool WakeUp(WorldState state, int entity, out (bool Turn, int Index, uint DelayMs) wake)
	{
		wake = default((bool, int, uint));
		if (!state.Extras.TryGetValue((Kind: (ushort)92, Key: (ulong)entity), out byte[] value))
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		wake = (Turn: payloadReader.U() == 1, Index: (int)Math.Min(payloadReader.U(), 2147483647uL), DelayMs: (uint)Math.Min(payloadReader.U(), 4294967295uL));
		return true;
	}

	internal static bool Look(WorldState state, int entity, out EnemyLook look)
	{
		look = default(EnemyLook);
		if (!state.Extras.TryGetValue((Kind: (ushort)71, Key: (ulong)entity), out byte[] value))
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		look = new EnemyLook((float)payloadReader.U() / 1000f, (int)payloadReader.S(), (int)payloadReader.U());
		return true;
	}

	internal static ThrownState Thrown(byte[] payload)
	{
		PayloadReader payloadReader = PayloadReader.Over(payload);
		ulong key = payloadReader.U();
		int phase = (int)payloadReader.U();
		ulong extra = payloadReader.U();
		var (x, y, z) = payloadReader.Pos();
		return new ThrownState(key, phase, extra, x, y, z, (uint)payloadReader.U(), (int)payloadReader.U() - 1);
	}

	internal static IEnumerable<ThrownState> ThrownNow(WorldState state)
	{
		foreach (var (stateKey2, payload) in state.Extras)
		{
			if (stateKey2.Kind == 72)
			{
				ThrownState thrownState = Thrown(payload);
				if (thrownState.Phase != 2)
				{
					yield return thrownState;
				}
			}
		}
	}

	internal static ZoneLightMap? Lights(WorldState state)
	{
		if (!state.Extras.TryGetValue((Kind: (ushort)66, Key: 0uL), out byte[] value))
		{
			return null;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		byte[][][] array = new byte[payloadReader.Count()][][];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new byte[payloadReader.Count()][];
			for (int j = 0; j < array[i].Length; j++)
			{
				array[i][j] = new byte[payloadReader.Count()];
				for (int k = 0; k < array[i][j].Length; k++)
				{
					array[i][j][k] = (byte)payloadReader.U();
				}
			}
		}
		int sequenceSections = (int)payloadReader.U();
		float sequenceDelayS = (float)payloadReader.U() / 1000f;
		var (x, y, z) = payloadReader.Pos();
		return new ZoneLightMap(array, sequenceSections, sequenceDelayS, x, y, z);
	}

	internal static bool Timer(WorldState state, out TimerShown timer)
	{
		timer = default(TimerShown);
		if (!state.Extras.TryGetValue((Kind: (ushort)68, Key: 0uL), out byte[] value))
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		timer = new TimerShown(payloadReader.U() != 0, (int)payloadReader.U(), payloadReader.U() != 0, payloadReader.Text());
		return true;
	}

	internal static bool ReactorText(WorldState state, ulong key, out string message, out string before, out string after)
	{
		message = (before = (after = ""));
		if (!state.Extras.TryGetValue((Kind: (ushort)89, Key: key), out byte[] value))
		{
			return false;
		}
		PayloadReader payloadReader = PayloadReader.Over(value);
		payloadReader.U();
		bool result = payloadReader.U() != 0;
		message = payloadReader.Text();
		before = payloadReader.Text();
		after = payloadReader.Text();
		return result;
	}

	internal static SaidLine Said(byte[] payload)
	{
		PayloadReader payloadReader = PayloadReader.Over(payload);
		return new SaidLine((int)payloadReader.U(), (uint)payloadReader.U(), (uint)payloadReader.U(), (uint)payloadReader.U(), (uint)payloadReader.U(), (uint)payloadReader.U(), (int)payloadReader.U() - 1);
	}

	internal static WorldEventLine WorldEvent(byte[] payload)
	{
		PayloadReader payloadReader = PayloadReader.Over(payload);
		int type = (int)payloadReader.U();
		bool accepted = payloadReader.U() != 0;
		int trigger = (int)payloadReader.U();
		int layer = (int)payloadReader.U();
		int dimension = (int)payloadReader.U();
		int zone = (int)payloadReader.U();
		float delayS = (float)payloadReader.U() / 100f;
		float durationS = (float)payloadReader.U() / 100f;
		bool enabled = payloadReader.U() != 0;
		uint sound = (uint)payloadReader.U();
		uint dialogue = (uint)payloadReader.U();
		uint fog = (uint)payloadReader.U();
		float fogTransitionS = (float)payloadReader.U() / 100f;
		int count = (int)payloadReader.U();
		uint enemy = (uint)payloadReader.U();
		var (x, y, z) = payloadReader.Pos();
		return new WorldEventLine(type, accepted, trigger, layer, dimension, zone, delayS, durationS, enabled, sound, dialogue, fog, fogTransitionS, count, enemy, x, y, z, payloadReader.Text(), payloadReader.Text(), payloadReader.Text(), payloadReader.Text(), payloadReader.Text());
	}

	internal static (int Kind, float DurationS, string Text) Intel(byte[] payload)
	{
		PayloadReader payloadReader = PayloadReader.Over(payload);
		return (Kind: (int)payloadReader.U(), DurationS: (float)payloadReader.U() / 10f, Text: payloadReader.Text());
	}

	internal static TerminalPrint Printed(byte[] payload)
	{
		PayloadReader payloadReader = PayloadReader.Over(payload);
		return new TerminalPrint(payloadReader.U(), (int)payloadReader.U(), (float)payloadReader.U() / 1000f, payloadReader.Text());
	}

	internal static (ulong Key, string Text) Typed(byte[] payload)
	{
		PayloadReader payloadReader = PayloadReader.Over(payload);
		return (Key: payloadReader.U(), Text: payloadReader.Text());
	}

	internal static (int Entity, float Strength, float X, float Y, float Z) Beat(byte[] payload)
	{
		PayloadReader payloadReader = PayloadReader.Over(payload);
		int item = (int)payloadReader.U();
		float item2 = (float)payloadReader.U() / 100f;
		var (item3, item4, item5) = payloadReader.Pos();
		return (Entity: item, Strength: item2, X: item3, Y: item4, Z: item5);
	}

	internal static (int Burst, int Type, float Dx, float Dy, float Dz, int Target) AimedProjectile(byte[] payload)
	{
		PayloadReader payloadReader = PayloadReader.Over(payload);
		payloadReader.U();
		payloadReader.U();
		payloadReader.Pos();
		int item = (int)payloadReader.U();
		int item2 = (int)payloadReader.U();
		var (item3, item4, item5) = payloadReader.Pos();
		return (Burst: item, Type: item2, Dx: item3, Dy: item4, Dz: item5, Target: (int)payloadReader.U() - 1);
	}
}
