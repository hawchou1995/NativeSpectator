using System;

namespace ForgeVisual;

public readonly struct FingerBend
{
	private readonly float[]? _joints;

	private readonly float[]? _splay;

	public float Thumb { get; }

	public float Index { get; }

	public float Middle { get; }

	public float Ring { get; }

	public float Pinky { get; }

	public float Spread { get; }

	public float Oppose { get; }

	public bool ByJoint => _joints != null;

	public float this[int finger] => finger switch
	{
		0 => Thumb,
		1 => Index,
		2 => Middle,
		3 => Ring,
		4 => Pinky,
		_ => throw new ArgumentOutOfRangeException("finger"),
	};

	public FingerBend(float thumb, float index, float middle, float ring, float pinky, float spread = 0f, float oppose = 0f)
	{
		_splay = null;
		Thumb = Check(thumb);
		Index = Check(index);
		Middle = Check(middle);
		Ring = Check(ring);
		Pinky = Check(pinky);
		Spread = Check(spread);
		Oppose = Check(oppose);
		_joints = null;
	}

	public static FingerBend ByJoints(ReadOnlySpan<float> joints, float spread = 0f, float oppose = 0f, ReadOnlySpan<float> splay = default(ReadOnlySpan<float>))
	{
		if (joints.Length != 15)
		{
			throw new ArgumentException("The 15 joints of a hand, thumb to pinky, knuckle first.", "joints");
		}
		int length = splay.Length;
		if ((length != 0 && length != 4) || 1 == 0)
		{
			throw new ArgumentException("The four fingers' sideways turns, index to pinky.", "splay");
		}
		float[] array = new float[15];
		for (int i = 0; i < 15; i++)
		{
			array[i] = Check(joints[i]);
		}
		ReadOnlySpan<float> readOnlySpan = splay;
		for (length = 0; length < readOnlySpan.Length; length++)
		{
			float num = readOnlySpan[length];
			if (!(num >= -1f) || !(num <= 1f))
			{
				throw new ArgumentOutOfRangeException("splay", "A finger's sideways turn is from -1 to 1.");
			}
		}
		return new FingerBend(array, spread, oppose, (splay.Length == 0) ? null : splay.ToArray());
	}

	private FingerBend(float[] joints, float spread, float oppose, float[]? splay)
	{
		_joints = joints;
		_splay = splay;
		Spread = Check(spread);
		Oppose = Check(oppose);
		Thumb = Mean(joints, 0);
		Index = Mean(joints, 1);
		Middle = Mean(joints, 2);
		Ring = Mean(joints, 3);
		Pinky = Mean(joints, 4);
	}

	public float Splay(int finger)
	{
		if (_splay == null || finger < 1 || finger > 4)
		{
			return 0f;
		}
		return _splay[finger - 1];
	}

	public float Joint(int finger, int joint)
	{
		if (_joints == null)
		{
			return ClipFingers.Whole(finger, joint) * this[finger] / ClipFingers.Range(finger, joint);
		}
		return _joints[finger * 3 + joint];
	}

	public static FingerBend Lerp(in FingerBend a, in FingerBend b, float s)
	{
		if (!a.ByJoint && !b.ByJoint)
		{
			return new FingerBend(a.Thumb + (b.Thumb - a.Thumb) * s, a.Index + (b.Index - a.Index) * s, a.Middle + (b.Middle - a.Middle) * s, a.Ring + (b.Ring - a.Ring) * s, a.Pinky + (b.Pinky - a.Pinky) * s, a.Spread + (b.Spread - a.Spread) * s, a.Oppose + (b.Oppose - a.Oppose) * s);
		}
		float[] array = new float[15];
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 3; j++)
			{
				array[i * 3 + j] = Math.Clamp(a.Joint(i, j) + (b.Joint(i, j) - a.Joint(i, j)) * s, 0f, 1f);
			}
		}
		float[] array2 = null;
		if (a._splay != null || b._splay != null)
		{
			array2 = new float[4];
			for (int k = 1; k <= 4; k++)
			{
				array2[k - 1] = a.Splay(k) + (b.Splay(k) - a.Splay(k)) * s;
			}
		}
		return new FingerBend(array, a.Spread + (b.Spread - a.Spread) * s, a.Oppose + (b.Oppose - a.Oppose) * s, array2);
	}

	private static float Mean(float[] joints, int finger)
	{
		return (joints[finger * 3] + joints[finger * 3 + 1] + joints[finger * 3 + 2]) / 3f;
	}

	private static float Check(float bend)
	{
		if (!(bend >= 0f) || !(bend <= 1f))
		{
			throw new ArgumentOutOfRangeException("bend", "A finger bend is from 0 to 1.");
		}
		return bend;
	}
}
