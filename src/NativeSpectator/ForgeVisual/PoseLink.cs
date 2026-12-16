using System;

namespace ForgeVisual;

public readonly struct PoseLink
{
	public string Model { get; }

	public BodyBone Body { get; }

	public BodyBone? BodyAlt { get; }

	public int Toward { get; }

	public int From { get; }

	public BodyBone? TowardBody { get; }

	public BodyBone? TowardBodyAlt { get; }

	public bool Optional { get; }

	public PoseLink(string model, BodyBone body, int toward = -1, int from = -1, BodyBone? bodyAlt = null, BodyBone? towardBody = null, BodyBone? towardBodyAlt = null, bool optional = false)
	{
		Optional = optional;
		Model = model ?? throw new ArgumentNullException("model");
		Body = body;
		Toward = toward;
		From = from;
		BodyAlt = bodyAlt;
		TowardBody = towardBody;
		TowardBodyAlt = towardBodyAlt;
	}
}
