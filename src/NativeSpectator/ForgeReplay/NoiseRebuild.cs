using System.Collections.Generic;

namespace ForgeReplay;

internal sealed class NoiseRebuild
{
	internal const int Run = 2;

	internal const int Jump = 3;

	internal const int Land = 5;

	private const int DoorOpen = 10;

	private const int DoorDestroyed = 11;

	private const int DoorOpening = 16;

	internal const float DoorReach = 4f;

	private readonly WorldState _state;

	private readonly int[] _locomotion = new int[4] { -1, -1, -1, -1 };

	private readonly uint[] _shotMs = new uint[4] { 4294967295u, 4294967295u, 4294967295u, 4294967295u };

	private readonly Dictionary<ulong, ulong> _doors = new Dictionary<ulong, ulong>();

	internal List<PlayerAction> Actions { get; } = new List<PlayerAction>();

	internal NoiseRebuild(WorldState state)
	{
		_state = state;
	}

	internal int Locomotion(int slot)
	{
		return _locomotion[slot & 3];
	}

	internal void Take(uint timeMs, ushort type, PayloadReader read)
	{
		switch (type)
		{
		case 10:
		{
			int num5 = (int)read.U() & 3;
			int num6 = (int)read.U();
			int num7 = _locomotion[num5];
			_locomotion[num5] = num6;
			if (num7 >= 0 && num7 != num6)
			{
				switch (num6)
				{
				case 2:
					AtPlayer(timeMs, num5, NoiseAction.Run);
					break;
				case 3:
					AtPlayer(timeMs, num5, NoiseAction.Jump);
					break;
				case 5:
					AtPlayer(timeMs, num5, NoiseAction.Land);
					break;
				}
			}
			break;
		}
		case 11:
		{
			int num4 = (int)read.U() & 3;
			read.U();
			var (x, y, z) = read.Pos();
			if (_shotMs[num4] != timeMs)
			{
				_shotMs[num4] = timeMs;
				Actions.Add(new PlayerAction(timeMs, num4, NoiseAction.Shot, x, y, z));
			}
			break;
		}
		case 12:
			AtPlayer(timeMs, (int)read.U() & 3, NoiseAction.Melee);
			break;
		case 20:
		{
			ulong key = read.U();
			ulong num = read.U();
			read.U();
			(float X, float Y, float Z) tuple = read.Pos();
			float item = tuple.X;
			float item2 = tuple.Y;
			float item3 = tuple.Z;
			ulong value;
			bool num2 = _doors.TryGetValue(key, out value);
			_doors[key] = num;
			if (!num2 || value == num)
			{
				break;
			}
			NoiseAction action;
			int num3;
			switch (num)
			{
			case 11uL:
				action = NoiseAction.DoorBreak;
				goto IL_0173;
			case 10uL:
			case 16uL:
				{
					if (value != 16 && value != 10)
					{
						action = NoiseAction.DoorOpen;
						goto IL_0173;
					}
					break;
				}
				IL_0173:
				num3 = Nearest(item, item2, item3);
				if (num3 >= 0)
				{
					Actions.Add(new PlayerAction(timeMs, num3, action, item, item2, item3));
				}
				break;
			}
			break;
		}
		}
	}

	internal static float Reach(NoiseAction action, Hearing hearing)
	{
		switch (action)
		{
		case NoiseAction.Run:
		case NoiseAction.Jump:
		case NoiseAction.Land:
		case NoiseAction.Melee:
		case NoiseAction.DoorOpen:
			return hearing.Movement;
		case NoiseAction.Shot:
		case NoiseAction.DoorBreak:
			return hearing.Gunfire;
		default:
			return float.NaN;
		}
	}

	private void AtPlayer(uint timeMs, int slot, NoiseAction action)
	{
		ref Pose reference = ref _state.Poses[slot];
		if (reference.Present)
		{
			Actions.Add(new PlayerAction(timeMs, slot, action, reference.X, reference.Y, reference.Z));
		}
	}

	private int Nearest(float x, float y, float z)
	{
		int result = -1;
		float num = 16f;
		for (int i = 0; i < 4; i++)
		{
			ref Pose reference = ref _state.Poses[i];
			if (reference.Present)
			{
				float num2 = (reference.X - x) * (reference.X - x) + (reference.Y - y) * (reference.Y - y) + (reference.Z - z) * (reference.Z - z);
				if (num2 <= num)
				{
					num = num2;
					result = i;
				}
			}
		}
		return result;
	}
}
