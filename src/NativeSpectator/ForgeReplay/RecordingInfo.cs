namespace ForgeReplay;

public sealed record RecordingInfo(string Path, string RundownName, string LevelCode, Outcome Outcome, uint DurationMs, bool Complete, bool Starred);
