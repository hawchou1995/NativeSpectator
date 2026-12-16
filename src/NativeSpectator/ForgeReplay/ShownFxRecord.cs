namespace ForgeReplay;

internal readonly record struct ShownFxRecord(byte Kind, int Name, ulong Key, float Ax, float Ay, float Az, float Bx, float By, float Bz, float Size, uint Colour, bool Head, float Seconds, float Fade);
