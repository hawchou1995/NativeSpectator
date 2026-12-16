using UnityEngine;

namespace ForgeCore;

public readonly struct ShownSound
{
	public int Name { get; }

	public ShownPlace Place { get; }

	public Vector3 At { get; }

	public int Variant { get; }

	public float Pitch { get; }

	public float Gain { get; }

	public bool Self { get; }

	public long Loop { get; }

	internal ShownSound(int name, ShownPlace place, Vector3 at, int variant, float pitch, float gain, bool self, long loop)
	{
		Name = name;
		Place = place;
		At = at;
		Variant = variant;
		Pitch = pitch;
		Gain = gain;
		Self = self;
		Loop = loop;
	}
}
