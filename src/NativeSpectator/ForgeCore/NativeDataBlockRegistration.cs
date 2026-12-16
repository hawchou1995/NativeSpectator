namespace ForgeCore;

public readonly record struct NativeDataBlockRegistration(string Type, string Name, uint PersistentId, string Json, uint? SourceId = null);
