using Gear;
using UnityEngine;

namespace ForgeVisual;

public sealed class GunNodes
{
	public const string RightHandSocket = "RightHand";

	public const string LeftHandSocket = "LeftHand";

	public const string MuzzleSocket = "muzzle";

	public const string MagazineSocket = "Magazine";

	public const string SightSocket = "SightLook";

	public const string ShellEjectSocket = "ShellEject";

	public const string FlashlightSocket = "Flashlight";

	public Transform? RightHand { get; set; }

	public Transform? LeftHand { get; set; }

	public Transform? Muzzle { get; set; }

	public Transform? Magazine { get; set; }

	public Transform? ShellEject { get; set; }

	public Transform? Flashlight { get; set; }

	public Transform? Sight { get; set; }

	public static GunNodes Of(GearPartHolder? parts, ItemEquippable? weapon)
	{
		return new GunNodes
		{
			RightHand = First(parts?.m_aRightHand, weapon?.m_rightHandGripAlign),
			LeftHand = First(parts?.m_aLeftHand, weapon?.m_leftHandGripAlign),
			Muzzle = First(parts?.m_aMuzzle, weapon?.MuzzleAlign),
			Magazine = parts?.m_aMag,
			Sight = First(parts?.m_aSightLook, weapon?.SightLookAlign),
			ShellEject = First(parts?.m_aShellEject, weapon?.ShellEjectAlign),
			Flashlight = parts?.m_aFlashlight
		};
	}

	private static Transform? First(Transform? a, Transform? b)
	{
		if (!(a != null))
		{
			return b;
		}
		return a;
	}
}
