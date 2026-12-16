namespace ForgeReplay;

internal sealed class EnemyTypeStat
{
	internal ulong DataId;

	internal int Appeared;

	internal int Killed;

	internal int Escaped;

	internal int TtkCount;

	internal int DistCount;

	internal double TtkMs;

	internal double DistMetres;

	internal float HealthTaken;

	internal float Overkill;

	internal float MeanTtkSeconds
	{
		get
		{
			if (TtkCount != 0)
			{
				return (float)(TtkMs / (double)TtkCount / 1000.0);
			}
			return 0f;
		}
	}

	internal float MeanDistance
	{
		get
		{
			if (DistCount != 0)
			{
				return (float)(DistMetres / (double)DistCount);
			}
			return 0f;
		}
	}
}
