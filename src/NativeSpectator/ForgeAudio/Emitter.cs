using UnityEngine;

namespace ForgeAudio;

internal sealed class Emitter
{
	private sealed class TwoD
	{
		public override string ToString()
		{
			return "2D (shared by every 2D sound)";
		}
	}

	internal static readonly object TwoDKey = new TwoD();

	internal readonly EmitterKind Kind;

	internal readonly object? Key;

	internal readonly Vector3 Position;

	internal readonly Transform? Target;

	internal int Dimension;

	internal readonly bool FixedDimension;

	internal Emitter(EmitterKind kind, object? key, Vector3 position, Transform? target, int dimension, bool fixedDimension)
	{
		Kind = kind;
		Key = key;
		Position = position;
		Target = target;
		Dimension = dimension;
		FixedDimension = fixedDimension;
	}
}
