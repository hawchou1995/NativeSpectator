using System;
using HawReplayFoundation;

namespace ForgeReplay;

internal sealed class SampleDecoder
{
	private const int MaxEntities = 4096;

	private readonly long[] _x = new long[4096];

	private readonly long[] _y = new long[4096];

	private readonly long[] _z = new long[4096];

	private readonly ulong[] _rot = new ulong[4096];

	private readonly bool[] _known = new bool[4096];

	private readonly byte[] _scratch = new byte[6];

	internal void Decode(byte[] body, int length, uint startMs, bool keyframe, Action<Record> visit)
	{
		if (keyframe)
		{
			Array.Clear(_known, 0, _known.Length);
		}
		if (body.Length != length)
		{
			body = body.AsSpan(0, length).ToArray();
		}
		int position = 0;
		uint num = startMs;
		while (position < length)
		{
			byte b = body[position++];
			num += checked((uint)Compact.ReadVar(body, ref position));
			if ((b == 1 || (uint)(b - 3) <= 1u) ? true : false)
			{
				ulong num2 = Compact.ReadVar(body, ref position);
				if (num2 >= 4096)
				{
					throw new FormatException("Entity " + num2 + " is out of range.");
				}
				int num3 = (int)num2;
				if (position >= length)
				{
					throw new FormatException("A sample is cut off.");
				}
				byte b2 = body[position++];
				if (((uint)b2 & (true ? 1u : 0u)) != 0)
				{
					if (b != 1)
					{
						throw new FormatException("An absolute sample of entity " + num3 + " leaves out its rotation.");
					}
					_x[num3] = Compact.ReadVarSigned(body, ref position);
					_y[num3] = Compact.ReadVarSigned(body, ref position);
					_z[num3] = Compact.ReadVarSigned(body, ref position);
					_known[num3] = true;
				}
				else
				{
					if (!_known[num3])
					{
						throw new FormatException("A difference sample for entity " + num3 + " has nothing to continue from.");
					}
					_x[num3] = Compact.ReadDelta(body, ref position, _x[num3]);
					_y[num3] = Compact.ReadDelta(body, ref position, _y[num3]);
					_z[num3] = Compact.ReadDelta(body, ref position, _z[num3]);
				}
				switch (b)
				{
				case 1:
					if (position + 6 > length)
					{
						throw new FormatException("A rotation runs past the end of the block.");
					}
					Buffer.BlockCopy(body, position, _scratch, 0, 6);
					position += 6;
					_rot[num3] = BlockRecord.Packed(_scratch);
					break;
				case 4:
				{
					ulong num4 = _rot[num3];
					ulong num5 = num4 & 3;
					for (int i = 0; i < 3; i++)
					{
						long num6 = BlockRecord.Field(num4, i) + Compact.ReadVarSigned(body, ref position);
						if ((num6 < 0 || num6 > 32767) ? true : false)
						{
							throw new FormatException("A turn of entity " + num3 + " leaves the rotation range.");
						}
						num5 |= (ulong)(num6 << 2 + 15 * i);
					}
					_rot[num3] = num5;
					break;
				}
				}
				BlockRecord.Unpack(_rot[num3], _scratch);
				int position2 = 0;
				Compact.ReadQuaternion(_scratch, ref position2, out var x, out var y, out var z, out var w);
				visit(new Record(RecordKind.Sample, num, num3, (float)_x[num3] * 0.01f, (float)_y[num3] * 0.01f, (float)_z[num3] * 0.01f, x, y, z, w, (byte)(b2 >> 1), 0, null));
			}
			else
			{
				if (b != 2)
				{
					throw new FormatException("Unknown record kind " + b + ".");
				}
				visit(ReadEvent(body, length, ref position, num));
			}
		}
	}

	internal static void Events(byte[] body, int length, uint startMs, Action<Record> visit)
	{
		Action<Record> visit2 = visit;
		EventSpans(body, length, startMs, delegate(int _, int _, Record record)
		{
			visit2(record);
		});
	}

	internal static void EventSpans(byte[] body, int length, uint startMs, Action<int, int, Record> visit)
	{
		if (body.Length != length)
		{
			body = body.AsSpan(0, length).ToArray();
		}
		int position = 0;
		uint num = startMs;
		while (position < length)
		{
			byte b = body[position++];
			num += checked((uint)Compact.ReadVar(body, ref position));
			if ((b == 1 || (uint)(b - 3) <= 1u) ? true : false)
			{
				Compact.ReadVar(body, ref position);
				if (position >= length)
				{
					throw new FormatException("A sample is cut off.");
				}
				position++;
				int num2 = ((b == 4) ? 6 : 3);
				for (int i = 0; i < num2; i++)
				{
					Compact.ReadVar(body, ref position);
				}
				if (b == 1)
				{
					position += 6;
				}
				if (position > length)
				{
					throw new FormatException("A rotation runs past the end of the block.");
				}
			}
			else
			{
				if (b != 2)
				{
					throw new FormatException("Unknown record kind " + b + ".");
				}
				ushort type = Compact.ReadUInt16(body, ref position);
				int arg = position;
				Record arg2 = ReadEventPayload(body, length, ref position, num, type);
				visit(arg, position, arg2);
			}
		}
	}

	private static Record ReadEvent(byte[] body, int length, ref int p, uint ms)
	{
		ushort type = Compact.ReadUInt16(body, ref p);
		return ReadEventPayload(body, length, ref p, ms, type);
	}

	private static Record ReadEventPayload(byte[] body, int length, ref int p, uint ms, ushort type)
	{
		ulong num = Compact.ReadVar(body, ref p);
		if (num > (ulong)(length - p))
		{
			throw new FormatException("An event payload runs past the end.");
		}
		byte[] array = new byte[num];
		Buffer.BlockCopy(body, p, array, 0, (int)num);
		p += (int)num;
		return new Record(RecordKind.Event, ms, -1, 0f, 0f, 0f, 0f, 0f, 0f, 1f, 0, type, array);
	}
}
