namespace ForgeCore;

public readonly record struct StoreRead<T>(StoreStatus Status, T? Value, string Detail);
