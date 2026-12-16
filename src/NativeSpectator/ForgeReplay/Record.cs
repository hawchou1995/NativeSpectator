namespace ForgeReplay;

internal readonly record struct Record(RecordKind Kind, uint TimeMs, int Entity, float X, float Y, float Z, float Qx, float Qy, float Qz, float Qw, byte State, ushort EventType, byte[]? Payload);
