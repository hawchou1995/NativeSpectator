namespace ForgeReplay;

internal readonly record struct TerminalText(uint TimeMs, ulong Terminal, string Text, bool Typed, string? Column = null);
