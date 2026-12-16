using SNetwork;
using UnityEngine;

namespace ForgeUI;

public readonly struct Resupply
{
	internal bool GiverIsLocal { get; }

	internal string GiverName { get; }

	internal Color GiverColour { get; }

	public ResupplyKind Kind { get; }

	public float Amount { get; }

	public SNet_Player? Giver { get; }

	public float At { get; }

	internal Resupply(ResupplyKind kind, float amount, SNet_Player? giver, float at)
	{
		Kind = kind;
		Amount = amount;
		Giver = giver;
		At = at;
		GiverIsLocal = giver != null && giver.IsLocal;
		GiverName = ((giver != null) ? (giver.NickName ?? "") : "");
		GiverColour = ((giver != null) ? UIKit.PlayerColour(giver.PlayerSlotIndex()) : default(Color));
	}
}
