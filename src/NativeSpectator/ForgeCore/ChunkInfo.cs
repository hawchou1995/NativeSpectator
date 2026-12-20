#if FORGECORE_EXTERNAL
namespace ForgeReplay.CompatChunks;
#else
namespace ForgeCore;
#endif

public readonly record struct ChunkInfo(ushort Type, uint StartMs, uint EndMs, long Offset, int RawLength);
