using UnityEngine;

namespace ForgeVisual;

public static class Decals
{
	public const int SharedCapacity = 128;

	private static DecalRing? _shared;

	public static DecalRing? Shared
	{
		get
		{
			if (_shared != null && _shared.Alive)
			{
				return _shared;
			}
			return _shared = SpritePool.CreateDecals(128);
		}
	}

	internal static void Prepare()
	{
		_ = Shared;
	}

	public static bool Stick(Vector3 from, Vector3 direction, float reach, out Vector3 point, out Vector3 normal)
	{
		if (direction.sqrMagnitude > 1E-08f && reach > 0f && Physics.Raycast(from, direction, out var hitInfo, reach, Scene.WorldMask, QueryTriggerInteraction.Ignore))
		{
			point = hitInfo.point;
			normal = hitInfo.normal;
			return true;
		}
		point = (normal = Vector3.zero);
		return false;
	}
}
