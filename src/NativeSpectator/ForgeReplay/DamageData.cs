using System;

namespace ForgeReplay;

internal sealed record DamageData(Func<ulong, GunDamage?> Gun, Func<ulong, EnemyLimbs?> Enemy, Func<uint, SwingDamage?> Swing, Func<uint, int?>? Booster = null, Func<ulong, ulong?>? SentryGun = null);
