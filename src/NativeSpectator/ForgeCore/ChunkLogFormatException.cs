using System;

#if FORGECORE_EXTERNAL
namespace ForgeReplay.CompatChunks;
#else
namespace ForgeCore;
#endif

public sealed class ChunkLogFormatException : Exception
{
	public uint? FoundVersion { get; }

	public ChunkLogFormatException(string message)
		: base(message)
	{
	}

	internal ChunkLogFormatException(string message, uint foundVersion)
		: this(message)
	{
		FoundVersion = foundVersion;
	}
}
