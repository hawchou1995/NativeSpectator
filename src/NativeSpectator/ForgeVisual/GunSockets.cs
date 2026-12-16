using UnityEngine;

namespace ForgeVisual;

public sealed class GunSockets
{
	public Transform RightHand { get; set; }

	public Transform LeftHand { get; set; }

	public Transform? Muzzle { get; set; }

	public Transform? Sight { get; set; }

	public Transform? Magazine { get; set; }

	public Transform? ShellEject { get; set; }

	public Transform? Flashlight { get; set; }

	public static GunSockets FromChildren(Transform model, string muzzleName = "muzzle")
	{
		return new GunSockets
		{
			RightHand = Models.RequireSocket(model, "RightHand"),
			LeftHand = Models.Find(model, "LeftHand"),
			Muzzle = Models.RequireSocket(model, muzzleName),
			Sight = Models.RequireSocket(model, "SightLook"),
			Magazine = model.Find("Magazine")
		};
	}

	public static GunSockets Find(Transform model)
	{
		return new GunSockets
		{
			RightHand = Models.Find(model, "RightHand"),
			LeftHand = Models.Find(model, "LeftHand"),
			Muzzle = Models.Find(model, "muzzle"),
			Sight = Models.Find(model, "SightLook"),
			Magazine = Models.Find(model, "Magazine")
		};
	}
}
