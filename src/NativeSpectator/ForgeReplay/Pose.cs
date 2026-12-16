namespace ForgeReplay;

internal struct Pose
{
	internal uint TimeMs;

	internal uint NextMs;

	internal float X;

	internal float Y;

	internal float Z;

	internal float Qx;

	internal float Qy;

	internal float Qz;

	internal float Qw;

	internal float NextX;

	internal float NextY;

	internal float NextZ;

	internal float NextQx;

	internal float NextQy;

	internal float NextQz;

	internal float NextQw;

	internal byte State;

	internal bool Present;

	internal bool HasNext;
}
