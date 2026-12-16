using System;

namespace ForgeVisual;

public static class PoseFingers
{
	public const int PerHand = 15;

	public const int Count = 30;

	public static PoseLink[] Links(int first, int leftHand, int rightHand, Func<BodyBone, string>? modelName = null)
	{
		PoseLink[] array = new PoseLink[30];
		for (int i = 0; i < 30; i++)
		{
			BodyBone bodyBone = (BodyBone)(24 + i);
			int num = ((i < 15) ? leftHand : rightHand);
			array[i] = new PoseLink((modelName != null) ? modelName(bodyBone) : bodyBone.ToString(), bodyBone, -1, (i % 3 == 0) ? num : (first + i - 1), null, null, null, optional: true);
		}
		return array;
	}
}
