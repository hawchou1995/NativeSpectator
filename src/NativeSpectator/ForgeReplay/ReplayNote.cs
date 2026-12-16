namespace ForgeReplay;

public sealed record ReplayNote(uint TimeMs, string ModId, string Kind, string Payload, bool Mark);
