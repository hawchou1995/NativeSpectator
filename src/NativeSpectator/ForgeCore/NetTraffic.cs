namespace ForgeCore;

public readonly record struct NetTraffic(long Messages, long Bytes, long LossyMessages, long LossyBytes);
