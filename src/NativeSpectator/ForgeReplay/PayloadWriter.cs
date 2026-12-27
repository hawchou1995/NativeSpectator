using System;
using System.Text;
using HawReplayFoundation;

namespace ForgeReplay;

internal sealed class PayloadWriter
{
	internal const int Capacity = 8192;

	private readonly byte[] _buffer = new byte[8192];

	private int _length;

	internal ReadOnlySpan<byte> Span => new ReadOnlySpan<byte>(_buffer, 0, _length);

	internal PayloadWriter Reset()
	{
		_length = 0;
		return this;
	}

	internal PayloadWriter U(ulong value)
	{
		if (8192 - _length >= 10)
		{
			Compact.WriteVar(_buffer, ref _length, value);
		}
		return this;
	}

	internal PayloadWriter S(long value)
	{
		if (8192 - _length >= 10)
		{
			Compact.WriteVarSigned(_buffer, ref _length, value);
		}
		return this;
	}

	internal PayloadWriter Pos(float x, float y, float z)
	{
		return S((long)MathF.Round(x * 100f)).S((long)MathF.Round(y * 100f)).S((long)MathF.Round(z * 100f));
	}

	internal PayloadWriter Text(string? text, int maxBytes = 200)
	{
		if (text == null)
		{
			text = "";
		}
		if (8192 - _length < 10)
		{
			return this;
		}
		int num = Math.Min(maxBytes, 8192 - _length - 10);
		int num2 = Encoding.UTF8.GetByteCount(text);
		if (num2 > num)
		{
			int i = 0;
			int num3 = 0;
			int num4;
			for (; i < text.Length; i += num4)
			{
				num4 = ((!char.IsHighSurrogate(text[i]) || i + 1 >= text.Length) ? 1 : 2);
				int byteCount = Encoding.UTF8.GetByteCount(text.AsSpan(i, num4));
				if (num3 + byteCount > num)
				{
					break;
				}
				num3 += byteCount;
			}
			text = text.Substring(0, i);
			num2 = num3;
		}
		U((ulong)num2);
		_length += Encoding.UTF8.GetBytes(text, 0, text.Length, _buffer, _length);
		return this;
	}
}
