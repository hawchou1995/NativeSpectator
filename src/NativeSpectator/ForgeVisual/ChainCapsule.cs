using UnityEngine;

namespace ForgeVisual;

public readonly struct ChainCapsule
{
	public Transform Bone { get; }

	public Vector3 A { get; }

	public Vector3 B { get; }

	public float Radius { get; }

	public ChainCapsule(Transform bone, Vector3 a, Vector3 b, float radius)
	{
		Bone = bone;
		A = a;
		B = b;
		Radius = radius;
	}
}
