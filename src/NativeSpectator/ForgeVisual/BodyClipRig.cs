using System.Collections.Generic;
using UnityEngine;

namespace ForgeVisual;

public sealed class BodyClipRig
{
	public Transform Root { get; }

	public GameObject Animated { get; }

	public IReadOnlyList<Transform> Bones { get; }

	private BodyClipRig(Transform root, GameObject animated, Transform[] bones)
	{
		Root = root;
		Animated = animated;
		Bones = bones;
	}

	public Transform? Bone(string name)
	{
		for (int i = 0; i < Bones.Count; i++)
		{
			if (Bones[i].name == name)
			{
				return Bones[i];
			}
		}
		return null;
	}

	internal static BodyClipRig? Create(Transform root, GameObject animated, string rootBone, string label)
	{
		Transform transform = Models.Find(animated.transform, rootBone);
		if (transform == null)
		{
			Plugin.Logger.ErrorOnce("visual-body-clip-rig-has-no-bone", "ForgeVisual body clip rig " + label + " has no bone " + rootBone + "; it plays nothing.");
			return null;
		}
		List<Transform> list = new List<Transform> { transform };
		foreach (Transform componentsInChild in transform.GetComponentsInChildren<Transform>(includeInactive: true))
		{
			if (componentsInChild != transform)
			{
				list.Add(componentsInChild);
			}
		}
		return new BodyClipRig(root, animated, list.ToArray());
	}
}
