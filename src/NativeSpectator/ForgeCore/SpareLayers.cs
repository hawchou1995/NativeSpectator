using UnityEngine;

namespace ForgeCore;

internal static class SpareLayers
{
	internal static int Unseen()
	{
		int num = 0;
		foreach (Camera allCamera in Camera.allCameras)
		{
			num |= allCamera.cullingMask;
		}
		for (int num2 = 30; num2 >= 8; num2--)
		{
			if ((num & (1 << num2)) == 0 && string.IsNullOrEmpty(LayerMask.LayerToName(num2)))
			{
				return num2;
			}
		}
		return -1;
	}
}
