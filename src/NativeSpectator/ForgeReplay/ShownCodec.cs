using System;
using System.Numerics;

namespace ForgeReplay;

internal static class ShownCodec
{
	internal const int StateBytes = 2000;

	internal const uint White = uint.MaxValue;

	internal const byte Play = 0;

	internal const byte Line = 1;

	internal const byte Hold = 2;

	internal const byte HeldLine = 3;

	internal const byte Release = 4;

	internal const byte Beam = 5;

	internal const byte Trail = 6;

	internal const byte Decal = 7;

	internal const byte ModelPresent = 0;

	internal const byte ModelHidden = 1;

	internal const byte ModelEnded = 2;

	internal const byte WorldRoot = 3;

	internal static PayloadWriter Write(PayloadWriter w, in TrackedRecord t)
	{
		return w.U((ulong)t.Name).U((ulong)(t.Shown ? 1 : 0)).Pos(t.X, t.Y, t.Z)
			.S((long)MathF.Round(t.Qx * 10000f))
			.S((long)MathF.Round(t.Qy * 10000f))
			.S((long)MathF.Round(t.Qz * 10000f))
			.S((long)MathF.Round(t.Qw * 10000f))
			.S((long)MathF.Round(t.Sx * 1000f))
			.S((long)MathF.Round(t.Sy * 1000f))
			.S((long)MathF.Round(t.Sz * 1000f));
	}

	internal static TrackedRecord ReadTracked(PayloadReader r)
	{
		int name = (int)r.U();
		bool shown = r.U() == 1;
		var (x, y, z) = r.Pos();
		return new TrackedRecord(name, shown, x, y, z, (float)r.S() / 10000f, (float)r.S() / 10000f, (float)r.S() / 10000f, (float)r.S() / 10000f, (float)r.S() / 1000f, (float)r.S() / 1000f, (float)r.S() / 1000f);
	}

	internal static PayloadWriter Write(PayloadWriter w, in TrackedStateRecord s)
	{
		if (s.Value != null)
		{
			return w.U((ulong)s.Name).U(1uL).Text(s.Value, 2000);
		}
		return w.U((ulong)s.Name).U(0uL);
	}

	internal static TrackedStateRecord ReadTrackedState(PayloadReader r)
	{
		return new TrackedStateRecord((int)r.U(), (r.U() == 1) ? r.Text() : null);
	}

	private static bool DirectionB(byte kind)
	{
		if (kind == 0 || kind == 2 || kind == 7)
		{
			return true;
		}
		return false;
	}

	private static bool PointB(byte kind)
	{
		switch (kind)
		{
		case 1:
		case 3:
		case 5:
			return true;
		default:
			return false;
		}
	}

	internal static PayloadWriter Name(PayloadWriter w, int id, string text, int maxBytes = 200)
	{
		return w.U((ulong)id).Text(text, maxBytes);
	}

	internal static (int Id, string Text) ReadName(PayloadReader r)
	{
		return (Id: (int)r.U(), Text: r.Text());
	}

	internal static PayloadWriter Write(PayloadWriter w, in ShownPoseRecord p)
	{
		w.U(p.Anchor).U((uint)p.Id).U((uint)p.Track);
		if (p.Stopped)
		{
			return w.U(2uL).U((ulong)Math.Max(0L, (long)MathF.Round(p.StopFade * 1000f)));
		}
		ulong value = (ulong)(p.Loop ? 1 : 0) | (ulong)((p.Weights != null) ? 2 : 0);
		w.U(0uL).U((ulong)p.Name).S(p.StartMs)
			.U(value)
			.U((ulong)Math.Round(p.Weight * 100f))
			.U((ulong)Math.Round(p.FadeIn * 100f))
			.U((ulong)Math.Round(p.FadeOut * 100f))
			.U(p.Joints);
		if (p.Weights != null)
		{
			byte[] weights = p.Weights;
			foreach (byte b in weights)
			{
				w.U(b);
			}
		}
		return w;
	}

	internal static PoseTrackId ReadPoseIdentity(PayloadReader r)
	{
		byte b = checked((byte)r.U());
		if ((uint)(b - 1) > 1u)
		{
			throw new FormatException("Unknown pose anchor " + b + ".");
		}
		return checked(new PoseTrackId(b, (int)r.U(), (int)r.U()));
	}

	internal static ShownPoseRecord ReadPose(PayloadReader r)
	{
		ReadPoseIdentity(r).Deconstruct(out var Anchor, out var Id, out var Track);
		byte anchor = Anchor;
		int id = Id;
		int track = Track;
		ulong num = r.U();
		switch (num)
		{
		case 2uL:
			return new ShownPoseRecord(Stopped: true, anchor, id, track, 0, 0L, Loop: false, 0f, 0f, 0f, 0uL, null, (float)r.U() / 1000f);
		default:
			throw new FormatException("Unknown pose phase " + num + ".");
		case 0uL:
		{
			int name = (int)r.U();
			long startMs = r.S();
			ulong num2 = r.U();
			float weight = (float)r.U() / 100f;
			float fadeIn = (float)r.U() / 100f;
			float fadeOut = (float)r.U() / 100f;
			ulong num3 = r.U();
			byte[] array = null;
			if ((num2 & 2) != 0L)
			{
				array = new byte[BitOperations.PopCount(num3)];
				for (int i = 0; i < array.Length; i++)
				{
					array[i] = (byte)r.U();
				}
			}
			return new ShownPoseRecord(Stopped: false, anchor, id, track, name, startMs, (num2 & 1) != 0, weight, fadeIn, fadeOut, num3, array, 0f);
		}
		}
	}

	internal static ulong ModelKey(ulong id, bool hidden)
	{
		return (id << 1) | (hidden ? 1UL : 0UL);
	}

	internal static PayloadWriter Write(PayloadWriter w, in ShownModelRecord m)
	{
		w.U(m.Key).U(m.Phase);
		if (m.Phase == 2)
		{
			return w;
		}
		if (m.Phase == 0)
		{
			w.U((ulong)m.Name);
		}
		w.U(m.Anchor).U((ulong)m.Id).Text(m.Path);
		if (m.Phase == 1 && m.Anchor != 3)
		{
			return w;
		}
		w.Pos(m.X, m.Y, m.Z);
		if (m.Phase == 0)
		{
			w.S((long)MathF.Round(m.Qx * 10000f)).S((long)MathF.Round(m.Qy * 10000f)).S((long)MathF.Round(m.Qz * 10000f))
				.S((long)MathF.Round(m.Qw * 10000f))
				.S((long)MathF.Round(m.Sx * 1000f))
				.S((long)MathF.Round(m.Sy * 1000f))
				.S((long)MathF.Round(m.Sz * 1000f))
				.U((m.Follows < 0) ? 0 : ((ulong)m.Follows + 1uL));
		}
		return w;
	}

	internal static ShownModelRecord EndedModel(ulong key)
	{
		return new ShownModelRecord(key, 2, 0, 0, 0, "", 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 1f);
	}

	internal static ShownModelRecord ReadModel(PayloadReader r)
	{
		ulong key = r.U();
		byte b = (byte)r.U();
		int num;
		switch (b)
		{
		case 2:
			return EndedModel(key);
		default:
			num = 0;
			break;
		case 0:
			num = (int)r.U();
			break;
		}
		int name = num;
		byte b2 = (byte)r.U();
		int id = (int)r.U();
		string path = r.Text();
		if (b == 1 && b2 != 3)
		{
			return new ShownModelRecord(key, b, 0, b2, id, path, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f, 1f);
		}
		var (x, y, z) = r.Pos();
		if (b == 1)
		{
			return new ShownModelRecord(key, b, 0, b2, id, path, x, y, z, 0f, 0f, 0f, 1f, 1f, 1f, 1f);
		}
		return new ShownModelRecord(key, b, name, b2, id, path, x, y, z, (float)r.S() / 10000f, (float)r.S() / 10000f, (float)r.S() / 10000f, (float)r.S() / 10000f, (float)r.S() / 1000f, (float)r.S() / 1000f, (float)r.S() / 1000f, (int)r.U() - 1);
	}

	internal static PayloadWriter Write(PayloadWriter w, in ShownFxRecord e)
	{
		if (e.Kind == 4)
		{
			return w.U(e.Key).U(4uL);
		}
		ulong num = 0uL;
		if (!float.IsNaN(e.Size))
		{
			num |= 1;
		}
		if (e.Colour != uint.MaxValue)
		{
			num |= 2;
		}
		if (!e.Head)
		{
			num |= 4;
		}
		if (e.Seconds != 0f)
		{
			num |= 8;
		}
		if (e.Fade != 0f)
		{
			num |= 0x10;
		}
		w.U(e.Key).U(e.Kind).U((ulong)e.Name)
			.U(num)
			.Pos(e.Ax, e.Ay, e.Az);
		if (DirectionB(e.Kind))
		{
			w.Pos(e.Bx * 10f, e.By * 10f, e.Bz * 10f);
		}
		else if (PointB(e.Kind))
		{
			w.Pos(e.Bx, e.By, e.Bz);
		}
		if ((num & 1) != 0L)
		{
			w.S((long)MathF.Round(e.Size * 1000f));
		}
		if ((num & 2) != 0L)
		{
			w.U(e.Colour);
		}
		if ((num & 8) != 0L)
		{
			w.U((ulong)Math.Max(0L, (long)MathF.Round(e.Seconds * 100f)));
		}
		if ((num & 0x10) != 0L)
		{
			w.U((ulong)Math.Max(0L, (long)MathF.Round(e.Fade * 100f)));
		}
		return w;
	}

	internal static ShownFxRecord ReadFx(PayloadReader r)
	{
		ulong key = r.U();
		byte b = (byte)r.U();
		if (b == 4)
		{
			return new ShownFxRecord(4, 0, key, 0f, 0f, 0f, 0f, 0f, 0f, float.NaN, uint.MaxValue, Head: true, 0f, 0f);
		}
		int name = (int)r.U();
		ulong num = r.U();
		(float X, float Y, float Z) tuple = r.Pos();
		float item = tuple.X;
		float item2 = tuple.Y;
		float item3 = tuple.Z;
		float bx = 0f;
		float by = 0f;
		float bz = 0f;
		if (DirectionB(b))
		{
			(float X, float Y, float Z) tuple2 = r.Pos();
			float item4 = tuple2.X;
			float item5 = tuple2.Y;
			float item6 = tuple2.Z;
			bx = item4 / 10f;
			by = item5 / 10f;
			bz = item6 / 10f;
		}
		else if (PointB(b))
		{
			(bx, by, bz) = r.Pos();
		}
		float size = (((num & 1) != 0L) ? ((float)r.S() / 1000f) : float.NaN);
		uint colour = (uint)(((num & 2) != 0L) ? r.U() : uint.MaxValue);
		float seconds = (((num & 8) != 0L) ? ((float)r.U() / 100f) : 0f);
		float fade = (((num & 0x10) != 0L) ? ((float)r.U() / 100f) : 0f);
		return new ShownFxRecord(b, name, key, item, item2, item3, bx, by, bz, size, colour, (num & 4) == 0, seconds, fade);
	}

	internal static PayloadWriter Write(PayloadWriter w, in ShownSoundRecord s)
	{
		if (s.Name != 0)
		{
			return w.U(s.Loop).U((ulong)s.Name).U((ulong)s.Place | (s.Self ? 4UL : 0UL))
				.Pos(s.X, s.Y, s.Z)
				.U((ulong)Math.Max(0, s.Variant))
				.U((ulong)Math.Max(0L, (long)MathF.Round(s.Pitch * 1000f)))
				.U((ulong)Math.Max(0L, (long)MathF.Round(s.Gain * 100f)));
		}
		return w.U(s.Loop).U(0uL);
	}

	internal static ShownSoundRecord ReadSound(PayloadReader r)
	{
		ulong loop = r.U();
		int num = (int)r.U();
		if (num == 0)
		{
			return new ShownSoundRecord(0, 0, Self: false, 0f, 0f, 0f, 0, 0f, 0f, loop);
		}
		ulong num2 = r.U();
		(float X, float Y, float Z) tuple = r.Pos();
		float item = tuple.X;
		float item2 = tuple.Y;
		float item3 = tuple.Z;
		int variant = (int)r.U();
		float pitch = (float)r.U() / 1000f;
		float gain = (float)r.U() / 100f;
		return new ShownSoundRecord(num, (byte)(num2 & 3), (num2 & 4) != 0, item, item2, item3, variant, pitch, gain, loop);
	}
}
