namespace ForgeCore;

public readonly record struct WarpResult(bool Accepted, bool Landed, float Distance, WarpRefusal Refusal);
