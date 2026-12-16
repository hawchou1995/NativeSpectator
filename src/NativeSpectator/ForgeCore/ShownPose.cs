namespace ForgeCore;

public readonly struct ShownPose
{
	public ShownPoseKind Kind { get; }

	public ShownAnchor Anchor { get; }

	public int Track { get; }

	public int Name { get; }

	public float Elapsed { get; }

	public bool Loop { get; }

	public float Weight { get; }

	public float FadeIn { get; }

	public float FadeOut { get; }

	public float[]? Joints { get; }

	internal ShownPose(ShownPoseKind kind, ShownAnchor anchor, int track, int name, float elapsed, bool loop, float weight, float fadeIn, float fadeOut, float[]? joints)
	{
		Kind = kind;
		Anchor = anchor;
		Track = track;
		Name = name;
		Elapsed = elapsed;
		Loop = loop;
		Weight = weight;
		FadeIn = fadeIn;
		FadeOut = fadeOut;
		Joints = joints;
	}
}
