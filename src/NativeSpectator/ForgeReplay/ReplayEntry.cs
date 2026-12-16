using System;

namespace ForgeReplay;

internal sealed record ReplayEntry(string Path, bool Starred, DateTime Start, string Level, uint DurationMs, Outcome Outcome, bool Complete, ReplayHeader? Header, string? Refusal, RunSummary? Summary = null, string? ConversionError = null, bool Converting = false);
