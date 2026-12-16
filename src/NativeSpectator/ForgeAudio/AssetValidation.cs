using System;
using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace ForgeAudio;

internal static class AssetValidation
{
	internal const int MaxFileBytes = 67108864;

	internal const long MaxDecodedBytes = 536870912L;

	internal const long MaxCompressedCache = 268435456L;

	internal static Result<OggInfo> Ogg(byte[] bytes, double maxSeconds = 3600.0)
	{
		if (bytes.Length > 67108864)
		{
			return Result<OggInfo>.Fail(AudioError.AssetLimit, "file exceeds 64 MiB.");
		}
		if (bytes.Length < 58 || bytes[0] != 79 || bytes[1] != 103 || bytes[2] != 103 || bytes[3] != 83 || bytes[4] != 0 || bytes[26] < 1)
		{
			return Result<OggInfo>.Fail(AudioError.UnsupportedCodec, "not an Ogg file (convert it with convert_audio.py).");
		}
		int num = 27 + bytes[26];
		if (num + 30 > bytes.Length || bytes[num] != 1 || Encoding.ASCII.GetString(bytes, num + 1, 6) != "vorbis")
		{
			return Result<OggInfo>.Fail(AudioError.UnsupportedCodec, "Ogg but its first stream is not Vorbis audio (Opus, or a video or picture stream; only Ogg Vorbis plays).");
		}
		byte b = bytes[num + 11];
		uint num2 = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(num + 12));
		bool flag = ((b < 1 || b > 2) ? true : false);
		bool flag2 = flag;
		if (!flag2)
		{
			bool flag3 = ((num2 < 8000 || num2 > 192000) ? true : false);
			flag2 = flag3;
		}
		if (flag2 || BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(num + 7)) != 0 || bytes[num + 29] != 1)
		{
			return Result<OggInfo>.Fail(AudioError.UnsupportedCodec, "expected mono or stereo Vorbis at 8 to 192 kHz.");
		}
		uint num3 = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(14));
		int num4 = 0;
		uint num5 = 0u;
		ulong num6 = 0uL;
		bool flag4 = false;
		while (num4 < bytes.Length)
		{
			if (flag4 || bytes.Length - num4 < 27 || bytes[num4] != 79 || bytes[num4 + 1] != 103 || bytes[num4 + 2] != 103 || bytes[num4 + 3] != 83 || bytes[num4 + 4] != 0 || BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(num4 + 14)) != num3 || BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(num4 + 18)) != num5++)
			{
				return Result<OggInfo>.Fail(AudioError.UnsupportedCodec, "invalid or chained Ogg pages (one Vorbis stream is required).");
			}
			byte b2 = bytes[num4 + 5];
			if ((num4 == 0 && b2 != 2 && b2 != 6) || (num4 != 0 && (b2 & 2u) != 0))
			{
				return Result<OggInfo>.Fail(AudioError.UnsupportedCodec, "invalid Ogg beginning-of-stream flag.");
			}
			byte b3 = bytes[num4 + 26];
			int num7 = num4 + 27 + b3;
			if (num7 > bytes.Length)
			{
				return Result<OggInfo>.Fail(AudioError.UnsupportedCodec, "truncated Ogg segment table.");
			}
			int num8 = 0;
			for (int i = 0; i < b3; i++)
			{
				num8 += bytes[num4 + 27 + i];
			}
			if (num8 > bytes.Length - num7 || (num4 == 0 && num8 < 30))
			{
				return Result<OggInfo>.Fail(AudioError.UnsupportedCodec, "truncated Ogg page.");
			}
			ulong num9 = BinaryPrimitives.ReadUInt64LittleEndian(bytes.AsSpan(num4 + 6));
			if (num9 != ulong.MaxValue)
			{
				if (num9 < num6)
				{
					return Result<OggInfo>.Fail(AudioError.UnsupportedCodec, "non-monotonic Vorbis sample positions.");
				}
				num6 = num9;
				if ((double)num6 > (double)num2 * Math.Min(maxSeconds, 3600.0) || num6 > 536870912uL / (ulong)b / 4)
				{
					return Result<OggInfo>.Fail(AudioError.AssetLimit, "longer than " + Math.Min(maxSeconds, 3600.0).ToString(CultureInfo.InvariantCulture) + " s or over " + 512L + " MiB of decoded audio.");
				}
			}
			flag4 = (b2 & 4) != 0;
			num4 = num7 + num8;
		}
		if (!flag4 || num6 == 0L)
		{
			return Result<OggInfo>.Fail(AudioError.UnsupportedCodec, "Ogg stream is truncated (no final page).");
		}
		return Result<OggInfo>.Ok(new OggInfo(b, (int)num2, (long)num6));
	}
}
