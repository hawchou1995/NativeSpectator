namespace ForgeReplay;

internal readonly record struct HostWake(ushort Key, bool Propagated, bool Heard, int Detection, int Player, int Action, bool HasPropagator, ushort PropagatorKey, uint AgeMs);
