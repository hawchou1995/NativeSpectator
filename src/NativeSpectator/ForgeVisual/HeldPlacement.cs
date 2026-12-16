using System.Numerics;

namespace ForgeVisual;

internal static class HeldPlacement
{
	internal static Vector3 Position(Quaternion turn, Vector3 source, Vector3 bodyHand, Vector3 modelHand, float scale)
	{
		return modelHand + BodyMath.Rotate(turn, source - bodyHand) * scale;
	}
}
