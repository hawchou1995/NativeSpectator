using System;
using System.IO;
using ForgeCore;
#if FORGECORE_EXTERNAL
using ChunkInfo = ForgeReplay.CompatChunks.ChunkInfo;
using ChunkLog = ForgeReplay.CompatChunks.ChunkLog;
using ChunkLogFormatException = ForgeReplay.CompatChunks.ChunkLogFormatException;
#endif

namespace ForgeReplay;

// Kept apart from Steam initialization so a live file can be tested offline.
internal static partial class SpectatorLobby
{
	private static bool Ready(string path)
	{
		try
		{
			using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
			if (stream.Length < 32)
				return false;

			// A header alone is not enough to start a drop. The file is still growing.
			foreach (ChunkInfo chunk in ChunkLog.Open(stream, 13u).Chunks)
			{
				if (chunk.Type is 1 or 2 && chunk.EndMs != 0)
					return true;
			}
		}
		catch (Exception ex) when (ex is IOException or ChunkLogFormatException)
		{
			// Tick retries while the connection is alive.
		}
		return false;
	}
}
