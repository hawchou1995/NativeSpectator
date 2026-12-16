using Player;

namespace ForgeCore;

public readonly record struct SentryCall(SentryGunInstance Sentry, SentryStep Step, PlayerAgent? Actor);
