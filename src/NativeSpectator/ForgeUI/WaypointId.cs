using System;

namespace ForgeUI;

public readonly struct WaypointId : IEquatable<WaypointId>
{
	internal int Slot { get; }

	internal int Generation { get; }

	public static WaypointId None => default(WaypointId);

	public bool IsNone => Generation == 0;

	internal WaypointId(int slot, int generation)
	{
		Slot = slot;
		Generation = generation;
	}

	public bool Equals(WaypointId other)
	{
		if (Slot == other.Slot)
		{
			return Generation == other.Generation;
		}
		return false;
	}

	public override bool Equals(object? obj)
	{
		if (obj is WaypointId other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return (Slot * 397) ^ Generation;
	}
}
