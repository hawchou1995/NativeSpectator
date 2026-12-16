namespace ForgeReplay;

internal readonly record struct TimerShown(bool Active, int Seconds, bool Blinking, string Title);
