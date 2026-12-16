using SNetwork;
using UnityEngine;

namespace ForgeVisual;

public interface IPlayerLookProvider
{
	byte[]? Describe(SNet_Player player);

	ILookDress? Dress(byte[] description, Animator body);
}
