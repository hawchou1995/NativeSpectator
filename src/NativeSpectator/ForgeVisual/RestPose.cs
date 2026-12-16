using System.Numerics;

namespace ForgeVisual;

internal readonly struct RestPose
{
	internal Vector3 Position { get; }

	internal Quaternion Rotation { get; }

	internal float Scale { get; }

	internal RestPose(Vector3 position, Quaternion rotation, float scale = 1f)
	{
		Position = position;
		Rotation = rotation;
		Scale = scale;
	}
}
