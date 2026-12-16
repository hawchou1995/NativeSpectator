using System;

namespace ForgeVisual;

public readonly struct ArmJoint : IEquatable<ArmJoint>
{
	public const int MaxTwists = 4;

	internal const int FirstFinger = 3;

	internal const int FirstForearmTwist = 18;

	internal const int FirstUpperTwist = 22;

	internal const int Count = 26;

	internal readonly int Index;

	public static readonly ArmJoint UpperArm = new ArmJoint(0);

	public static readonly ArmJoint Forearm = new ArmJoint(1);

	public static readonly ArmJoint Hand = new ArmJoint(2);

	private ArmJoint(int index)
	{
		Index = index;
	}

	public static ArmJoint Finger(int finger, int joint)
	{
		if ((uint)finger > 4u || (uint)joint > 2u)
		{
			throw new ArgumentOutOfRangeException("finger", "a finger is 0 to 4 and its joint 0 to 2");
		}
		return new ArmJoint(3 + finger * 3 + joint);
	}

	public static ArmJoint ForearmTwist(int index)
	{
		if ((uint)index >= 4u)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		return new ArmJoint(18 + index);
	}

	public static ArmJoint UpperArmTwist(int index)
	{
		if ((uint)index >= 4u)
		{
			throw new ArgumentOutOfRangeException("index");
		}
		return new ArmJoint(22 + index);
	}

	public bool Equals(ArmJoint other)
	{
		return Index == other.Index;
	}

	public override bool Equals(object? obj)
	{
		if (obj is ArmJoint other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return Index;
	}
}
