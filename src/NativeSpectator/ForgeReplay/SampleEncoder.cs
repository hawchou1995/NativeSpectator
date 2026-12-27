using System;
using HawReplayFoundation;

namespace ForgeReplay;

internal sealed class SampleEncoder
{
	internal const float Step = 0.01f;

	private const int MaxEntities = 4096;

	private const int SampleMaxBytes = 46;

	private const int EventReserve = 8192;

	private readonly long[] _x = new long[4096];

	private readonly long[] _y = new long[4096];

	private readonly long[] _z = new long[4096];

	private readonly ulong[] _rot = new ulong[4096];

	private readonly byte[] _state = new byte[4096];

	private readonly bool[] _known = new bool[4096];

	private readonly byte[] _scratch = new byte[6];

	private byte[] _buffer = Array.Empty<byte>();

	private int _position;

	private uint _lastMs;

	internal int Length => _position;

	internal void Begin(byte[] buffer, uint startMs, bool keyframe)
	{
		_buffer = buffer;
		_position = 0;
		_lastMs = startMs;
		if (keyframe)
		{
			Array.Clear(_known, 0, _known.Length);
		}
	}

	internal bool Sample(uint timeMs, int entity, float x, float y, float z, float qx, float qy, float qz, float qw, byte state)
	{
		if ((uint)entity >= 4096u)
		{
			throw new ArgumentOutOfRangeException("entity");
		}
		if (state > 127)
		{
			throw new ArgumentOutOfRangeException("state", "The state shares a byte with the absolute flag: 0 to 127.");
		}
		long num = (long)MathF.Round(x / 0.01f);
		long num2 = (long)MathF.Round(y / 0.01f);
		long num3 = (long)MathF.Round(z / 0.01f);
		int position = 0;
		Compact.WriteQuaternion(_scratch, ref position, qx, qy, qz, qw);
		ulong num4 = BlockRecord.Packed(_scratch);
		ulong num5 = _rot[entity];
		bool flag = _known[entity];
		if (flag && Math.Abs(num - _x[entity]) <= 1 && Math.Abs(num2 - _y[entity]) <= 1 && Math.Abs(num3 - _z[entity]) <= 1 && state == _state[entity] && num4 == num5)
		{
			return true;
		}
		if (_buffer.Length - _position < 8238)
		{
			return false;
		}
		bool flag2 = !flag;
		byte b = (byte)(flag2 ? 1 : ((num4 == num5) ? 3 : (((num4 & 3) != (num5 & 3) || TurnBytes(num5, num4) >= 6) ? 1 : 4)));
		_buffer[_position++] = b;
		Compact.WriteVar(_buffer, ref _position, timeMs - _lastMs);
		Compact.WriteVar(_buffer, ref _position, (ulong)entity);
		_buffer[_position++] = (byte)((flag2 ? 1u : 0u) | (uint)(state << 1));
		if (flag2)
		{
			Compact.WriteVarSigned(_buffer, ref _position, num);
			Compact.WriteVarSigned(_buffer, ref _position, num2);
			Compact.WriteVarSigned(_buffer, ref _position, num3);
		}
		else
		{
			Compact.WriteDelta(_buffer, ref _position, _x[entity], num);
			Compact.WriteDelta(_buffer, ref _position, _y[entity], num2);
			Compact.WriteDelta(_buffer, ref _position, _z[entity], num3);
		}
		switch (b)
		{
		case 1:
		{
			for (int j = 0; j < 6; j++)
			{
				_buffer[_position++] = _scratch[j];
			}
			break;
		}
		case 4:
		{
			for (int i = 0; i < 3; i++)
			{
				Compact.WriteVarSigned(_buffer, ref _position, BlockRecord.Field(num4, i) - BlockRecord.Field(num5, i));
			}
			break;
		}
		}
		_x[entity] = num;
		_y[entity] = num2;
		_z[entity] = num3;
		_state[entity] = state;
		_known[entity] = true;
		_rot[entity] = num4;
		_lastMs = timeMs;
		return true;
	}

	private static int TurnBytes(ulong from, ulong to)
	{
		int num = 0;
		for (int i = 0; i < 3; i++)
		{
			ulong num2 = Compact.ZigZag(BlockRecord.Field(to, i) - BlockRecord.Field(from, i));
			num += ((num2 < 128) ? 1 : ((num2 < 16384) ? 2 : 3));
		}
		return num;
	}

	internal bool Event(uint timeMs, ushort type, ReadOnlySpan<byte> payload)
	{
		if (_buffer.Length - _position < 14 + payload.Length)
		{
			return false;
		}
		_buffer[_position++] = 2;
		Compact.WriteVar(_buffer, ref _position, timeMs - _lastMs);
		Compact.WriteUInt16(_buffer, ref _position, type);
		Compact.WriteVar(_buffer, ref _position, (ulong)payload.Length);
		payload.CopyTo(new Span<byte>(_buffer, _position, payload.Length));
		_position += payload.Length;
		_lastMs = timeMs;
		return true;
	}

	internal void Forget(int entity)
	{
		if ((uint)entity < 4096u)
		{
			_known[entity] = false;
		}
	}
}
