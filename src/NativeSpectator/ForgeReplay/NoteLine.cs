namespace ForgeReplay;

internal readonly record struct NoteLine(uint TimeMs, string ModId, string Kind, string Payload, bool Mark);
