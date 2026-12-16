using System;

namespace ForgeVisual;

public readonly struct JointPlayback
{
	public float FadeIn { get; }

	public float FadeOut { get; }

	public float Start { get; }

	public bool Loop { get; }

	public JointMask? Mask { get; }

	public float Weight { get; }

	public JointPlayback(float start, bool loop = false, JointMask? mask = null, float weight = 1f, float fadeIn = 0f, float fadeOut = 0f)
	{
		if (!(weight >= 0f) || !(weight <= 1f))
		{
			throw new ArgumentOutOfRangeException("weight", "A track weight is from 0 to 1.");
		}
		Start = start;
		Loop = loop;
		Mask = mask;
		Weight = weight;
		FadeIn = fadeIn;
		FadeOut = fadeOut;
	}
}
