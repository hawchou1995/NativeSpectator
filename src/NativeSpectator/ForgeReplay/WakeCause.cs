namespace ForgeReplay;

internal enum WakeCause : byte
{
	Unknown,
	Sensed,
	Noise,
	Damage,
	Passed,
	Door,
	Explosion,
	Sentry
}
