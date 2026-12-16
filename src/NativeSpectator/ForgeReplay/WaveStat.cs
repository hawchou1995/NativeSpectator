namespace ForgeReplay;

internal sealed class WaveStat
{
	internal uint StartMs;

	internal uint EndMs;

	internal ulong WaveId;

	internal ulong SettingsId;

	internal ulong PopulationId;

	internal bool Ended;

	internal int Spawned;

	internal int Killed;

	internal int Downs;

	internal float DamageTaken;
}
