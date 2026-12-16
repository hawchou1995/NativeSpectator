namespace ForgeReplay;

internal readonly record struct ShownModelRecord(ulong Key, byte Phase, int Name, byte Anchor, int Id, string Path, float X, float Y, float Z, float Qx, float Qy, float Qz, float Qw, float Sx, float Sy, float Sz, int Follows = -1);
