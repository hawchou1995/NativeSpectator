using System;
using System.Text;
using HawReplayFoundation;

namespace ForgeReplay;

internal sealed class PayloadReader
{
	private byte[] _bytes;

	private int _at;

	private int _length;

	[ThreadStatic]
	private static PayloadReader? _over;

	internal bool AtEnd => _at >= _length;

	internal PayloadReader(byte[] bytes)
	{
		_bytes = bytes;
		_length = bytes.Length;
	}

	internal static PayloadReader Over(byte[] bytes)
	{
		return (_over ?? (_over = new PayloadReader(bytes))).On(bytes);
	}

	internal PayloadReader On(byte[] bytes)
	{
		_bytes = bytes;
		_length = bytes.Length;
		_at = 0;
		return this;
	}

	internal PayloadReader()
		: this(new byte[8192])
	{
		_length = 0;
	}

	internal PayloadReader Load(ReadOnlySpan<byte> payload)
	{
		payload.CopyTo(_bytes);
		_length = payload.Length;
		_at = 0;
		return this;
	}

	internal ulong U()
	{
		ulong result = Compact.ReadVar(_bytes, ref _at);
		Within();
		return result;
	}

	internal long S()
	{
		long result = Compact.ReadVarSigned(_bytes, ref _at);
		Within();
		return result;
	}

	internal int Count()
	{
		ulong num = U();
		if (num > (ulong)(_length - _at))
		{
			throw new FormatException("A count is larger than the rest of the payload.");
		}
		return (int)num;
	}

	private void Within()
	{
		if (_at > _length)
		{
			throw new FormatException("A value runs past the end of the payload.");
		}
	}

	internal (float X, float Y, float Z) Pos()
	{
		return (X: (float)S() / 100f, Y: (float)S() / 100f, Z: (float)S() / 100f);
	}

	internal string Text()
	{
		ulong num = U();
		if (num > (ulong)(_length - _at))
		{
			throw new FormatException("A text runs past the end of the payload.");
		}
		string @string = Encoding.UTF8.GetString(_bytes, _at, (int)num);
		_at += (int)num;
		return @string;
	}
}
