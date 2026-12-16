namespace ForgeReplay;

internal readonly record struct WakeLine(uint TimeMs, int Entity, ulong EnemyDataId, int Waker, WakeCause Cause, int Action, int Chain);
